namespace Viernes.Application.Voice;

/// <summary>
/// Listening behaviour and audio devices, bound from the "Voice" configuration section.
/// </summary>
public sealed record VoiceOptions
{
    public const string SectionName = "Voice";

    /// <summary>Microphone endpoint id; null uses the Windows default.</summary>
    public string? InputDeviceId { get; init; }

    /// <summary>Speaker endpoint id; null uses the Windows default.</summary>
    public string? OutputDeviceId { get; init; }

    /// <summary>Lowest RMS level (0–1) treated as speech, whatever the measured background noise.</summary>
    public double MinSpeechLevel { get; init; } = 0.01;

    /// <summary>How many times louder than the background noise a frame must be to count as speech.</summary>
    public double NoiseFactor { get; init; } = 3.0;

    public int MinSpeechMilliseconds { get; init; } = 250;

    /// <summary>Silence that ends an utterance.</summary>
    public int EndSilenceMilliseconds { get; init; } = 700;

    public int MaxUtteranceSeconds { get; init; } = 15;

    /// <summary>After hearing only the wake word, how long to wait for the command.</summary>
    public int CommandTimeoutSeconds { get; init; } = 6;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        AddIfOutside(errors, nameof(MinSpeechLevel), MinSpeechLevel, 0.001, 0.5);
        AddIfOutside(errors, nameof(NoiseFactor), NoiseFactor, 1.0, 20.0);
        AddIfOutside(errors, nameof(MinSpeechMilliseconds), MinSpeechMilliseconds, 50, 2_000);
        AddIfOutside(errors, nameof(EndSilenceMilliseconds), EndSilenceMilliseconds, 200, 5_000);
        AddIfOutside(errors, nameof(MaxUtteranceSeconds), MaxUtteranceSeconds, 2, 30);
        AddIfOutside(errors, nameof(CommandTimeoutSeconds), CommandTimeoutSeconds, 1, 30);
        return errors;
    }

    private static void AddIfOutside(List<string> errors, string name, double value, double min, double max)
    {
        if (value < min || value > max)
        {
            errors.Add($"{name} must be between {min} and {max}.");
        }
    }
}
