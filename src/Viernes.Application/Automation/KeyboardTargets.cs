using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Which applications VIERNES may type or press keys into. Consoles, system tools, the shell and VIERNES itself are
/// refused, so simulated keys can never run a command or change the system.
/// </summary>
public static class KeyboardTargets
{
    // Process names, compared ignoring case.
    private static readonly HashSet<string> Refused = new(StringComparer.OrdinalIgnoreCase)
    {
        "cmd", "powershell", "pwsh", "WindowsTerminal", "wt", "OpenConsole", "conhost", "wsl", "bash",
        "regedit", "mmc", "Taskmgr", "explorer", "SystemSettings", "Viernes", "Viernes.App",
    };

    /// <summary>True when the application has a known process (so its window can be found) and none of them is refused.</summary>
    public static bool Allows(AllowedApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        return application.CanClose && !application.ProcessNames.Any(Refused.Contains);
    }
}
