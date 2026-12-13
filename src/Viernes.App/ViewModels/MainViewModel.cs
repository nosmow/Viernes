using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Configuration;
using Viernes.App.Presentation;

namespace Viernes.App.ViewModels;

/// <summary>
/// Root of the main window: groups the panels and runs the first checks once the window is visible.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly LoadedSettings settings;

    public MainViewModel(
        AssistantStatusViewModel status,
        ChatViewModel chat,
        SettingsViewModel settingsPanel,
        SystemStatusViewModel systemStatus,
        VoiceViewModel voice,
        VoiceSettingsViewModel voiceSettings,
        AutomationViewModel automation,
        LoadedSettings settings)
    {
        Automation = automation;
        Voice = voice;
        VoiceSettings = voiceSettings;
        Status = status;
        Chat = chat;
        Settings = settingsPanel;
        SystemStatus = systemStatus;
        this.settings = settings;
        Settings.PreferencesApplied += (_, _) => SystemStatus.RefreshCommand.Execute(null);
        VoiceSettings.MicrophoneChanged += async (_, _) => await Voice.RestartIfListeningAsync();
    }

    public AssistantStatusViewModel Status { get; }

    public ChatViewModel Chat { get; }

    public SettingsViewModel Settings { get; }

    public SystemStatusViewModel SystemStatus { get; }

    public VoiceViewModel Voice { get; }

    public VoiceSettingsViewModel VoiceSettings { get; }

    public AutomationViewModel Automation { get; }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        await SystemStatus.RefreshCommand.ExecuteAsync(null);

        // Configuration problems are shown last so they are not replaced by the model check.
        if (settings.HasProblems)
        {
            Status.ShowError(UserMessages.ConfigurationProblems(settings.Problems), operationFailed: false);
        }

        VoiceSettings.RefreshDevicesCommand.Execute(null);
        await Settings.RefreshModelsCommand.ExecuteAsync(null);
    }
}
