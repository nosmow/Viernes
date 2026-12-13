using Viernes.Core.Conversation;
using Viernes.Core.Tools;

namespace Viernes.Core.LanguageModel;

/// <summary>
/// Messages (already trimmed to the context window) and the tools offered to the model for one turn.
/// </summary>
public sealed record ChatRequest(IReadOnlyList<ChatMessage> Messages)
{
    public IReadOnlyList<ToolDefinition> Tools { get; init; } = [];
}
