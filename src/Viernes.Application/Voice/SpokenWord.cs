using System.Text;

namespace Viernes.Application.Voice;

/// <summary>
/// Compares words the way they sound: case, accents and punctuation are ignored, and long words may differ by one letter
/// (speech recognition often writes "Vierne" or "Biernes").
/// </summary>
public static class SpokenWord
{
    private const int MinLengthForTolerance = 5;

    public static string Normalize(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        var builder = new StringBuilder(word.Length);

        // Decomposing first turns "é" into "e" plus a combining accent, which is then skipped with the punctuation.
        foreach (var character in word.Normalize(NormalizationForm.FormD))
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
    }

    /// <summary>Both arguments must already be normalized.</summary>
    public static bool SoundsAlike(string heard, string expected) =>
        heard == expected
        || (expected.Length >= MinLengthForTolerance && Math.Abs(heard.Length - expected.Length) <= 1 && EditDistance(heard, expected) <= 1);

    private static int EditDistance(string first, string second)
    {
        var previous = new int[second.Length + 1];
        var current = new int[second.Length + 1];

        for (var column = 0; column <= second.Length; column++)
        {
            previous[column] = column;
        }

        for (var row = 1; row <= first.Length; row++)
        {
            current[0] = row;

            for (var column = 1; column <= second.Length; column++)
            {
                var substitution = previous[column - 1] + (first[row - 1] == second[column - 1] ? 0 : 1);
                current[column] = Math.Min(substitution, Math.Min(previous[column], current[column - 1]) + 1);
            }

            (previous, current) = (current, previous);
        }

        return previous[second.Length];
    }
}
