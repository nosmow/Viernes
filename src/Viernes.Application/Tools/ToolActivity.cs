namespace Viernes.Application.Tools;

/// <summary>
/// Record of a tool call for the log. It holds no arguments, so nothing the user said is written.
/// </summary>
/// <param name="Detail">English reason when the call was rejected or failed.</param>
public sealed record ToolActivity(string ToolName, ToolActivityStatus Status, TimeSpan Duration, string? Detail = null);

/// <summary>How a tool call ended.</summary>
public enum ToolActivityStatus
{
    Succeeded,
    Failed,
    UnknownTool,
    InvalidArguments,
    Declined,
    TimedOut,
}
