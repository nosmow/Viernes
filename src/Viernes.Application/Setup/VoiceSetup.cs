using Viernes.Core.Abstractions;
using Viernes.Core.Setup;

namespace Viernes.Application.Setup;

/// <summary>
/// Works out which voice assets are missing and installs them one by one, reporting overall progress.
/// </summary>
public sealed class VoiceSetup
{
    /// <summary>Room kept free on the drive besides the downloads (archive and partial file overlap).</summary>
    public const long SafetyMarginBytes = 200L * 1024 * 1024;

    private readonly IAssetInstaller installer;
    private readonly IReadOnlyList<SetupAsset> assets;

    public VoiceSetup(IAssetInstaller installer)
        : this(installer, SetupCatalog.Voice)
    {
    }

    public VoiceSetup(IAssetInstaller installer, IReadOnlyList<SetupAsset> assets)
    {
        this.installer = installer ?? throw new ArgumentNullException(nameof(installer));
        this.assets = assets ?? throw new ArgumentNullException(nameof(assets));
    }

    public IReadOnlyList<SetupAsset> Assets => assets;

    public IReadOnlyList<SetupAsset> FindMissing() => assets.Where(asset => !installer.IsInstalled(asset)).ToArray();

    public static long TotalBytes(IEnumerable<SetupAsset> missing) => missing.Sum(asset => asset.SizeBytes);

    /// <summary>True when the drive can hold the missing downloads plus <see cref="SafetyMarginBytes"/>.</summary>
    public bool HasEnoughSpace(IReadOnlyList<SetupAsset> missing) =>
        installer.AvailableFreeSpace() >= TotalBytes(missing) + SafetyMarginBytes;

    /// <summary>Installs every missing asset. Progress covers all of them together.</summary>
    /// <exception cref="SetupException">A step failed; assets installed before it are kept.</exception>
    public async Task InstallMissingAsync(IProgress<TransferProgress> progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(progress);
        var missing = FindMissing();

        if (!HasEnoughSpace(missing))
        {
            throw new SetupException(SetupFailure.NotEnoughSpace, "Not enough free disk space for the voice files.");
        }

        var total = TotalBytes(missing);
        long finished = 0;

        foreach (var asset in missing)
        {
            var done = finished;
            var assetProgress = new Relay(p => progress.Report(new TransferProgress(done + Math.Min(p.Completed, asset.SizeBytes), total)));
            await installer.InstallAsync(asset, assetProgress, cancellationToken).ConfigureAwait(false);
            finished += asset.SizeBytes;
            progress.Report(new TransferProgress(finished, total));
        }
    }

    /// <summary>Forwards reports immediately (no posting), so overall progress stays in order.</summary>
    private sealed class Relay(Action<TransferProgress> report) : IProgress<TransferProgress>
    {
        public void Report(TransferProgress value) => report(value);
    }
}
