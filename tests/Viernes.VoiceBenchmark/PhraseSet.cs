using System.Text.Json;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Benchmark phrases: some start with the wake word and carry an expected command, the rest must not activate it.
/// </summary>
internal sealed record PhraseSet(IReadOnlyList<WakePhrase> Wake, IReadOnlyList<string> Other)
{
    public static PhraseSet Load(string path)
    {
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<PhraseSet>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException($"{path} is empty.");
    }
}

internal sealed record WakePhrase(string Text, string Command);
