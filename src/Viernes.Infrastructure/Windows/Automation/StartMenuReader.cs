using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Reads the shell's Applications folder (shell:AppsFolder), the same list the Start menu shows:
/// desktop programs, Store apps and games. Takes about a second, so call it off the UI thread.
/// </summary>
public sealed class StartMenuReader : IStartMenuReader
{
    private const string AppsFolder = "shell:AppsFolder";

    public IReadOnlyList<StartMenuEntry> ReadEntries()
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application");

        if (shellType is null)
        {
            return [];
        }

        try
        {
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic? folder = shell.NameSpace(AppsFolder);

            if (folder is null)
            {
                return [];
            }

            var entries = new List<StartMenuEntry>();

            foreach (dynamic item in folder.Items())
            {
                string? name = item.Name;
                string? appId = item.Path;

                if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(appId))
                {
                    entries.Add(new StartMenuEntry(name, appId));
                }
            }

            return entries;
        }
        catch (Exception exception) when (exception is COMException or RuntimeBinderException or InvalidCastException)
        {
            return [];
        }
    }
}
