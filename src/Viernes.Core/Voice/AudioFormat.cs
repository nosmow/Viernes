namespace Viernes.Core.Voice;

/// <summary>
/// Fixed audio formats exchanged between voice components.
/// </summary>
public static class AudioFormat
{
    /// <summary>Microphone audio is delivered as mono 32-bit float samples at this rate, the rate Whisper expects.</summary>
    public const int CaptureSampleRate = 16_000;

    /// <summary>Synthesized audio is mono signed 16-bit little-endian PCM.</summary>
    public const int SynthesisBytesPerSample = 2;
}
