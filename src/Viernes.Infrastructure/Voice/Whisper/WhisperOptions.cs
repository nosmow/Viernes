namespace Viernes.Infrastructure.Voice.Whisper;

/// <summary>
/// Speech recognition settings, bound from the "Whisper" configuration section.
/// Model files live in %LOCALAPPDATA%\Viernes\models\whisper.
/// </summary>
public sealed class WhisperOptions
{
    public const string SectionName = "Whisper";

    private const int MaxThreads = 64;

    public string Model { get; set; } = "ggml-small.bin";

    /// <summary>
    /// Used instead of <see cref="Model"/> when no GPU backend loads, if <see cref="Model"/> is a large model too slow on a CPU (≈12 s per phrase).
    /// Empty keeps <see cref="Model"/>.
    /// </summary>
    public string CpuModel { get; set; } = "ggml-small.bin";

    /// <summary>Silero voice activity model used to skip noise before transcribing; empty disables it.</summary>
    public string VadModel { get; set; } = "ggml-silero-v6.2.0.bin";

    public string Language { get; set; } = "es";

    /// <summary>Hint that makes the recognizer spell the wake word correctly.</summary>
    public string Prompt { get; set; } = "Viernes.";

    /// <summary>Uses CUDA or Vulkan when available; without a compatible GPU the CPU is used automatically.</summary>
    public bool UseGpu { get; set; } = true;

    /// <summary>CPU threads; 0 picks half of the logical processors.</summary>
    public int Threads { get; set; }

    public int EffectiveThreads => Threads > 0 ? Threads : Math.Max(1, Environment.ProcessorCount / 2);

    public bool HasVad => !string.IsNullOrWhiteSpace(VadModel);

    public bool HasCpuModel => !string.IsNullOrWhiteSpace(CpuModel) && CpuModel != Model;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (!VoiceAssetFile.IsPlainFileName(Model))
        {
            errors.Add("Model must be a file name inside the models folder.");
        }

        if (HasCpuModel && !VoiceAssetFile.IsPlainFileName(CpuModel))
        {
            errors.Add("CpuModel must be a file name inside the models folder, or empty.");
        }

        if (HasVad && !VoiceAssetFile.IsPlainFileName(VadModel))
        {
            errors.Add("VadModel must be a file name inside the models folder, or empty.");
        }

        if (Language is not { Length: 2 })
        {
            errors.Add("Language must be a two-letter code such as 'es'.");
        }

        if (Threads is < 0 or > MaxThreads)
        {
            errors.Add($"Threads must be between 0 and {MaxThreads}.");
        }

        return errors;
    }
}
