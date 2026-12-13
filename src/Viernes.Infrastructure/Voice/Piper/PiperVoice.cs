using System.Text.Json;

namespace Viernes.Infrastructure.Voice.Piper;

/// <summary>
/// A Piper voice on disk: the ONNX model and its JSON configuration, which holds the output sample rate.
/// </summary>
internal sealed record PiperVoice(string ModelPath, string ConfigPath)
{
    public static PiperVoice InFolder(string voicesDirectory, string voiceName)
    {
        var modelPath = Path.Combine(voicesDirectory, voiceName + ".onnx");
        return new PiperVoice(modelPath, modelPath + ".json");
    }

    public bool Exists => File.Exists(ModelPath) && File.Exists(ConfigPath);

    /// <exception cref="IOException">The configuration cannot be read.</exception>
    /// <exception cref="JsonException">The configuration has no valid sample rate.</exception>
    public int ReadSampleRate()
    {
        using var stream = File.OpenRead(ConfigPath);
        using var document = JsonDocument.Parse(stream);

        if (document.RootElement.TryGetProperty("audio", out var audio)
            && audio.TryGetProperty("sample_rate", out var rate)
            && rate.TryGetInt32(out var sampleRate)
            && sampleRate > 0)
        {
            return sampleRate;
        }

        throw new JsonException("The voice configuration has no audio.sample_rate.");
    }
}
