using Viernes.Application.Setup;
using Viernes.Core.Abstractions;
using Viernes.Core.Setup;

namespace Viernes.UnitTests.Setup;

public sealed class VoiceSetupTests
{
    private static readonly SetupAsset Small = SetupTestAssets.File() with { Id = "a", SizeBytes = 100, TargetFile = "a" };
    private static readonly SetupAsset Large = SetupTestAssets.File() with { Id = "b", SizeBytes = 300, TargetFile = "b" };

    [Fact]
    public async Task InstallMissing_SkipsInstalledAssetsAndReportsOverallProgress()
    {
        var installer = new FakeAssetInstaller(freeSpace: long.MaxValue) { Installed = { "a" } };
        var setup = new VoiceSetup(installer, [Small, Large]);
        var reports = new List<TransferProgress>();

        await setup.InstallMissingAsync(new InlineProgress<TransferProgress>(reports.Add), TestContext.Current.CancellationToken);

        Assert.Equal(["b"], installer.InstallCalls);
        Assert.Equal(new TransferProgress(300, 300), reports[^1]);
        Assert.Empty(setup.FindMissing());
    }

    [Fact]
    public async Task InstallMissing_WithoutEnoughSpace_FailsBeforeDownloading()
    {
        var installer = new FakeAssetInstaller(freeSpace: VoiceSetup.SafetyMarginBytes + 399);
        var setup = new VoiceSetup(installer, [Small, Large]);

        var error = await Assert.ThrowsAsync<SetupException>(() =>
            setup.InstallMissingAsync(new InlineProgress<TransferProgress>(_ => { }), TestContext.Current.CancellationToken));

        Assert.Equal(SetupFailure.NotEnoughSpace, error.Failure);
        Assert.Empty(installer.InstallCalls);
    }

    [Fact]
    public void FindMissing_ListsOnlyAssetsNotInstalled()
    {
        var installer = new FakeAssetInstaller(freeSpace: 0) { Installed = { "b" } };

        Assert.Equal([Small], new VoiceSetup(installer, [Small, Large]).FindMissing());
    }

    private sealed class FakeAssetInstaller(long freeSpace) : IAssetInstaller
    {
        public HashSet<string> Installed { get; } = [];

        public List<string> InstallCalls { get; } = [];

        public bool IsInstalled(SetupAsset asset) => Installed.Contains(asset.Id);

        public long AvailableFreeSpace() => freeSpace;

        public Task InstallAsync(SetupAsset asset, IProgress<TransferProgress> progress, CancellationToken cancellationToken)
        {
            InstallCalls.Add(asset.Id);
            progress.Report(new TransferProgress(asset.SizeBytes, asset.SizeBytes));
            Installed.Add(asset.Id);
            return Task.CompletedTask;
        }
    }
}
