namespace Viernes.Core.Automation;

/// <summary>
/// Result of switching the Wi-Fi radio on or off.
/// </summary>
public enum WifiChangeOutcome
{
    Changed,
    NoAdapter,

    /// <summary>Windows privacy settings or policy do not let apps control radios.</summary>
    AccessDenied,

    /// <summary>The radio is disabled in hardware or by the system (e.g. airplane mode switch).</summary>
    Unavailable,
}
