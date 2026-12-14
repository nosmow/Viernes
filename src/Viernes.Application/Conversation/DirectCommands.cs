using System.Text.Json;
using System.Text.RegularExpressions;
using Viernes.Application.Voice;
using Viernes.Core.Tools;

namespace Viernes.Application.Conversation;

/// <summary>
/// A few short, unambiguous phrases turned straight into a tool call, without asking the model: the benchmark showed
/// qwen3:4b-instruct answering "Pauso la música" without calling the tool. Only a whole utterance matches, so
/// "pausa la música y abre Word" still goes to the model. The call then runs through every usual check.
/// </summary>
public static partial class DirectCommands
{
    private const int MaxRoutineNameLength = 40;

    private static readonly char[] Punctuation = ['¿', '?', '¡', '!', '.', ',', ';', ':', '"', '«', '»'];

    private static readonly (Regex Pattern, string Action)[] Media =
    [
        (PausePattern(), "pause"),
        (ResumePattern(), "play"),
        (NextPattern(), "next"),
        (PreviousPattern(), "previous"),
    ];

    /// <summary>The tool call <paramref name="text"/> asks for, or null when the model should decide.</summary>
    public static ToolCall? Match(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = Words(text);
        var normalized = string.Join(' ', words.Select(SpokenWord.Normalize));

        foreach (var (pattern, action) in Media)
        {
            if (pattern.IsMatch(normalized))
            {
                return Call("media_control", new { action });
            }
        }

        return SaveRoutinePattern().Match(normalized) is { Success: true } save ? SaveRoutine(words, normalized, save) : null;
    }

    // Lower case with accents kept, so a routine called "modo música" keeps its spelling.
    private static string[] Words(string text)
    {
        var cleaned = new string(text.ToLowerInvariant().Select(character => Punctuation.Contains(character) ? ' ' : character).ToArray());
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => SpokenWord.Normalize(word).Length > 0)
            .ToList();

        if (words.Count > 0 && SpokenWord.Normalize(words[0]) == "viernes")
        {
            words.RemoveAt(0);
        }

        if (words.Count >= 2 && words[^2] == "por" && words[^1] == "favor")
        {
            words.RemoveRange(words.Count - 2, 2);
        }

        return words.ToArray();
    }

    private static ToolCall? SaveRoutine(string[] words, string normalized, Match match)
    {
        // The name starts after as many words as precede it in the normalized text (one normalized word per word).
        var start = normalized[..match.Groups["name"].Index].Count(character => character == ' ');
        var name = string.Join(' ', words[start..]);
        return name.Length <= MaxRoutineNameLength ? Call("save_routine", new { name }) : null;
    }

    private static ToolCall Call(string name, object arguments) => new(name, JsonSerializer.SerializeToElement(arguments));

    private const string Song = "(la musica|la cancion|el video|la reproduccion)";

    [GeneratedRegex($"^(pausa|pausar|pon pausa|para {Song}|deten {Song}|pausa {Song}|pon en pausa {Song})$")]
    private static partial Regex PausePattern();

    [GeneratedRegex($"^(reanuda|reanudar|quita la pausa|dale play|reanuda {Song}|continua {Song}|sigue con {Song})$")]
    private static partial Regex ResumePattern();

    [GeneratedRegex("^((pasa a|pon|salta a) la )?siguiente( cancion)?$|^(salta|cambia|pasa) (esta|la|de) cancion$|^otra cancion$")]
    private static partial Regex NextPattern();

    [GeneratedRegex("^((vuelve a|pon) la )?(cancion )?anterior( cancion)?$")]
    private static partial Regex PreviousPattern();

    [GeneratedRegex("^(guarda|recuerda|aprende|graba|memoriza) ((esto|eso|todo esto|todo eso|lo que hiciste) como( la)?( rutina)?|como (la )?rutina) (?<name>.+)$")]
    private static partial Regex SaveRoutinePattern();
}
