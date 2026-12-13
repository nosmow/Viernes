namespace Viernes.Application.Assistant;

/// <summary>
/// Language and activation phrases, bound from the "Assistant" configuration section.
/// </summary>
public sealed record AssistantOptions
{
    public const string SectionName = "Assistant";

    public const string SupportedLanguage = "es";

    // The configuration binder appends to existing collections, so the default list is applied only when none is configured.
    private static readonly string[] DefaultWakeWords = ["viernes", "hola viernes"];

    public string Language { get; init; } = SupportedLanguage;

    public IReadOnlyList<string> WakeWords { get; init; } = [];

    public IReadOnlyList<string> EffectiveWakeWords => WakeWords.Count > 0 ? WakeWords : DefaultWakeWords;

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (!string.Equals(Language, SupportedLanguage, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"Language '{Language}' is not supported yet; only '{SupportedLanguage}' is available.");
        }

        if (WakeWords.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add("WakeWords cannot contain empty entries.");
        }

        return errors;
    }
}
