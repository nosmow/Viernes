using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Text.Json.Nodes;
using Viernes.App.Configuration;
using Viernes.Infrastructure.Configuration;

namespace Viernes.App.ViewModels;

/// <summary>
/// First-use window: language model and voice steps. Finishing marks setup as completed so it does not
/// open again at start; it can still be reopened from the "Acerca de" tab.
/// </summary>
public sealed partial class SetupViewModel : ObservableObject
{
    private readonly UserSettingsStore settingsStore;
    private readonly ILogger<SetupViewModel> logger;

    public SetupViewModel(
        ModelSetupViewModel model,
        VoiceSetupViewModel voice,
        UserSettingsStore settingsStore,
        ILogger<SetupViewModel> logger)
    {
        Model = model;
        Voice = voice;
        this.settingsStore = settingsStore;
        this.logger = logger;
    }

    /// <summary>Raised when the window should close.</summary>
    public event EventHandler? Finished;

    public ModelSetupViewModel Model { get; }

    public VoiceSetupViewModel Voice { get; }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        Voice.RefreshCommand.Execute(null);
        await Model.RefreshCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        Model.DownloadModelCancelCommand.Execute(null);
        Voice.InstallCancelCommand.Execute(null);

        try
        {
            var values = new Dictionary<string, JsonNode?> { [SetupOptions.CompletedKey] = true };
            await settingsStore.SaveSectionValuesAsync(SetupOptions.SectionName, values, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Not fatal: the window simply opens again next time.
            logger.LogWarning(exception, "Could not save the setup state");
        }

        Finished?.Invoke(this, EventArgs.Empty);
    }
}
