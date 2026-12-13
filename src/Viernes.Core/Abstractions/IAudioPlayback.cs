using Viernes.Core.Voice;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Speaker output for synthesized speech.
/// </summary>
public interface IAudioPlayback
{
    IReadOnlyList<AudioDeviceInfo> ListDevices();

    /// <summary>
    /// Plays mono 16-bit PCM as it arrives and completes once everything was heard.
    /// Cancelling stops the sound immediately.
    /// </summary>
    /// <exception cref="VoiceException">The output device is not available.</exception>
    Task PlayAsync(IAsyncEnumerable<ReadOnlyMemory<byte>> pcm, int sampleRate, string? deviceId, CancellationToken cancellationToken);
}
