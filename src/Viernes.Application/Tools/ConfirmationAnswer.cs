using Viernes.Application.Voice;

namespace Viernes.Application.Tools;

/// <summary>
/// Reads a spoken answer to a confirmation question. Only a clear yes counts; anything else is a no.
/// </summary>
public static class ConfirmationAnswer
{
    private static readonly HashSet<string> YesWords = new(StringComparer.Ordinal)
    {
        "si", "confirmo", "confirmado", "adelante", "hazlo", "dale", "claro", "vale", "ok", "okay", "correcto",
    };

    private static readonly HashSet<string> NoWords = new(StringComparer.Ordinal) { "no", "cancela", "cancelar", "espera", "nunca" };

    public static bool IsYes(string spoken)
    {
        ArgumentNullException.ThrowIfNull(spoken);
        var words = spoken.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(SpokenWord.Normalize).Where(word => word.Length > 0).ToArray();

        // "Sí, pero no" or "no, sí" are ambiguous; ambiguity is a no.
        return words.Length is > 0 and <= 4 && words.Any(YesWords.Contains) && !words.Any(NoWords.Contains);
    }
}
