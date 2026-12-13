using System.Runtime.CompilerServices;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Feeds a clip to the real listening pipeline in 30 ms pieces, as a microphone would, then ends.
/// </summary>
internal sealed class ClipCapture(float[] samples) : IAudioCapture
{
    private const int ChunkSize = AudioFormat.CaptureSampleRate * 30 / 1000;

    public IReadOnlyList<AudioDeviceInfo> ListDevices() => [];

    public async IAsyncEnumerable<float[]> CaptureAsync(string? deviceId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var offset = 0; offset < samples.Length; offset += ChunkSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return samples.AsSpan(offset, Math.Min(ChunkSize, samples.Length - offset)).ToArray();
        }

        await Task.CompletedTask;
    }
}
