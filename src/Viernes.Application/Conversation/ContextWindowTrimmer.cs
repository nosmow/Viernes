using Viernes.Core.Conversation;

namespace Viernes.Application.Conversation;

/// <summary>
/// Keeps the system prompt plus the most recent messages that fit the configured limits,
/// so long sessions do not grow the model context (and memory use) without bound.
/// </summary>
public sealed class ContextWindowTrimmer
{
    private readonly int maxHistoryMessages;
    private readonly int maxContextCharacters;

    public ContextWindowTrimmer(int maxHistoryMessages, int maxContextCharacters)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHistoryMessages);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxContextCharacters);
        this.maxHistoryMessages = maxHistoryMessages;
        this.maxContextCharacters = maxContextCharacters;
    }

    public IReadOnlyList<ChatMessage> Trim(ChatMessage systemMessage, IReadOnlyList<ChatMessage> history)
    {
        var start = FindWindowStart(history, maxContextCharacters - systemMessage.Content.Length);
        var window = new List<ChatMessage>(history.Count - start + 1) { systemMessage };

        for (var index = start; index < history.Count; index++)
        {
            window.Add(history[index]);
        }

        return window;
    }

    private int FindWindowStart(IReadOnlyList<ChatMessage> history, int characterBudget)
    {
        var start = history.Count;
        var usedCharacters = 0;

        while (start > 0 && history.Count - start < maxHistoryMessages)
        {
            var length = history[start - 1].Content.Length;
            var isLatestMessage = start == history.Count;

            if (!isLatestMessage && usedCharacters + length > characterBudget)
            {
                break;
            }

            usedCharacters += length;
            start--;
        }

        // A window that opens with an orphan assistant reply confuses small models.
        while (start < history.Count - 1 && history[start].Role != ChatRole.User)
        {
            start++;
        }

        return start;
    }
}
