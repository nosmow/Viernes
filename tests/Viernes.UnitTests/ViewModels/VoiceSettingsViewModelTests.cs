using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Assistant;
using Viernes.Application.Voice;
using Viernes.Core.Voice;
using Viernes.Infrastructure.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class VoiceSettingsViewModelTests : IDisposable
{
    private readonly TemporaryDirectory folder = new();
    private readonly VoiceListener listener =
        new(new FakeAudioCapture(), new ScriptedSpeechRecognizer(), new VoiceOptions(), new AssistantOptions(), TimeProvider.System);

    [Fact]
    public void Refresh_ListsDefaultFirstAndDoesNotCountAsAChange()
    {
        var viewModel = Create(out var changes);

        viewModel.RefreshDevicesCommand.Execute(null);

        Assert.Equal(2, viewModel.Microphones.Count);
        Assert.Equal("Predeterminado (Micrófono de prueba)", viewModel.SelectedMicrophone!.Name);
        Assert.Empty(changes);
    }

    [Fact]
    public async Task SelectingMicrophone_AppliesSavesAndNotifies()
    {
        var viewModel = Create(out var changes);
        viewModel.RefreshDevicesCommand.Execute(null);

        viewModel.SelectedMicrophone = viewModel.Microphones[1];

        Assert.Equal("mic-1", listener.InputDeviceId);
        Assert.Single(changes);
        Assert.True(await WaitForSavedAsync("mic-1"), "The choice was not saved in time.");
    }

    [Fact]
    public void MutedDefaultMicrophone_IsFlagged()
    {
        var capture = new MutedCapture();
        var viewModel = new VoiceSettingsViewModel(
            capture,
            new FakePlayback(),
            listener,
            new SpeechResponder(new FakeSynthesizer(), new FakePlayback(), new VoiceOptions()),
            new UserSettingsStore(folder.File("settings.json")),
            NullLogger<VoiceSettingsViewModel>.Instance);

        viewModel.RefreshDevicesCommand.Execute(null);

        Assert.True(viewModel.SelectedMicrophone!.IsMuted);
    }

    public void Dispose() => folder.Dispose();

    private VoiceSettingsViewModel Create(out List<EventArgs> changes)
    {
        var viewModel = new VoiceSettingsViewModel(
            new FakeAudioCapture(),
            new FakePlayback(),
            listener,
            new SpeechResponder(new FakeSynthesizer(), new FakePlayback(), new VoiceOptions()),
            new UserSettingsStore(folder.File("settings.json")),
            NullLogger<VoiceSettingsViewModel>.Instance);
        var received = new List<EventArgs>();
        viewModel.MicrophoneChanged += (_, args) => received.Add(args);
        changes = received;
        return viewModel;
    }

    // Saving runs in the background and the file may be read mid-write; retry until it holds the value.
    private async Task<bool> WaitForSavedAsync(string expected)
    {
        for (var attempt = 0; attempt < 300; attempt++)
        {
            try
            {
                if (File.Exists(folder.File("settings.json"))
                    && (await File.ReadAllTextAsync(folder.File("settings.json"), TestContext.Current.CancellationToken)).Contains(expected, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            catch (IOException)
            {
                // Still being written.
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return false;
    }

    private sealed class MutedCapture : Core.Abstractions.IAudioCapture
    {
        public IReadOnlyList<AudioDeviceInfo> ListDevices() => [new AudioDeviceInfo("snowball", "Blue Snowball", true, IsMuted: true)];

        public IAsyncEnumerable<float[]> CaptureAsync(string? deviceId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
