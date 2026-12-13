using Viernes.Application.Voice;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Word error rate between the expected and the recognised command, ignoring case, accents and punctuation.
/// </summary>
internal static class WordErrorRate
{
    public static double Compute(string expected, string actual)
    {
        var reference = Words(expected);
        var hypothesis = Words(actual);

        if (reference.Length == 0)
        {
            return hypothesis.Length == 0 ? 0 : 1;
        }

        var previous = Enumerable.Range(0, hypothesis.Length + 1).ToArray();
        var current = new int[hypothesis.Length + 1];

        for (var row = 1; row <= reference.Length; row++)
        {
            current[0] = row;

            for (var column = 1; column <= hypothesis.Length; column++)
            {
                var substitution = previous[column - 1] + (reference[row - 1] == hypothesis[column - 1] ? 0 : 1);
                current[column] = Math.Min(substitution, Math.Min(previous[column], current[column - 1]) + 1);
            }

            (previous, current) = (current, previous);
        }

        return (double)previous[hypothesis.Length] / reference.Length;
    }

    private static string[] Words(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(SpokenWord.Normalize).Where(word => word.Length > 0).ToArray();
}
