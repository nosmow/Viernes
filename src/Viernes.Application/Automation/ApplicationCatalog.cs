using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Finds the application the user named ("la calculadora", "Bloc de Notas", "spotify"): first in the list from
/// settings, then among the apps installed on Windows (the Start menu). Targets always come from settings or Windows,
/// so the model can only pick an app, never a program or a path.
/// </summary>
public sealed class ApplicationCatalog
{
    private static readonly HashSet<string> LeadingWords = new(StringComparer.Ordinal) { "el", "la", "los", "las", "app", "aplicacion", "programa", "de" };
    private static readonly TimeSpan RescanAfter = TimeSpan.FromSeconds(30);
    private const int MinPartialLength = 3;
    private readonly SpokenNameIndex configured;
    private readonly IStartMenuReader? startMenu;
    private readonly TimeProvider time;
    private readonly Lock gate = new();
    private SpokenNameIndex? installed;
    private long scannedAt;

    /// <param name="startMenu">Where installed apps are read from; null, or DiscoverInstalledApplications off, uses only settings.</param>
    public ApplicationCatalog(AutomationOptions options, IStartMenuReader? startMenu = null, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        Applications = options.EffectiveApplications.Select(entry => entry.ToAllowedApplication()).ToArray();
        configured = new SpokenNameIndex(Applications);
        this.startMenu = options.DiscoverInstalledApplications ? startMenu : null;
        this.time = time ?? TimeProvider.System;
    }

    /// <summary>The applications from settings (or the defaults); installed apps are not listed here.</summary>
    public IReadOnlyList<AllowedApplication> Applications { get; }

    public bool DiscoversInstalledApplications => startMenu is not null;

    /// <summary>Reads the installed apps now, so the first request does not wait for Windows.</summary>
    public void Refresh()
    {
        if (startMenu is null)
        {
            return;
        }

        var applications = startMenu.ReadEntries()
            .Select(InstalledApplications.FromStartMenu)
            .OfType<AllowedApplication>()
            .ToArray();

        lock (gate)
        {
            installed = new SpokenNameIndex(applications);
            scannedAt = time.GetTimestamp();
        }
    }

    public AllowedApplication? Find(string spokenName)
    {
        ArgumentNullException.ThrowIfNull(spokenName);
        var heard = SpokenNameIndex.Words(spokenName).SkipWhile(LeadingWords.Contains).ToArray();

        if (heard.Length == 0)
        {
            return null;
        }

        var exact = configured.FindExact(heard) ?? Installed(rescanIfStale: false)?.FindExact(heard);

        if (exact is not null)
        {
            return exact;
        }

        // An app installed after the last scan is only found by reading the Start menu again.
        var current = Installed(rescanIfStale: true);
        return current?.FindExact(heard) ?? FindPartial(heard, current);
    }

    // "edge" finds "Microsoft Edge"; when two apps fit equally well ("studio") nothing is guessed.
    private AllowedApplication? FindPartial(string[] heard, SpokenNameIndex? current)
    {
        if (string.Concat(heard).Length < MinPartialLength)
        {
            return null;
        }

        var candidates = configured.FindPartial(heard)
            .Concat(current?.FindPartial(heard) ?? [])
            .GroupBy(candidate => candidate.ExtraWords)
            .OrderBy(group => group.Key)
            .FirstOrDefault();

        var best = candidates?.Select(candidate => candidate.Application).DistinctBy(application => application.Target).ToArray();
        return best is { Length: 1 } ? best[0] : null;
    }

    private SpokenNameIndex? Installed(bool rescanIfStale)
    {
        if (startMenu is null)
        {
            return null;
        }

        lock (gate)
        {
            var fresh = installed is not null && (!rescanIfStale || time.GetElapsedTime(scannedAt) < RescanAfter);

            if (fresh)
            {
                return installed;
            }
        }

        Refresh();

        lock (gate)
        {
            return installed;
        }
    }
}
