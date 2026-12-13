using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Voice;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;
using Viernes.Infrastructure.Configuration;

namespace Viernes.App.ViewModels;

/// <summary>
/// Microphone and speaker selection. A choice is applied and saved at once; a new microphone restarts listening.
/// </summary>
public sealed partial class VoiceSettingsViewModel : ObservableObject
{
    private readonly IAudioCapture capture;
    private readonly IAudioPlayback playback;
    private readonly VoiceListener listener;
    private readonly SpeechResponder responder;
    private readonly UserSettingsStore store;
    private readonly ILogger<VoiceSettingsViewModel> logger;
    private bool isRefreshing;

    public VoiceSettingsViewModel(
        IAudioCapture capture,
        IAudioPlayback playback,
        VoiceListener listener,
        SpeechResponder responder,
        UserSettingsStore store,
        ILogger<VoiceSettingsViewModel> logger)
    {
        this.capture = capture;
        this.playback = playback;
        this.listener = listener;
        this.responder = responder;
        this.store = store;
        this.logger = logger;
    }

    /// <summary>Raised after the user picked another microphone.</summary>
    public event EventHandler? MicrophoneChanged;

    public ObservableCollection<AudioDeviceInfo> Microphones { get; } = [];

    public ObservableCollection<AudioDeviceInfo> Speakers { get; } = [];

    [ObservableProperty]
    public partial AudioDeviceInfo? SelectedMicrophone { get; set; }

    [ObservableProperty]
    public partial AudioDeviceInfo? SelectedSpeaker { get; set; }

    [ObservableProperty]
    public partial string? StatusMessage { get; set; }

    [RelayCommand]
    private void RefreshDevices()
    {
        isRefreshing = true;

        try
        {
            SelectedMicrophone = Fill(Microphones, capture.ListDevices(), listener.InputDeviceId);
            SelectedSpeaker = Fill(Speakers, playback.ListDevices(), responder.OutputDeviceId);
        }
        finally
        {
            isRefreshing = false;
        }
    }

    partial void OnSelectedMicrophoneChanged(AudioDeviceInfo? value)
    {
        if (isRefreshing || value is null || ToSetting(value) == listener.InputDeviceId)
        {
            return;
        }

        listener.InputDeviceId = ToSetting(value);
        MicrophoneChanged?.Invoke(this, EventArgs.Empty);
        SaveCommand.Execute(null);
    }

    partial void OnSelectedSpeakerChanged(AudioDeviceInfo? value)
    {
        if (isRefreshing || value is null || ToSetting(value) == responder.OutputDeviceId)
        {
            return;
        }

        responder.OutputDeviceId = ToSetting(value);
        SaveCommand.Execute(null);
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, JsonNode?>
        {
            [nameof(VoiceOptions.InputDeviceId)] = listener.InputDeviceId,
            [nameof(VoiceOptions.OutputDeviceId)] = responder.OutputDeviceId,
        };

        try
        {
            await store.SaveSectionValuesAsync(VoiceOptions.SectionName, values, cancellationToken);
            StatusMessage = UserMessages.VoiceDevicesSaved;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogError(exception, "Could not save voice devices");
            StatusMessage = string.Format(System.Globalization.CultureInfo.CurrentCulture, UserMessages.SettingsNotSaved, exception.Message);
        }
    }

    [RelayCommand]
    private async Task TestVoiceAsync(CancellationToken cancellationToken)
    {
        StatusMessage = null;

        try
        {
            await using var reply = responder.Start(cancellationToken);
            reply.Append(UserMessages.VoiceSample);
            await reply.CompleteAsync();
        }
        catch (VoiceException exception)
        {
            logger.LogWarning(exception, "Voice test failed: {Failure}", exception.Failure);
            StatusMessage = UserMessages.Voice(exception.Failure);
        }
        catch (OperationCanceledException)
        {
            // The test phrase was interrupted.
        }
    }

    private static AudioDeviceInfo Fill(ObservableCollection<AudioDeviceInfo> target, IReadOnlyList<AudioDeviceInfo> devices, string? selectedId)
    {
        // The default entry names the device it currently means, so a muted default is visible too.
        var current = devices.FirstOrDefault(device => device.IsDefault);
        var systemDefault = new AudioDeviceInfo(
            string.Empty,
            current is null
                ? UserMessages.SystemDefaultDevice
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, UserMessages.SystemDefaultDeviceNamed, current.Name),
            true,
            current?.IsMuted ?? false);
        target.Clear();
        target.Add(systemDefault);

        foreach (var device in devices)
        {
            target.Add(device);
        }

        return target.FirstOrDefault(device => device.Id == selectedId) ?? systemDefault;
    }

    private static string? ToSetting(AudioDeviceInfo? device) =>
        device is null || device.Id.Length == 0 ? null : device.Id;
}
