using Viernes.Application.Voice;
using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Matches the words the user said against application names and aliases, tolerating small speech-to-text slips.
/// </summary>
internal sealed class SpokenNameIndex
{
    private static readonly char[] Separators = [' ', '-', '_', '.', ':', '(', ')'];
    private readonly List<(string[] Words, AllowedApplication Application)> names = [];

    public SpokenNameIndex(IEnumerable<AllowedApplication> applications)
    {
        foreach (var application in applications)
        {
            foreach (var name in application.Aliases.Prepend(application.Name))
            {
                var words = Words(name);

                if (words.Length > 0)
                {
                    names.Add((words, application));
                }
            }
        }
    }

    public static string[] Words(string name) =>
        name.Split(Separators, StringSplitOptions.RemoveEmptyEntries)
            .Select(SpokenWord.Normalize)
            .Where(word => word.Length > 0)
            .ToArray();

    /// <summary>The first application whose whole name was said.</summary>
    public AllowedApplication? FindExact(string[] heard) =>
        names.FirstOrDefault(entry => entry.Words.Length == heard.Length && StartsWith(entry.Words, 0, heard)).Application;

    /// <summary>
    /// Applications whose name contains what was said ("edge" in "Microsoft Edge"), with the number of words left over.
    /// </summary>
    public IEnumerable<(AllowedApplication Application, int ExtraWords)> FindPartial(string[] heard)
    {
        foreach (var (words, application) in names)
        {
            for (var start = 0; start + heard.Length <= words.Length; start++)
            {
                if (StartsWith(words, start, heard))
                {
                    yield return (application, words.Length - heard.Length);
                    break;
                }
            }
        }
    }

    private static bool StartsWith(string[] words, int start, string[] heard)
    {
        for (var index = 0; index < heard.Length; index++)
        {
            if (!SpokenWord.SoundsAlike(heard[index], words[start + index]))
            {
                return false;
            }
        }

        return true;
    }
}
