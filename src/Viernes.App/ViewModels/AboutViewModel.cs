using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Composition;
using Viernes.App.Presentation;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Updates;

namespace Viernes.App.ViewModels;

/// <summary>
/// "Acerca de" tab: version, manual update check, reopening the setup window and deleting the user's data.
/// The network is only used when the user presses "Buscar actualizaciones".
/// </summary>
public sealed partial class AboutViewModel : ObservableObject
{
    private readonly IApplicationUpdater updater;
    private readonly UpdateOptions updateOptions;
    private readonly IConfirmDialog confirmDialog;
    private readonly DataWipeRequest wipeRequest;
    private readonly ILogger<AboutViewModel> logger;

    public AboutViewModel(
        IApplicationUpdater updater,
        UpdateOptions updateOptions,
        IConfirmDialog confirmDialog,
        DataWipeRequest wipeRequest,
        UserDataPaths paths,
        ILogger<AboutViewModel> logger)
    {
        this.updater = updater;
        this.updateOptions = updateOptions;
        this.confirmDialog = confirmDialog;
        this.wipeRequest = wipeRequest;
        this.logger = logger;
        DataFolder = paths.RootDirectory;
    }

    /// <summary>Raised when the user wants to open the setup window again.</summary>
    public event EventHandler? SetupRequested;

    /// <summary>Raised when VIERNES must close (data deletion confirmed).</summary>
    public event EventHandler? ExitRequested;

    public string Version => updater.CurrentVersion;

    public string DataFolder { get; }

    [ObservableProperty]
    public partial string? UpdateMessage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallUpdateCommand))]
    public partial string? AvailableVersion { get; set; }

    [ObservableProperty]
    public partial int UpdateProgress { get; set; }

    [RelayCommand]
    private async Task CheckForUpdatesAsync(CancellationToken cancellationToken)
    {
        AvailableVersion = null;

        if (!updater.CanUpdate)
        {
            UpdateMessage = updateOptions.RepositoryUrl is null ? SetupMessages.NoUpdateSource : SetupMessages.NotInstalledBuild;
            return;
        }

        try
        {
            AvailableVersion = await updater.CheckAsync(cancellationToken);
            UpdateMessage = AvailableVersion is null ? SetupMessages.UpToDate : SetupMessages.Format(SetupMessages.UpdateAvailable, AvailableVersion);
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning(exception, "Update check failed");
            UpdateMessage = SetupMessages.UpdateFailed;
        }
    }

    [RelayCommand(CanExecute = nameof(CanInstallUpdate))]
    private async Task InstallUpdateAsync(CancellationToken cancellationToken)
    {
        if (!confirmDialog.Confirm(SetupMessages.Format(SetupMessages.ConfirmUpdate, AvailableVersion!)))
        {
            return;
        }

        try
        {
            await updater.DownloadAsync(new Progress<int>(percent => UpdateProgress = percent), cancellationToken);
            logger.LogInformation("Update {Version} downloaded; restarting", AvailableVersion);
            updater.ApplyAndRestart();
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning(exception, "Update download failed");
            UpdateMessage = SetupMessages.UpdateFailed;
        }
    }

    [RelayCommand]
    private void OpenSetup() => SetupRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void DeleteMyData()
    {
        if (!confirmDialog.Confirm(SetupMessages.Format(SetupMessages.ConfirmWipe, DataFolder)))
        {
            return;
        }

        logger.LogInformation("User data deletion requested; closing");
        wipeRequest.Request();
        ExitRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanInstallUpdate() => AvailableVersion is not null;
}
