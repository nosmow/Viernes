namespace Viernes.Application.Voice;

/// <summary>
/// Finds a configured wake phrase ("viernes", "hola viernes") at the start of a transcription and extracts the command after it.
/// </summary>
public sealed class WakeWordMatcher
{
    // Only these may precede the wake phrase, so "el viernes vamos al cine" does not activate the assistant.
    private static readonly HashSet<string> LeadingFillers = new(StringComparer.Ordinal) { "oye", "eh", "ey", "hey", "ok", "okay", "bueno", "ah" };
    // Real words one letter away from a wake word: close enough for the fuzzy match, but said every day.
    // "¿Vienes conmigo…?" activated the assistant in the voice benchmark.
    private static readonly HashSet<string> LookAlikeWords = new(StringComparer.Ordinal) { "vienes" };
    private static readonly char[] CommandLeadingMarks = [',', '.', ':', ';', '-', '!', '¡'];

    private readonly string[][] phrases;

    public WakeWordMatcher(IEnumerable<string> wakePhrases)
    {
        ArgumentNullException.ThrowIfNull(wakePhrases);
        phrases = wakePhrases
            .Select(phrase => Split(phrase).Select(SpokenWord.Normalize).Where(word => word.Length > 0).ToArray())
            .Where(words => words.Length > 0)
            .OrderByDescending(words => words.Length)
            .ToArray();

        if (phrases.Length == 0)
        {
            throw new ArgumentException("At least one wake phrase is required.", nameof(wakePhrases));
        }
    }

    public WakeWordMatch Match(string transcription)
    {
        ArgumentNullException.ThrowIfNull(transcription);
        var words = Split(transcription);
        var normalized = words.Select(SpokenWord.Normalize).ToArray();
        var spoken = Enumerable.Range(0, words.Length).Where(index => normalized[index].Length > 0).ToArray();

        for (var start = 0; start < spoken.Length; start++)
        {
            foreach (var phrase in phrases)
            {
                if (MatchesAt(normalized, spoken, start, phrase))
                {
                    var lastWord = spoken[start + phrase.Length - 1];
                    var command = string.Join(' ', words[(lastWord + 1)..]).TrimStart(CommandLeadingMarks).Trim();
                    return new WakeWordMatch(true, command);
                }
            }

            if (!LeadingFillers.Contains(normalized[spoken[start]]))
            {
                break;
            }
        }

        return WakeWordMatch.None;
    }

    private static bool MatchesAt(string[] normalized, int[] spoken, int start, string[] phrase)
    {
        if (start + phrase.Length > spoken.Length)
        {
            return false;
        }

        for (var offset = 0; offset < phrase.Length; offset++)
        {
            var heard = normalized[spoken[start + offset]];

            if (LookAlikeWords.Contains(heard) || !SpokenWord.SoundsAlike(heard, phrase[offset]))
            {
                return false;
            }
        }

        return true;
    }

    private static string[] Split(string text) =>
        text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
