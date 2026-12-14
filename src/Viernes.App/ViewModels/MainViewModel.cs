using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Configuration;
using Viernes.App.Presentation;
using Viernes.Application.LanguageModel;

namespace Viernes.App.ViewModels;

/// <summary>
/// Root of the main window: groups the panels and runs the first checks once the window is visible.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly LoadedSettings settings;
    private readonly ModelServerStarter serverStarter;

    public MainViewModel(
        AssistantStatusViewModel status,
        ChatViewModel chat,
        SettingsViewModel settingsPanel,
        SystemStatusViewModel systemStatus,
        VoiceViewModel voice,
        VoiceSettingsViewModel voiceSettings,
        AutomationViewModel automation,
        AboutViewModel about,
        ModelServerStarter serverStarter,
        AppearanceViewModel appearance,
        LoadedSettings settings)
    {
        Appearance = appearance;
        this.serverStarter = serverStarter;
        serverStarter.Starting += (_, _) => IsStartingModelServer = true;
        About = about;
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

        // A pending yes/no question must be seen, so a hidden chat opens for it.
        Chat.Confirmation.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ConfirmationViewModel.IsPending) && Chat.Confirmation.IsPending)
            {
                IsChatOpen = true;
            }
        };
    }

    public AssistantStatusViewModel Status { get; }

    public ChatViewModel Chat { get; }

    public SettingsViewModel Settings { get; }

    public SystemStatusViewModel SystemStatus { get; }

    public VoiceViewModel Voice { get; }

    public VoiceSettingsViewModel VoiceSettings { get; }

    public AutomationViewModel Automation { get; }

    public AboutViewModel About { get; }

    public AppearanceViewModel Appearance { get; }

    /// <summary>True while VIERNES waits for Ollama, which it just started, to answer.</summary>
    [ObservableProperty]
    public partial bool IsStartingModelServer { get; set; }

    /// <summary>True while the settings overlay (status, settings, voice, actions, about) covers the window.</summary>
    [ObservableProperty]
    public partial bool IsSettingsOpen { get; set; }

    /// <summary>True while the conversation is shown beside the face; hidden, the face has the window to itself.</summary>
    [ObservableProperty]
    public partial bool IsChatOpen { get; set; }

    [RelayCommand]
    private void ToggleChat() => IsChatOpen = !IsChatOpen;

    [RelayCommand]
    private void OpenSettings() => IsSettingsOpen = true;

    [RelayCommand]
    private void CloseSettings() => IsSettingsOpen = false;

    /// <summary>Raised at the first start (setup not completed yet) so the window can show the setup dialog.</summary>
    public event EventHandler? FirstRunSetupRequested;

    [RelayCommand]
    private async Task InitializeAsync()
    {
        try
        {
            await serverStarter.EnsureRunningAsync(CancellationToken.None);
        }
        finally
        {
            IsStartingModelServer = false;
        }

        await SystemStatus.RefreshCommand.ExecuteAsync(null);

        // Configuration problems are shown last so they are not replaced by the model check.
        if (settings.HasProblems)
        {
            Status.ShowError(UserMessages.ConfigurationProblems(settings.Problems), operationFailed: false);
        }

        VoiceSettings.RefreshDevicesCommand.Execute(null);
        await Settings.RefreshModelsCommand.ExecuteAsync(null);

        if (!settings.Setup.Completed)
        {
            FirstRunSetupRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Re-checks everything the setup window may have changed (model, voice files).</summary>
    public async Task RefreshAfterSetupAsync()
    {
        await SystemStatus.RefreshCommand.ExecuteAsync(null);
        await Settings.RefreshModelsCommand.ExecuteAsync(null);
    }
}
