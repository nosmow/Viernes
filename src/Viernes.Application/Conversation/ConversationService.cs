using System.Globalization;
using Viernes.Core.Abstractions;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;

namespace Viernes.Application.Conversation;

/// <summary>
/// Holds the in-memory history of one session and runs a text turn against the language model.
/// </summary>
public sealed class ConversationService
{
    private readonly ILanguageModelService languageModel;
    private readonly ContextWindowTrimmer trimmer;
    private static readonly CultureInfo SpokenCulture = CultureInfo.GetCultureInfo("es-ES");
    private readonly string systemPrompt;
    private readonly TimeProvider timeProvider;
    private readonly List<ChatMessage> history = [];
    private readonly SemaphoreSlim turnGate = new(1, 1);

    public ConversationService(ILanguageModelService languageModel, ConversationSettings settings, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(languageModel);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.SystemPrompt);

        this.languageModel = languageModel;
        trimmer = new ContextWindowTrimmer(settings.MaxHistoryMessages, settings.MaxContextCharacters);
        systemPrompt = settings.SystemPrompt;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public IReadOnlyList<ChatMessage> History => history.AsReadOnly();

    public string ModelName => languageModel.ModelName;

    /// <summary>
    /// Sends the user's text and returns the assistant reply. On failure the history is left unchanged.
    /// </summary>
    /// <exception cref="LanguageModelException">The model could not answer.</exception>
    public Task<ChatCompletion> SendAsync(string userText, CancellationToken cancellationToken) =>
        RunTurnAsync(userText, languageModel.CompleteAsync, cancellationToken);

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
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userText);
        await turnGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var userMessage = ChatMessage.FromUser(userText.Trim());
            history.Add(userMessage);

            try
            {
                var request = new ChatRequest(trimmer.Trim(CreateSystemMessage(), history));
                var completion = await generate(request, cancellationToken).ConfigureAwait(false);
                history.Add(ChatMessage.FromAssistant(completion.Content) with { ToolCalls = completion.ToolCalls });
                return completion;
            }
            catch
            {
                history.Remove(userMessage);
                throw;
            }
        }
        finally
        {
            turnGate.Release();
        }
    }
}
