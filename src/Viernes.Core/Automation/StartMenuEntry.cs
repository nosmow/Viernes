namespace Viernes.Core.Automation;

/// <summary>
/// One entry of the Windows Start menu's app list.
/// </summary>
/// <param name="Name">Name shown in the Start menu, e.g. "Spotify".</param>
/// <param name="AppId">What Windows launches it by: a packaged app id, a registered id, a program path or a URI.</param>
public sealed record StartMenuEntry(string Name, string AppId);
