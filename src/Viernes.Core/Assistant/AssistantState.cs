namespace Viernes.Core.Assistant;

/// <summary>
/// What the assistant is doing right now; drives the status indicator of the user interface.
/// </summary>
public enum AssistantState
{
    Idle,
    Listening,
    Thinking,
    Responding,
    Error,
}
