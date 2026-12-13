namespace Viernes.Core.Abstractions;

/// <summary>
/// Checks and applies new versions of VIERNES. It only contacts the network when the user asks.
/// </summary>
public interface IApplicationUpdater
{
    /// <summary>Version running now.</summary>
    string CurrentVersion { get; }

    /// <summary>False when running from a build folder instead of an installation, or with no update source.</summary>
    bool CanUpdate { get; }

    /// <returns>The newer version, or null when this one is the latest.</returns>
    /// <exception cref="InvalidOperationException">The update source could not be reached or read.</exception>
    Task<string?> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Downloads the version found by <see cref="CheckAsync"/>.</summary>
    Task DownloadAsync(IProgress<int> percent, CancellationToken cancellationToken);

    /// <summary>Closes VIERNES, installs the downloaded version and starts it again.</summary>
    void ApplyAndRestart();
}
