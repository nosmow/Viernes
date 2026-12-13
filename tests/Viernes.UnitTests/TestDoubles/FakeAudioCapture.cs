using System.Runtime.CompilerServices;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Microphone stub that yields prepared chunks, then either ends, fails or waits until cancelled.
/// </summary>
internal sealed class FakeAudioCapture : IAudioCapture
{
    private const int LeadSilenceMilliseconds = 500;
    private readonly List<float[]> chunks = [];

    public VoiceException? FailAtEnd { get; set; }

    public bool WaitAtEnd { get; set; }

    public Action<int>? BeforeChunk { get; set; }

    public FakeAudioCapture Speech(int milliseconds, float level = 0.2f) => Add(milliseconds, level);

    public FakeAudioCapture Silence(int milliseconds) => Add(milliseconds, 0f);

    public IReadOnlyList<AudioDeviceInfo> ListDevices() => [new AudioDeviceInfo("mic-1", "Micrófono de prueba", true)];

    public async IAsyncEnumerable<float[]> CaptureAsync(string? deviceId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var index = 0; index < chunks.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BeforeChunk?.Invoke(index);
            yield return chunks[index];
            await Task.Yield();
        }

        if (FailAtEnd is not null)
        {
            throw FailAtEnd;
        }

        if (WaitAtEnd)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }

    public static float[] Tone(int milliseconds, float level)
    {
        var samples = new float[AudioFormat.CaptureSampleRate * milliseconds / 1000];

        for (var index = 0; index < samples.Length; index++)
        {
            // Alternating sign gives an RMS equal to the level, like a loud vowel.
            samples[index] = index % 2 == 0 ? level : -level;
        }

        return samples;
    }

    private FakeAudioCapture Add(int milliseconds, float level)
    {
        // A real microphone starts with room sound, which the detector measures before it reports speech.
        float[] chunk = chunks.Count == 0 ? [.. Tone(LeadSilenceMilliseconds, 0f), .. Tone(milliseconds, level)] : Tone(milliseconds, level);
        chunks.Add(chunk);
        return this;
    }
}
