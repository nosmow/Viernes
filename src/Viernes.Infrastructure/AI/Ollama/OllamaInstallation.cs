namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Where the official Windows installer puts Ollama (per user, %LOCALAPPDATA%\Programs\Ollama).
/// Only this fixed folder is used to start it, never a program found on PATH, so nothing else can be launched instead.
/// </summary>
internal static class OllamaInstallation
{
    public const string ServerExecutable = "ollama.exe";

    /// <summary>Tray application: starts the server and shows Ollama's icon, as the Start menu shortcut does.</summary>
    public const string TrayExecutable = "ollama app.exe";

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Programs",
        "Ollama");
}
