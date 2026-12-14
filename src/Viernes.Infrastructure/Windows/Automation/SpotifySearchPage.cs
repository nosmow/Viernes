using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Reads the Spotify window through UI Automation. Spotify is a Chromium app: the search page is a group named after the
/// search ("Buscar Bad+Bunny | Spotify") holding the list labelled "Search results"; its first row is the top result
/// (song, artist, album or playlist) and that row's first button is Play. Only that button is invoked; nothing read here
/// leaves the infrastructure layer. (The page title itself names the song playing, so it cannot identify the search.)
/// </summary>
internal static class SpotifySearchPage
{
    private const string ResultsName = "Search results";

    /// <summary>Whether the window shows a search for <paramref name="query"/>.</summary>
    public static bool IsShowing(nint window, string query)
    {
        var page = Read(() =>
        {
            var results = FindResults(window);
            return results is null ? null : TreeWalker.ControlViewWalker.GetParent(results)?.Current.Name;
        });
        return page is not null && ContainsLoosely(page, query);
    }

    /// <summary>Name of the top result (song, artist, album or playlist), or null while the list is not there.</summary>
    public static string? TopResultName(nint window) => Read(() => FindTopRow(window)?.Current.Name);

    public static bool TryPlayTopResult(nint window) => Read(() =>
    {
        var play = FindTopRow(window)?.FindFirst(TreeScope.Descendants, OfType(ControlType.Button));

        if (play is null || !play.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
        {
            return false;
        }

        ((InvokePattern)pattern).Invoke();
        return true;
    });

    /// <summary>Compares two texts by their letters and digits only, ignoring case, spaces and punctuation.</summary>
    public static bool ContainsLoosely(string text, string part)
    {
        var wanted = LettersAndDigits(part);
        return wanted.Length > 0 && LettersAndDigits(text).Contains(wanted, StringComparison.Ordinal);
    }

    private static AutomationElement? FindTopRow(nint window) =>
        FindResults(window)?.FindFirst(TreeScope.Children, OfType(ControlType.DataItem));

    private static AutomationElement? FindResults(nint window) =>
        AutomationElement.FromHandle(window).FindFirst(
            TreeScope.Descendants,
            new AndCondition(OfType(ControlType.DataGrid), new PropertyCondition(AutomationElement.NameProperty, ResultsName)));

    private static PropertyCondition OfType(ControlType type) => new(AutomationElement.ControlTypeProperty, type);

    private static string LettersAndDigits(string text) =>
        string.Concat(text.Where(char.IsLetterOrDigit)).ToLowerInvariant();

    // The window can close or redraw at any moment; that only means "not yet".
    private static T? Read<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (exception is ElementNotAvailableException or ElementNotEnabledException
            or InvalidOperationException or COMException or ArgumentException)
        {
            return default;
        }
    }
}
