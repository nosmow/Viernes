using System.Globalization;
using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;

namespace Viernes.Application.Conversation;

/// <summary>
/// Holds the in-memory history of one session and runs a text turn against the language model.
/// When tools are available the model may request them; <see cref="ToolCallExecutor"/> decides what really runs.
/// A few fixed phrases (<see cref="DirectCommands"/>) go straight to their tool without a model call.
/// </summary>
public sealed class ConversationService
{
    private readonly ILanguageModelService languageModel;
    private readonly ContextWindowTrimmer trimmer;
    private static readonly CultureInfo SpokenCulture = CultureInfo.GetCultureInfo("es-ES");
    private readonly string systemPrompt;
    private readonly int maxUserMessageCharacters;
    private readonly TimeProvider timeProvider;
    private readonly ToolCallExecutor? tools;
    private readonly List<ChatMessage> history = [];
    private readonly SemaphoreSlim turnGate = new(1, 1);

    public ConversationService(
        ILanguageModelService languageModel,
        ConversationSettings settings,
        TimeProvider? timeProvider = null,
        ToolCallExecutor? tools = null)
    {
        ArgumentNullException.ThrowIfNull(languageModel);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.SystemPrompt);

        this.languageModel = languageModel;
        trimmer = new ContextWindowTrimmer(settings.MaxHistoryMessages, settings.MaxContextCharacters);
        systemPrompt = settings.SystemPrompt;
        maxUserMessageCharacters = settings.MaxUserMessageCharacters;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        this.tools = tools;
    }

    public IReadOnlyList<ChatMessage> History => history.AsReadOnly();

    public string ModelName => languageModel.ModelName;

    public int MaxUserMessageCharacters => maxUserMessageCharacters;

    /// <summary>
    /// Sends the user's text and returns the assistant reply. On failure the history is left unchanged.
    /// </summary>
    /// <exception cref="LanguageModelException">The model could not answer.</exception>
    public Task<ChatCompletion> SendAsync(string userText, CancellationToken cancellationToken) =>
        RunTurnAsync(userText, languageModel.CompleteAsync, onContentDelta: null, cancellationToken);

    /// <summary>
    /// Like <see cref="SendAsync"/>, but reports each piece of text as soon as the model produces it.
    /// <paramref name="onContentDelta"/> runs on the thread that reads the stream, not on the caller's thread.
    /// </summary>
    /// <exception cref="LanguageModelException">The model could not answer.</exception>
    public Task<ChatCompletion> SendStreamingAsync(
        string userText,
        Action<string> onContentDelta,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(onContentDelta);
        return RunTurnAsync(
            userText,
            (request, token) => StreamingTurnCollector.CollectAsync(languageModel.StreamAsync(request, token), onContentDelta, token),
            onContentDelta,
            cancellationToken);
    }

    public void Reset() => history.Clear();

    // The model has no clock; giving it the local time each turn lets it answer "¿qué hora es?" and date questions.
    private ChatMessage CreateSystemMessage()
    {
        var now = timeProvider.GetLocalNow();
        var stamp = now.ToString("dddd d 'de' MMMM 'de' yyyy, HH:mm", SpokenCulture);
        return ChatMessage.FromSystem($"{systemPrompt} Current local date and time: {stamp}.");
    }

    private async Task<ChatCompletion> RunTurnAsync(
        string userText,
        Func<ChatRequest, CancellationToken, Task<ChatCompletion>> generate,
        Action<string>? onContentDelta,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userText);
        await turnGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var turnStart = history.Count;

        try
        {
            history.Add(ChatMessage.FromUser(LimitLength(userText.Trim())));

            if (DirectCall(userText) is { } call)
            {
                return await RunDirectAsync(call, onContentDelta, cancellationToken).ConfigureAwait(false);
            }

            return await GenerateAsync(generate, onContentDelta, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Actions that already ran stay done; only the unfinished exchange is forgotten.
            history.RemoveRange(turnStart, history.Count - turnStart);
            throw;
        }
        finally
        {
            turnGate.Release();
        }
    }

    // A phrase such as "pausa la música" needs no model; a tool disabled in settings stays disabled.
    private ToolCall? DirectCall(string userText) =>
        tools is not null && DirectCommands.Match(userText) is { } call && tools.Definitions.Any(tool => tool.Name == call.Name)
            ? call
            : null;

    private async Task<ChatCompletion> RunDirectAsync(ToolCall call, Action<string>? onContentDelta, CancellationToken cancellationToken)
    {
        history.Add(ChatMessage.FromAssistant(string.Empty) with { ToolCalls = [call] });
        var outcome = await tools!.ExecuteAsync(call, cancellationToken).ConfigureAwait(false);
        history.Add(ChatMessage.FromTool(call.Name, outcome.Result.Message));
        return CompleteWithToolMessages(new ChatCompletion(string.Empty, [], GenerationMetrics.Empty), [outcome], onContentDelta);
    }

    // The input box already stops at the limit; this also covers voice and any other caller.
    private string LimitLength(string text) =>
        text.Length <= maxUserMessageCharacters ? text : text[..maxUserMessageCharacters];

    private async Task<ChatCompletion> GenerateAsync(
        Func<ChatRequest, CancellationToken, Task<ChatCompletion>> generate,
        Action<string>? onContentDelta,
        CancellationToken cancellationToken)
    {
        for (var round = 0; ; round++)
        {
            // After the last allowed round tools are no longer offered, so the model has to answer in words.
            var offered = tools is not null && round < tools.MaxRounds ? tools.Definitions : [];
            var request = new ChatRequest(trimmer.Trim(CreateSystemMessage(), history)) { Tools = offered };
            var completion = await generate(request, cancellationToken).ConfigureAwait(false);
            var calls = offered.Count > 0 ? completion.ToolCalls : [];
            history.Add(ChatMessage.FromAssistant(completion.Content) with { ToolCalls = calls });

            if (calls.Count == 0)
            {
                return completion;
            }

            var outcomes = new List<ToolOutcome>(calls.Count);

            for (var index = 0; index < calls.Count; index++)
            {
                // A single answer may not trigger a burst of actions; calls past the limit are refused, not run.
                var call = calls[index];
                var outcome = index < tools!.MaxCallsPerRound
                    ? await tools.ExecuteAsync(call, cancellationToken).ConfigureAwait(false)
                    : tools.Skip(call);
                outcomes.Add(outcome);
                history.Add(ChatMessage.FromTool(call.Name, outcome.Result.Message));
            }

            if (outcomes.TrueForAll(outcome => outcome.ReplyMode == ToolReplyMode.Direct))
            {
                return CompleteWithToolMessages(completion, outcomes, onContentDelta);
            }
        }
    }

    // Action results are already the answer; a second model call would only add latency and room to invent.
    private ChatCompletion CompleteWithToolMessages(ChatCompletion completion, List<ToolOutcome> outcomes, Action<string>? onContentDelta)
    {
        var text = string.Join(' ', outcomes.Select(outcome => outcome.Result.Message).Distinct(StringComparer.Ordinal));
        var delta = completion.Content.Length > 0 ? " " + text : text;
        onContentDelta?.Invoke(delta);
        history.Add(ChatMessage.FromAssistant(text));
        return completion with { Content = completion.Content + delta, ToolCalls = [] };
    }
}
