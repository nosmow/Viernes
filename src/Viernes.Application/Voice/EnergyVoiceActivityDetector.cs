namespace Viernes.Application.Voice;

/// <summary>
/// Classifies fixed-size frames as speech or silence by loudness, adapting to the background noise of the room.
/// Cheap enough to run on every frame; the recognizer later rejects loud non-speech.
/// </summary>
public sealed class EnergyVoiceActivityDetector
{
    // How fast the noise estimate follows quiet frames; small values ignore short pauses in speech.
    private const double NoiseAdaptationRate = 0.05;

    private readonly double minSpeechLevel;
    private readonly double noiseFactor;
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
        var isSpeech = level >= Threshold;

        if (!isSpeech)
        {
            noiseLevel += (level - noiseLevel) * NoiseAdaptationRate;
        }

        return isSpeech;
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
