using Viernes.Core.Tools;

namespace Viernes.Core.Conversation;

/// <summary>
/// A single message exchanged with the language model.
/// </summary>
public sealed record ChatMessage(ChatRole Role, string Content)
{
    public IReadOnlyList<ToolCall> ToolCalls { get; init; } = [];

    /// <summary>For <see cref="ChatRole.Tool"/> messages: the tool whose result this is.</summary>
    public string? ToolName { get; init; }

    public static ChatMessage FromSystem(string content) => new(ChatRole.System, content);

    public static ChatMessage FromUser(string content) => new(ChatRole.User, content);

    public static ChatMessage FromAssistant(string content) => new(ChatRole.Assistant, content);

    public static ChatMessage FromTool(string toolName, string content) => new(ChatRole.Tool, content) { ToolName = toolName };
}
