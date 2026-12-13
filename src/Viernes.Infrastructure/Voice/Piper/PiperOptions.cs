namespace Viernes.Infrastructure.Voice.Piper;

/// <summary>
/// Text-to-speech settings, bound from the "Piper" configuration section.
/// Piper runs as a separate process; voices live in %LOCALAPPDATA%\Viernes\voices.
/// </summary>
public sealed class PiperOptions
{
    public const string SectionName = "Piper";
    public const string ExecutableName = "piper.exe";

    /// <summary>Full path to piper.exe; null uses %LOCALAPPDATA%\Viernes\piper\piper.exe.</summary>
    public string? ExecutablePath { get; set; }

    /// <summary>Voice name without extension; the folder must hold "{Voice}.onnx" and "{Voice}.onnx.json".</summary>
    public string Voice { get; set; } = "es_MX-claude-high";

    /// <summary>Speaking pace: above 1 is slower, below 1 is faster.</summary>
    public double LengthScale { get; set; } = 1.0;

    public double SentenceSilenceSeconds { get; set; } = 0.2;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (ExecutablePath is not null
            && (!Path.IsPathFullyQualified(ExecutablePath)
                || !string.Equals(Path.GetFileName(ExecutablePath), ExecutableName, StringComparison.OrdinalIgnoreCase)))
        {
            errors.Add("ExecutablePath must be the absolute path of piper.exe.");
        }

        if (!VoiceAssetFile.IsPlainFileName(Voice))
        {
            errors.Add("Voice must be a voice name inside the voices folder.");
        }

        if (LengthScale is < 0.5 or > 2.0)
        {
            errors.Add("LengthScale must be between 0.5 and 2.");
        }

        if (SentenceSilenceSeconds is < 0 or > 2.0)
        {
            errors.Add("SentenceSilenceSeconds must be between 0 and 2.");
        }

        return errors;
    }
}
