namespace Viernes.Application.Voice;

/// <summary>
/// Classifies fixed-size frames as speech or silence by loudness, adapting to the background noise of the room.
/// The noise floor is the quietest frame of the last few seconds: speech always has short pauses, so the floor follows
/// steady noise (a fan, a hum) even when that noise is loud enough to look like speech at first.
/// Cheap enough to run on every frame; the recognizer later rejects loud non-speech.
/// </summary>
public sealed class EnergyVoiceActivityDetector
{
    // About three seconds of 30 ms frames: longer than any pause-free stretch of speech.
    private const int NoiseWindowFrames = 100;

    // Frames (about 300 ms) that only measure the room before any speech is reported.
    private const int WarmUpFrames = 10;

    private readonly double minSpeechLevel;
    private readonly double noiseFactor;
    private readonly double[] recentLevels = new double[NoiseWindowFrames];
    private int recentCount;
    private int nextSlot;
    private double noiseLevel;

    public EnergyVoiceActivityDetector(double minSpeechLevel, double noiseFactor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minSpeechLevel);
        ArgumentOutOfRangeException.ThrowIfLessThan(noiseFactor, 1.0);
        this.minSpeechLevel = minSpeechLevel;
        this.noiseFactor = noiseFactor;
        noiseLevel = minSpeechLevel / noiseFactor;
    }

    public double Threshold => Math.Max(minSpeechLevel, noiseLevel * noiseFactor);

    public bool IsSpeech(ReadOnlySpan<float> frame)
    {
        var level = RootMeanSquare(frame);
        Remember(level);

        // The first frames only measure the room; treating them as speech would cut a phrase out of the noise itself.
        return recentCount > WarmUpFrames && level >= Threshold;
    }

    private void Remember(double level)
    {
        recentLevels[nextSlot] = level;
        nextSlot = (nextSlot + 1) % NoiseWindowFrames;
        recentCount = Math.Min(recentCount + 1, NoiseWindowFrames);

        if (recentCount >= WarmUpFrames)
        {
            noiseLevel = recentLevels.AsSpan(0, recentCount).ToArray().Min();
        }
    }

    public static double RootMeanSquare(ReadOnlySpan<float> frame)
    {
        if (frame.IsEmpty)
        {
            return 0;
        }

        double sum = 0;

        foreach (var sample in frame)
        {
            sum += sample * sample;
        }

        return Math.Sqrt(sum / frame.Length);
    }
}
