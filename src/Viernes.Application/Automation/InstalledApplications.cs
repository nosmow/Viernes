using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Turns Start menu entries into applications VIERNES may open. Documents, web links, help files, management
/// consoles and uninstallers are left out; the target always comes from Windows, never from the model.
/// </summary>
public static class InstalledApplications
{
    private const string AppsFolder = "shell:AppsFolder\\";

    // Game launchers register their games as URIs; any other link in the Start menu is a web page or a document.
    private static readonly string[] GameUris = ["steam://rungameid/", "uplay://launch/", "com.epicgames.launcher://apps/"];
    private static readonly string[] SkippedNames = ["uninstall", "desinstalar", "reset preferences"];

    public static AllowedApplication? FromStartMenu(StartMenuEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var name = entry.Name.Trim();
        var appId = entry.AppId.Trim();

        if (name.Length == 0 || appId.Length == 0 || SkippedNames.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        if (appId.Contains("://", StringComparison.Ordinal))
        {
            return GameUris.Any(prefix => appId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                ? new AllowedApplication(name, [], appId, [])
                : null;
        }

        if (appId.StartsWith("::", StringComparison.Ordinal))
        {
            return null;
        }

        // Without a backslash it is a registered app id (Store apps, Office, Chrome...): only Windows knows its process.
        if (!appId.Contains('\\', StringComparison.Ordinal))
        {
            return new AllowedApplication(name, [], AppsFolder + appId, []);
        }

        if (!appId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var target = Path.IsPathFullyQualified(appId) ? appId : AppsFolder + appId;
        return new AllowedApplication(name, [], target, [Path.GetFileNameWithoutExtension(appId)]);
    }
}
