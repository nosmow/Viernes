namespace Viernes.Application.Automation;

/// <summary>
/// Which tools are on, which applications may be opened and the time limits, bound from the "Automation" section.
/// </summary>
public sealed record AutomationOptions
{
    public const string SectionName = "Automation";

    /// <summary>Tool names the model is never offered, e.g. "set_wifi".</summary>
    public IReadOnlyList<string> DisabledTools { get; init; } = [];

    // The configuration binder appends to existing collections, so the defaults are applied only when none is configured.
    public IReadOnlyList<AllowedApplicationOptions> AllowedApplications { get; init; } = [];

    /// <summary>Also opens any app from the Windows Start menu, not only the ones listed here.</summary>
    public bool DiscoverInstalledApplications { get; init; } = true;

    public IReadOnlyList<AllowedApplicationOptions> EffectiveApplications =>
        AllowedApplications.Count > 0 ? AllowedApplications : DefaultApplications.All;

    /// <summary>Time the user has to accept a sensitive action; silence means no.</summary>
    public int ConfirmationTimeoutSeconds { get; init; } = 15;

    public int ToolTimeoutSeconds { get; init; } = 10;

    /// <summary>Model calls allowed to request tools in one turn, so a confused model cannot loop.</summary>
    public int MaxToolRounds { get; init; } = 2;

    /// <summary>Tool calls run from one model answer; extra calls are refused so one answer cannot chain many actions.</summary>
    public int MaxToolCallsPerRound { get; init; } = 3;

    public IReadOnlyList<string> Validate()
    {
        var errors = AllowedApplications.SelectMany(application => application.Validate()).ToList();

        if (ConfirmationTimeoutSeconds is < 3 or > 120)
        {
            errors.Add("ConfirmationTimeoutSeconds must be between 3 and 120.");
        }

        if (ToolTimeoutSeconds is < 1 or > 60)
        {
            errors.Add("ToolTimeoutSeconds must be between 1 and 60.");
        }

        if (MaxToolRounds is < 1 or > 5)
        {
            errors.Add("MaxToolRounds must be between 1 and 5.");
        }

        if (MaxToolCallsPerRound is < 1 or > 10)
        {
            errors.Add("MaxToolCallsPerRound must be between 1 and 10.");
        }

        return errors;
    }
}
