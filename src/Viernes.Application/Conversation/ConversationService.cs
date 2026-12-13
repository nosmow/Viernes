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
    private readonly ChatMessage systemMessage;
    private readonly List<ChatMessage> history = [];
    private readonly SemaphoreSlim turnGate = new(1, 1);

    public ConversationService(ILanguageModelService languageModel, ConversationSettings settings)
    {
        ArgumentNullException.ThrowIfNull(languageModel);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.SystemPrompt);

        this.languageModel = languageModel;
        trimmer = new ContextWindowTrimmer(settings.MaxHistoryMessages, settings.MaxContextCharacters);
        systemMessage = ChatMessage.FromSystem(settings.SystemPrompt);
    }

    public IReadOnlyList<ChatMessage> History => history.AsReadOnly();

    /// <summary>
    /// Sends the user's text and returns the assistant reply. On failure the history is left unchanged.
    /// </summary>
    /// <exception cref="LanguageModelException">The model could not answer.</exception>
    public async Task<ChatCompletion> SendAsync(string userText, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userText);
        await turnGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var userMessage = ChatMessage.FromUser(userText.Trim());
            history.Add(userMessage);

            try
            {
                var request = new ChatRequest(trimmer.Trim(systemMessage, history));
                var completion = await languageModel.CompleteAsync(request, cancellationToken).ConfigureAwait(false);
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

    public void Reset() => history.Clear();
}
