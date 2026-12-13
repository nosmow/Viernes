using Viernes.Application.Voice;
using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Finds an allowed application from the name the user said ("la calculadora", "Bloc de Notas", "notepad").
/// Names outside the list are never resolved, so the model cannot open arbitrary programs.
/// </summary>
public sealed class ApplicationCatalog
{
    private static readonly HashSet<string> LeadingWords = new(StringComparer.Ordinal) { "el", "la", "los", "las", "app", "aplicacion", "programa", "de" };
    private static readonly char[] Separators = [' ', '-', '_', '.'];
    private readonly List<(string[] Words, AllowedApplication Application)> names = [];

    public ApplicationCatalog(AutomationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        Applications = options.EffectiveApplications.Select(entry => entry.ToAllowedApplication()).ToArray();

        foreach (var application in Applications)
        {
            foreach (var name in application.Aliases.Prepend(application.Name))
            {
                names.Add((Words(name), application));
            }
        }
    }

    public IReadOnlyList<AllowedApplication> Applications { get; }

    public AllowedApplication? Find(string spokenName)
    {
        ArgumentNullException.ThrowIfNull(spokenName);
        var heard = Words(spokenName).SkipWhile(LeadingWords.Contains).ToArray();

        if (heard.Length == 0)
        {
            return null;
        }

        foreach (var (words, application) in names)
        {
            if (words.Length == heard.Length && words.Zip(heard).All(pair => SpokenWord.SoundsAlike(pair.Second, pair.First)))
            {
                return application;
            }
        }

        return null;
    }

    private static string[] Words(string name) =>
        name.Split(Separators, StringSplitOptions.RemoveEmptyEntries)
            .Select(SpokenWord.Normalize)
            .Where(word => word.Length > 0)
            .ToArray();
}
