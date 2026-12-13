using System.Text;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;

namespace Viernes.Application.Conversation;

/// <summary>
/// Turns a streamed answer into one <see cref="ChatCompletion"/>, forwarding each text piece as it arrives.
/// </summary>
internal static class StreamingTurnCollector
{
    public static async Task<ChatCompletion> CollectAsync(
        IAsyncEnumerable<ChatStreamUpdate> updates,
        Action<string> onContentDelta,
        CancellationToken cancellationToken)
    {
        var content = new StringBuilder();
        var toolCalls = new List<ToolCall>();
        var metrics = GenerationMetrics.Empty;

        await foreach (var update in updates.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (update.ContentDelta.Length > 0)
            {
                content.Append(update.ContentDelta);
                onContentDelta(update.ContentDelta);
            }

            toolCalls.AddRange(update.ToolCalls);
            metrics = update.FinalMetrics ?? metrics;
        }

        return new ChatCompletion(content.ToString(), toolCalls, metrics);
    }
}
