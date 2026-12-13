using Viernes.Core.Voice;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Microphone input. Audio stays in memory: nothing is written to disk.
/// </summary>
public interface IAudioCapture
{
    IReadOnlyList<AudioDeviceInfo> ListDevices();

    /// <summary>
    /// Yields mono samples at <see cref="AudioFormat.CaptureSampleRate"/> until cancelled.
    /// A null or unknown <paramref name="deviceId"/> uses the default microphone.
    /// </summary>
    /// <exception cref="VoiceException">No microphone is available or the device was disconnected.</exception>
    IAsyncEnumerable<float[]> CaptureAsync(string? deviceId, CancellationToken cancellationToken);
}
