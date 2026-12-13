using System.ComponentModel;
using System.Diagnostics;
using Viernes.Core.Abstractions;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Starts Ollama from its standard installation folder: the tray application when present (same as opening it from
/// the Start menu), otherwise "ollama serve" without a console window. VIERNES does not stop it on exit, because the
/// user or other programs may be using it.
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
        var tray = Path.Combine(folder, OllamaInstallation.TrayExecutable);
        var server = Path.Combine(folder, OllamaInstallation.ServerExecutable);

        var startInfo = File.Exists(tray) ? new ProcessStartInfo(tray)
            : File.Exists(server) ? new ProcessStartInfo(server, "serve") { CreateNoWindow = true }
            : null;

        if (startInfo is null)
        {
            return false;
        }

        startInfo.UseShellExecute = false;
        startInfo.WorkingDirectory = folder;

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
