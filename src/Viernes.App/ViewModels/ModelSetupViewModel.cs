using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.LanguageModel;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;
using Viernes.Core.Setup;

namespace Viernes.App.ViewModels;

/// <summary>
/// Setup step for the language model: detects Ollama, links to its official download page and asks Ollama
/// to download the configured model. VIERNES never installs Ollama itself.
/// </summary>
public sealed partial class ModelSetupViewModel : ObservableObject
{
    private static readonly Uri OllamaDownloadPage = new("https://ollama.com/download");

    private readonly ILanguageModelService languageModel;
    private readonly ModelServerStarter serverStarter;
    private readonly ILanguageModelInstaller installer;
    private readonly IWebBrowser browser;
    private readonly ILogger<ModelSetupViewModel> logger;

    public ModelSetupViewModel(
        ILanguageModelService languageModel,
        ModelServerStarter serverStarter,
        ILanguageModelInstaller installer,
        IWebBrowser browser,
        ILogger<ModelSetupViewModel> logger)
    {
        this.languageModel = languageModel;
        this.serverStarter = serverStarter;
        this.installer = installer;
        this.browser = browser;
        this.logger = logger;
    }

    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsReady { get; set; }

    [ObservableProperty]
    public partial bool IsOllamaMissing { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadModelCommand))]
    public partial bool IsModelMissing { get; set; }

    [ObservableProperty]
    public partial double Progress { get; set; }

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        // Starts Ollama if it is installed but closed, so "Comprobar de nuevo" fixes that case by itself.
        var availability = await serverStarter.EnsureRunningAsync(cancellationToken);
        IsReady = availability == ModelAvailability.Ready;
        IsModelMissing = availability == ModelAvailability.ModelMissing;
        IsOllamaMissing = availability == ModelAvailability.ServiceUnavailable && !installer.IsServerInstalled();
        Message = IsOllamaMissing ? SetupMessages.OllamaNotInstalled : SetupMessages.Model(availability, languageModel.ModelName);
    }

    [RelayCommand]
    private void OpenOllamaDownload() => browser.Open(OllamaDownloadPage);

    [RelayCommand(CanExecute = nameof(IsModelMissing), IncludeCancelCommand = true)]
    private async Task DownloadModelAsync(CancellationToken cancellationToken)
    {
        Message = SetupMessages.ModelDownloading;
        Progress = 0;

        try
        {
            var progress = new Progress<TransferProgress>(p => Progress = p.Fraction);
            await installer.InstallAsync(languageModel.ModelName, progress, cancellationToken);
            logger.LogInformation("Language model downloaded through Ollama");
            await RefreshAsync(CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            Message = SetupMessages.Cancelled;
        }
        catch (SetupException exception)
        {
            logger.LogWarning("Model download failed: {Failure}", exception.Failure);
            Message = SetupMessages.Failure(exception.Failure);
        }
    }
}
