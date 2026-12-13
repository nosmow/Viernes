using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Audio;

/// <summary>
/// Microphone capture through WASAPI. Audio is converted in memory and handed over; it is never stored.
/// </summary>
public sealed class NAudioCapture : IAudioCapture
{
    private const int DeviceBufferMilliseconds = 50;

    public IReadOnlyList<AudioDeviceInfo> ListDevices() => AudioDevices.List(DataFlow.Capture);

    public async IAsyncEnumerable<float[]> CaptureAsync(string? deviceId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = AudioDevices.Resolve(enumerator, DataFlow.Capture, deviceId)
            ?? throw new VoiceException(VoiceFailure.MicrophoneUnavailable, "No microphone is connected.");

        // A muted endpoint still delivers buffers, all silent; listening would silently never react.
        if (device.AudioEndpointVolume.Mute)
        {
            throw new VoiceException(VoiceFailure.MicrophoneMuted, $"The microphone '{device.FriendlyName}' is muted in Windows.");
        }

        await using var recorder = new WasapiRecorderBuilder()
            .WithDevice(device)
            .WithSharedMode()
            .WithEventSync()
            .WithBufferLength(DeviceBufferMilliseconds)
            .Build();
        await using var buffers = recorder.CaptureAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        CaptureConverter? converter = null;
        var started = false;

        while (await MoveNextAsync(buffers, started).ConfigureAwait(false))
        {
            started = true;
            converter ??= new CaptureConverter(recorder.WaveFormat);
            var samples = converter.Convert(buffers.Current.Data.Span);

            if (samples.Length > 0)
            {
                yield return samples;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Capture only ends by itself when the device goes away (unplugged or disabled).
        throw new VoiceException(VoiceFailure.DeviceDisconnected, "The microphone was disconnected.");
    }

    private static async Task<bool> MoveNextAsync(IAsyncEnumerator<AudioBuffer> buffers, bool started)
    {
        try
        {
            return await buffers.MoveNextAsync().ConfigureAwait(false);
        }
        catch (COMException exception)
        {
            throw started
                ? new VoiceException(VoiceFailure.DeviceDisconnected, "The microphone was disconnected.", exception)
                : new VoiceException(VoiceFailure.MicrophoneUnavailable, "The microphone could not be opened.", exception);
        }
    }
}
