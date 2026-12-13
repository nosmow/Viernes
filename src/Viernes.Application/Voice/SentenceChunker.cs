using System.Text;

namespace Viernes.Application.Voice;

/// <summary>
/// Splits a reply that arrives in small pieces into sentences, so speech can start before the model finishes.
/// </summary>
public sealed class SentenceChunker
{
    // Very short pieces ("Sí.") are joined with the next sentence to avoid choppy speech.
    private const int MinSentenceLength = 12;
    private const string SentenceEnds = ".!?;:\n";

    private readonly StringBuilder buffer = new();

    /// <summary>Adds text and returns the sentences it completed, already cleaned for speech.</summary>
    public IReadOnlyList<string> Append(string delta)
    {
        ArgumentNullException.ThrowIfNull(delta);
        buffer.Append(delta);
        List<string>? sentences = null;
        var searchFrom = 0;

        while (FindBoundary(searchFrom) is var boundary && boundary >= 0)
        {
            if (boundary + 1 < MinSentenceLength)
            {
                searchFrom = boundary + 1;
                continue;
            }

            var sentence = SpeechText.Clean(buffer.ToString(0, boundary + 1));
            buffer.Remove(0, boundary + 1);
            searchFrom = 0;

            if (sentence.Length > 0)
            {
                (sentences ??= []).Add(sentence);
            }
        }

        return sentences ?? (IReadOnlyList<string>)[];
    }

    /// <summary>Returns whatever is left once the reply is complete.</summary>
    public string Flush()
    {
        var rest = SpeechText.Clean(buffer.ToString());
        buffer.Clear();
        return rest;
    }

    // A boundary needs whitespace after it, so "3.5" or "v1.2" are never split; the end of the buffer may still grow.
    private int FindBoundary(int searchFrom)
    {
        for (var index = searchFrom; index < buffer.Length - 1; index++)
        {
            if (SentenceEnds.Contains(buffer[index], StringComparison.Ordinal) && char.IsWhiteSpace(buffer[index + 1]))
            {
                return index;
            }

            if (buffer[index] == '\n')
            {
                return index;
            }
        }

        return -1;
    }
}
