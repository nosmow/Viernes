using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Setup;
using Viernes.Core.Abstractions;
using Viernes.Core.Setup;

namespace Viernes.App.ViewModels;

/// <summary>
/// Setup step for voice: lists each file with size and license, then downloads and verifies the missing ones.
/// Voice is optional; the keyboard works without it.
/// </summary>
public sealed partial class VoiceSetupViewModel : ObservableObject
{
    private readonly VoiceSetup setup;
    private readonly IAssetInstaller installer;
    private readonly ILogger<VoiceSetupViewModel> logger;

    public VoiceSetupViewModel(VoiceSetup setup, IAssetInstaller installer, ILogger<VoiceSetupViewModel> logger)
    {
        this.setup = setup;
        this.installer = installer;
        this.logger = logger;
    }

    public ObservableCollection<SetupAssetItem> Items { get; } = [];

    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsReady { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    public partial bool CanInstall { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; }

    [RelayCommand]
    private void Refresh()
    {
        Items.Clear();

        foreach (var asset in setup.Assets)
        {
            Items.Add(new SetupAssetItem(asset.DisplayName, SetupMessages.Size(asset.SizeBytes), asset.License, installer.IsInstalled(asset)));
        }

        var missing = setup.FindMissing();
        IsReady = missing.Count == 0;
        var enoughSpace = setup.HasEnoughSpace(missing);
        CanInstall = !IsReady && enoughSpace;
        var needed = SetupMessages.Size(VoiceSetup.TotalBytes(missing));
        var free = SetupMessages.Size(installer.AvailableFreeSpace());

        Message = IsReady ? SetupMessages.VoiceReady
            : enoughSpace ? SetupMessages.Format(SetupMessages.VoiceMissing, missing.Count, needed, free)
            : SetupMessages.Format(SetupMessages.VoiceNoSpace, needed, free);
    }

    [RelayCommand(CanExecute = nameof(CanInstall), IncludeCancelCommand = true)]
    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        Message = SetupMessages.VoiceDownloading;
        Progress = 0;
        string? failure = null;

        try
        {
            await setup.InstallMissingAsync(new Progress<TransferProgress>(p => Progress = p.Fraction), cancellationToken);
            logger.LogInformation("Voice assets installed");
        }
        catch (OperationCanceledException)
        {
            failure = SetupMessages.Cancelled;
        }
        catch (SetupException exception)
        {
            logger.LogWarning("Voice setup failed: {Failure}", exception.Failure);
            failure = SetupMessages.Failure(exception.Failure);
        }

        Refresh();
        Message = failure ?? Message;
    }
}
