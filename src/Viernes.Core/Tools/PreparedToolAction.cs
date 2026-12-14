namespace Viernes.Core.Tools;

/// <summary>
/// A tool call whose arguments were validated. It runs only after <see cref="ConfirmationQuestion"/>, when present, is accepted.
/// </summary>
public sealed record PreparedToolAction(Func<CancellationToken, Task<ToolResult>> RunAsync)
{
    /// <summary>Spanish yes/no question asked before running; null when the action is safe.</summary>
    public string? ConfirmationQuestion { get; init; }

    /// <summary>
    /// Calls run one by one after <see cref="RunAsync"/> succeeds (a routine's steps). Each goes through every check
    /// again, with its own confirmation and time limit, and the first failure stops the rest.
    /// </summary>
    public IReadOnlyList<ToolCall> FollowUps { get; init; } = [];

    /// <summary>An action that only reports <paramref name="result"/>, e.g. when there is nothing to do.</summary>
    public static PreparedToolAction Immediate(ToolResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new PreparedToolAction(_ => Task.FromResult(result));
    }
}
