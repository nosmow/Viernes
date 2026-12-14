using System.ComponentModel;
using System.Diagnostics;
using Viernes.Core.Abstractions;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Starts only the Ollama server ("ollama serve", no console window) from its standard installation folder, never
/// Ollama's desktop/tray application. VIERNES does not stop it on exit, because the user or other programs may be
/// using it.
/// </summary>
public sealed class OllamaServerLauncher : IModelServerLauncher
{
    private readonly string folder;

    public OllamaServerLauncher()
        : this(OllamaInstallation.Folder)
    {
    }

    internal OllamaServerLauncher(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        this.folder = folder;
    }

    public bool TryStart()
    {
        var server = Path.Combine(folder, OllamaInstallation.ServerExecutable);
        if (!File.Exists(server))
        {
            return false;
        }

        var startInfo = new ProcessStartInfo(server, "serve")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = folder,
        };

        try
        {
            using var process = Process.Start(startInfo);
            return process is not null;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
