using System.Reflection;
using Velopack;
using Velopack.Sources;
using Viernes.Core.Abstractions;

namespace Viernes.Infrastructure.Updates;

/// <summary>
/// Updates through Velopack from the GitHub releases of the configured repository.
/// Nothing is contacted until <see cref="CheckAsync"/> runs, which only happens when the user presses the button.
/// </summary>
public sealed class VelopackApplicationUpdater : IApplicationUpdater
{
    private readonly UpdateManager? manager;
    private UpdateInfo? pending;

    public VelopackApplicationUpdater(UpdateOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.RepositoryUrl is not null)
        {
            var source = new GithubSource(options.RepositoryUrl.ToString(), null, options.IncludePrereleases);
            manager = new UpdateManager(source);
        }
    }

    public string CurrentVersion =>
        manager?.CurrentVersion?.ToString()
        ?? Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3)
        ?? "0.0.0";

    public bool CanUpdate => manager?.IsInstalled == true;

    public async Task<string?> CheckAsync(CancellationToken cancellationToken)
    {
        var updates = RequireManager();

        try
        {
            pending = await updates.CheckForUpdatesAsync().WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or System.Text.Json.JsonException)
        {
            throw new InvalidOperationException("The update source could not be read.", exception);
        }

        return pending?.TargetFullRelease.Version.ToString();
    }

    public async Task DownloadAsync(IProgress<int> percent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(percent);
        var updates = RequireManager();
        var update = pending ?? throw new InvalidOperationException("Check for updates first.");

        try
        {
            await updates.DownloadUpdatesAsync(update, percent.Report, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            throw new InvalidOperationException("The update could not be downloaded.", exception);
        }
    }

    public void ApplyAndRestart()
    {
        var update = pending ?? throw new InvalidOperationException("Download an update first.");
        RequireManager().ApplyUpdatesAndRestart(update.TargetFullRelease);
    }

    private UpdateManager RequireManager() =>
        CanUpdate ? manager! : throw new InvalidOperationException("Updates are only available in the installed version.");
}
