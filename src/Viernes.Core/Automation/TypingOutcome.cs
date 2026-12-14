namespace Viernes.Core.Automation;

/// <summary>How an attempt to type into an application ended.</summary>
public enum TypingOutcome
{
    Typed,

    /// <summary>The application showed no window in time.</summary>
    NoWindow,

    /// <summary>Windows did not let its window come to the front, so nothing was typed.</summary>
    NotFocused,

    /// <summary>Another window took the focus while typing, so typing stopped.</summary>
    Interrupted,
}
