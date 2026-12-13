using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.Composition;
using Viernes.App.Presentation;
using Viernes.App.ViewModels;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Updates;

namespace Viernes.UnitTests.ViewModels;

public sealed class AboutViewModelTests
{
    [Fact]
    public async Task CheckForUpdates_InDevelopmentBuild_ExplainsWithoutNetwork()
    {
        var updater = new FakeUpdater { CanUpdate = false };
        var viewModel = Create(updater, confirm: true, new UpdateOptions { RepositoryUrl = new Uri("https://github.com/owner/repo") });

        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Equal(0, updater.Checks);
        Assert.Equal(SetupMessages.NotInstalledBuild, viewModel.UpdateMessage);
    }

    [Fact]
    public async Task InstallUpdate_DeclinedConfirmation_DoesNotDownload()
    {
        var updater = new FakeUpdater { CanUpdate = true, Available = "0.1.1" };
        var viewModel = Create(updater, confirm: false);
        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.Equal("0.1.1", viewModel.AvailableVersion);
        Assert.False(updater.Downloaded);
        Assert.False(updater.Applied);
    }

    [Fact]
    public async Task InstallUpdate_Confirmed_DownloadsAndRestarts()
    {
        var updater = new FakeUpdater { CanUpdate = true, Available = "0.1.1" };
        var viewModel = Create(updater, confirm: true);
        await viewModel.CheckForUpdatesCommand.ExecuteAsync(null);

        await viewModel.InstallUpdateCommand.ExecuteAsync(null);

        Assert.True(updater.Downloaded);
        Assert.True(updater.Applied);
    }

    [Fact]
    public void DeleteMyData_OnlyAfterConfirmation_RequestsWipeAndExit()
    {
        var declined = new DataWipeRequest();
        Create(new FakeUpdater(), confirm: false, wipe: declined).DeleteMyDataCommand.Execute(null);

        var accepted = new DataWipeRequest();
        var viewModel = Create(new FakeUpdater(), confirm: true, wipe: accepted);
        var exitRequested = false;
        viewModel.ExitRequested += (_, _) => exitRequested = true;
        viewModel.DeleteMyDataCommand.Execute(null);

        Assert.False(declined.IsRequested);
        Assert.True(accepted.IsRequested);
        Assert.True(exitRequested);
    }

    [Theory]
    [InlineData("https://github.com/owner/repo", true)]
    [InlineData("http://github.com/owner/repo", false)]
    [InlineData("https://example.com/owner/repo", false)]
    [InlineData("https://github.com/owner", false)]
    public void UpdateOptions_AcceptOnlyGitHubRepositories(string address, bool valid) =>
        Assert.Equal(valid, new UpdateOptions { RepositoryUrl = new Uri(address) }.Validate().Count == 0);

    [Fact]
    public void UpdateOptions_DefaultToTheValidOfficialRepository()
    {
        var options = new UpdateOptions();

        Assert.Equal(UpdateOptions.OfficialRepository, options.RepositoryUrl);
        Assert.Empty(options.Validate());
    }

    private static AboutViewModel Create(
        FakeUpdater updater,
        bool confirm,
        UpdateOptions? options = null,
        DataWipeRequest? wipe = null) =>
        new(
            updater,
            options ?? new UpdateOptions(),
            new FixedConfirmDialog(confirm),
            wipe ?? new DataWipeRequest(),
            new UserDataPaths(Path.Combine(Path.GetTempPath(), "viernes-about-tests")),
            NullLogger<AboutViewModel>.Instance);

    private sealed class FixedConfirmDialog(bool answer) : IConfirmDialog
    {
        public bool Confirm(string message) => answer;
    }

    private sealed class FakeUpdater : IApplicationUpdater
    {
        public string CurrentVersion => "0.1.0";

        public bool CanUpdate { get; init; }

        public string? Available { get; init; }

        public int Checks { get; private set; }

        public bool Downloaded { get; private set; }

        public bool Applied { get; private set; }

        public Task<string?> CheckAsync(CancellationToken cancellationToken)
        {
            Checks++;
            return Task.FromResult(Available);
        }

        public Task DownloadAsync(IProgress<int> percent, CancellationToken cancellationToken)
        {
            Downloaded = true;
            return Task.CompletedTask;
        }

        public void ApplyAndRestart() => Applied = true;
    }
}
