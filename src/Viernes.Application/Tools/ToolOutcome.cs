using Viernes.Core.Tools;

namespace Viernes.Application.Tools;

/// <summary>
/// What happened to one tool call, and who words the answer.
/// </summary>
public sealed record ToolOutcome(string ToolName, ToolResult Result, ToolReplyMode ReplyMode);
