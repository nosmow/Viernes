using Viernes.Core.Abstractions;
using Viernes.Core.Setup;
using Viernes.Infrastructure.Configuration;

namespace Viernes.Infrastructure.Setup;

/// <summary>
/// Installs catalog assets into the per-user data folders: verified download into "downloads", then a move
/// (single files) or a safe extraction (archives). The downloaded archive is deleted afterwards.
/// </summary>
public sealed class AssetInstaller : IAssetInstaller
{
    private const string DownloadsFolder = "downloads";

    private readonly UserDataPaths paths;
    private readonly HttpAssetDownloader downloader;

    public AssetInstaller(UserDataPaths paths, HttpAssetDownloader downloader)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
        this.downloader = downloader ?? throw new ArgumentNullException(nameof(downloader));
    }

    public bool IsInstalled(SetupAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);
        var file = new FileInfo(TargetPath(asset));
        return file.Exists && (asset.IsArchive || file.Length == asset.SizeBytes);
    }

    public long AvailableFreeSpace()
    {
        var root = Path.GetPathRoot(paths.RootDirectory);
        return root is null ? 0 : new DriveInfo(root).AvailableFreeSpace;
    }

    public async Task InstallAsync(SetupAsset asset, IProgress<TransferProgress> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(asset);
        var downloads = Path.Combine(paths.RootDirectory, DownloadsFolder);
        var folder = FolderPath(asset.Folder);
        Directory.CreateDirectory(downloads);
        Directory.CreateDirectory(folder);

        var downloaded = Path.Combine(downloads, Path.GetFileName(asset.Source.AbsolutePath));
        await downloader.DownloadAsync(asset, downloaded, progress, cancellationToken).ConfigureAwait(false);

        try
        {
            if (asset.IsArchive)
            {
                SafeZipExtractor.ExtractSingleRoot(downloaded, folder);
            }
            else
            {
                File.Move(downloaded, TargetPath(asset), overwrite: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SetupException(SetupFailure.WriteFailed, $"Could not install {asset.Id}.", exception);
        }
        finally
        {
            File.Delete(downloaded);
        }
    }

    private string TargetPath(SetupAsset asset) => Path.Combine(FolderPath(asset.Folder), asset.TargetFile);

    private string FolderPath(SetupFolder folder) => folder switch
    {
        SetupFolder.WhisperModels => paths.WhisperModelsDirectory,
        SetupFolder.Voices => paths.VoicesDirectory,
        SetupFolder.Piper => paths.PiperDirectory,
        _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, null),
    };
}
