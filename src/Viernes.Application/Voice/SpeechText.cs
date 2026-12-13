using System.Text.RegularExpressions;

namespace Viernes.Application.Voice;

/// <summary>
/// Removes formatting that makes sense on screen but should not be read aloud (Markdown marks, links, code fences).
/// </summary>
public static partial class SpeechText
{
    public static string Clean(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var withoutLinks = MarkdownLink().Replace(text, "$1");
        var withoutMarks = MarkdownMarks().Replace(withoutLinks, string.Empty);
        var withoutBullets = ListBullet().Replace(withoutMarks, string.Empty);
        return Whitespace().Replace(withoutBullets, " ").Trim();
    }

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"[*_`#>|~]+")]
    private static partial Regex MarkdownMarks();

    [GeneratedRegex(@"(^|\n)\s*(-|\d+\.)\s+")]
    private static partial Regex ListBullet();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
