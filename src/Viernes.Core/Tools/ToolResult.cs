namespace Viernes.Core.Tools;

/// <summary>
/// Outcome of a tool. <see cref="Message"/> is Spanish text that is shown, spoken or given to the model.
/// </summary>
public sealed record ToolResult(bool Succeeded, string Message)
{
    public static ToolResult Success(string message) => new(true, message);

    public static ToolResult Failure(string message) => new(false, message);
}
