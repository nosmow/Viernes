namespace Viernes.Core.Automation;

/// <summary>
/// An application the user allowed VIERNES to open and close.
/// </summary>
/// <param name="Name">Spanish display name, e.g. "Bloc de notas".</param>
/// <param name="Aliases">Other names the user may say, e.g. "notepad".</param>
/// <param name="Target">What Windows opens: an executable, a shell:AppsFolder entry or a ms-settings: URI. Never comes from the model.</param>
/// <param name="ProcessNames">Process names used to find and close it; empty means it cannot be closed.</param>
public sealed record AllowedApplication(
    string Name,
    IReadOnlyList<string> Aliases,
    string Target,
    IReadOnlyList<string> ProcessNames)
{
    public bool CanClose => ProcessNames.Count > 0;
}
