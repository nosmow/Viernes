using NAudio.Wave;

namespace Viernes.Infrastructure.Voice.Audio;

/// <summary>
/// Converts synthesized speech (mono 16-bit PCM) into the format the recognizer expects.
/// Used to test recognition with generated speech, without a microphone.
/// </summary>
public static class SpeechAudio
{
    // The resampler keeps a few milliseconds back; trailing silence pushes the end of the speech through.
    private const int FlushSilenceMilliseconds = 200;

    public static float[] ToCaptureSamples(ReadOnlySpan<byte> pcm16, int sampleRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        var converter = new CaptureConverter(new WaveFormat(sampleRate, 16, 1));
        var speech = converter.Convert(pcm16);
        var silence = converter.Convert(new byte[sampleRate * 2 * FlushSilenceMilliseconds / 1000]);
        return [.. speech, .. silence];
    }
}
