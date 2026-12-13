namespace Viernes.Core.Automation;

/// <summary>
/// Result of asking an application's windows to close.
/// </summary>
public enum CloseOutcome
{
    NotRunning,
    Closed,

    /// <summary>The close request was sent but the application is still open, e.g. it asks to save changes.</summary>
    StillOpen,

    /// <summary>The application has no window that can be asked to close.</summary>
    NoWindow,
}
