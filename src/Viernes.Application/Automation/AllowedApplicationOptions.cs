using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// One entry of the "Automation:AllowedApplications" list in settings.json.
/// </summary>
public sealed record AllowedApplicationOptions
{
    // Scripts could run anything; only programs, packaged apps and settings pages may be listed.
    private static readonly string[] ForbiddenExtensions = [".bat", ".cmd", ".ps1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta", ".msc", ".reg", ".lnk", ".scr"];

    public string Name { get; init; } = string.Empty;

    public IReadOnlyList<string> Aliases { get; init; } = [];

    /// <summary>Executable (e.g. "notepad.exe" or a full path), "shell:AppsFolder\&lt;AppUserModelId&gt;" or a "ms-settings:" page.</summary>
    public string Target { get; init; } = string.Empty;

    public IReadOnlyList<string> ProcessNames { get; init; } = [];

    public AllowedApplication ToAllowedApplication() => new(Name.Trim(), Aliases, Target.Trim(), ProcessNames);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Name))
        {
            errors.Add("Every allowed application needs a Name.");
        }

        if (string.IsNullOrWhiteSpace(Target))
        {
            errors.Add($"Application '{Name}' needs a Target.");
        }
        else if (ForbiddenExtensions.Any(extension => Target.Trim().EndsWith(extension, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add($"Application '{Name}' cannot target a script or shortcut ('{Target}').");
        }

        if (Aliases.Concat(ProcessNames).Any(string.IsNullOrWhiteSpace))
        {
            errors.Add($"Application '{Name}' has empty aliases or process names.");
        }

        return errors;
    }
}
