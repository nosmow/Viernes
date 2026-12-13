using Viernes.Core.Setup;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Installs downloadable assets into the user's data folders, verifying their SHA-256 before use.
/// </summary>
public interface IAssetInstaller
{
    bool IsInstalled(SetupAsset asset);

    /// <summary>Free bytes on the drive that holds the data folders.</summary>
    long AvailableFreeSpace();

    /// <exception cref="SetupException">The download, verification or extraction failed.</exception>
    /// <exception cref="OperationCanceledException">The user cancelled.</exception>
    Task InstallAsync(SetupAsset asset, IProgress<TransferProgress> progress, CancellationToken cancellationToken);
}
