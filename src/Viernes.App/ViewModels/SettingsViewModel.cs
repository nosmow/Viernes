using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Assistant;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.App.ViewModels;

/// <summary>
/// Model, voice and language settings. Model changes are validated, saved and applied without restarting.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IModelSettingsManager settingsManager;
    private readonly ILanguageModelService languageModel;
    private readonly ILogger<SettingsViewModel> logger;

    public SettingsViewModel(
        IModelSettingsManager settingsManager,
        ILanguageModelService languageModel,
        AssistantOptions assistantOptions,
        ILogger<SettingsViewModel> logger)
    {
        this.settingsManager = settingsManager;
        this.languageModel = languageModel;
        this.logger = logger;
        WakeWords = string.Join(", ", assistantOptions.EffectiveWakeWords);
        LoadCurrent();
    }

    /// <summary>Raised after new preferences were saved and the model was swapped.</summary>
    public event EventHandler? PreferencesApplied;

    public ObservableCollection<string> InstalledModels { get; } = [];

    public string LanguageName => "Español";

    public string WakeWords { get; }

    [ObservableProperty]
    public partial string ModelName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double Temperature { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<KeepAliveChoice> KeepAliveChoices { get; private set; } = KeepAliveChoice.Defaults;

    [ObservableProperty]
    public partial KeepAliveChoice? KeepAlive { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    [RelayCommand]
    private async Task RefreshModelsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var models = await languageModel.ListInstalledModelsAsync(cancellationToken);
            InstalledModels.Clear();

            foreach (var model in models)
            {
                InstalledModels.Add(model);
            }

            StatusMessage = Format(UserMessages.ModelsListed, models.Count.ToString(CultureInfo.CurrentCulture));
        }
        catch (LanguageModelException exception)
        {
            StatusMessage = UserMessages.Failure(exception.Failure, languageModel.ModelName);
        }
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var keepAlive = KeepAlive?.Value ?? settingsManager.Current.KeepAlive;
        var preferences = new ModelPreferences(ModelName, Math.Round(Temperature, 2), keepAlive);
        var errors = settingsManager.Validate(preferences);

        if (errors.Count > 0)
        {
            StatusMessage = Format(UserMessages.SettingsInvalid, string.Join(" ", errors));
            return;
        }

        try
        {
            await settingsManager.ApplyAsync(preferences, cancellationToken);
            LoadCurrent();
            StatusMessage = Format(UserMessages.SettingsSaved, ModelName);
            logger.LogInformation(
                "Model preferences applied: {Model}, temperature {Temperature}, keep alive {KeepAlive}", ModelName, Temperature, keepAlive);
            PreferencesApplied?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Could not save model preferences");
            StatusMessage = Format(UserMessages.SettingsNotSaved, exception.Message);
        }
    }

    [RelayCommand]
    private void Revert()
    {
        LoadCurrent();
        StatusMessage = null;
    }

    private void LoadCurrent()
    {
        var current = settingsManager.Current;
        ModelName = current.Model;
        Temperature = current.Temperature;
        KeepAliveChoices = KeepAliveChoice.Including(current.KeepAlive);
        KeepAlive = KeepAliveChoices.First(choice => choice.Value == current.KeepAlive);
    }

    private static string Format(string template, string value) =>
        string.Format(CultureInfo.CurrentCulture, template, value);
}
