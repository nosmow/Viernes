using System.ComponentModel;
using System.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Opens a spotify:search: link, waits for that search's results to settle in the Spotify window and presses Play on the
/// top result through UI Automation (see <see cref="SpotifySearchPage"/>). Spotify's window title becomes
/// "Artist - Song" while it plays, which confirms the press; a press that did not take is repeated. The query is
/// percent-escaped, so it cannot add other parts to the link. Everything ends within the tool time limit.
/// </summary>
public sealed class SpotifyDesktopClient : ISpotifyClient
{
    public const string SearchScheme = "spotify:search:";
    private const string ProcessName = "Spotify";
    private const string PlayingTitleSeparator = " - ";
    private const int MaxPresses = 3;
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(8.5);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan PressWait = TimeSpan.FromSeconds(1.5);

    // The page title changes before the list is redrawn, so the previous results may still show for a moment.
    // A top result that names the query is trusted at once; any other must stay the same this long.
    private static readonly TimeSpan UnrelatedResultSettle = TimeSpan.FromSeconds(1.5);

    public async Task<SpotifyPlayback> PlayAsync(string query, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        query = query.Trim();
        OpenSearch(query);

        var clock = Stopwatch.StartNew();
        string? topResult = null;
        var topResultSince = TimeSpan.Zero;
        var presses = 0;
        var lastPress = TimeSpan.Zero;
        string? titleAtPress = null;

        while (clock.Elapsed < Deadline)
        {
            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
            var (window, title) = FindMainWindow();

            if (window == 0 || !SpotifySearchPage.IsShowing(window, query))
            {
                continue;
            }

            var top = SpotifySearchPage.TopResultName(window);

            if (top != topResult)
            {
                (topResult, topResultSince) = (top, clock.Elapsed);
            }

            if (string.IsNullOrWhiteSpace(top) || !IsSettled(query, top, clock.Elapsed - topResultSince))
            {
                continue;
            }

            if (IsPlaying(title, top, titleAtPress))
            {
                return SpotifyPlayback.Playing;
            }

            if (presses < MaxPresses && (presses == 0 || clock.Elapsed - lastPress >= PressWait) && SpotifySearchPage.TryPlayTopResult(window))
            {
                (presses, lastPress, titleAtPress) = (presses + 1, clock.Elapsed, title);
            }
        }

        return SpotifyPlayback.Searched;
    }

    private static bool IsSettled(string query, string top, TimeSpan shownFor) =>
        shownFor >= UnrelatedResultSettle || query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(word => word.Length >= 3 && SpotifySearchPage.ContainsLoosely(top, word));

    // Playing shows "Artist - Song". It counts when it names the top result (a song or its artist), or when it changed
    // after a press (an album or playlist starts with one of its songs).
    private static bool IsPlaying(string title, string top, string? titleAtPress) =>
        title.Contains(PlayingTitleSeparator, StringComparison.Ordinal)
        && (SpotifySearchPage.ContainsLoosely(title, top) || (titleAtPress is not null && title != titleAtPress));

    private static void OpenSearch(string query)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(SearchScheme + Uri.EscapeDataString(query)) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Windows could not open Spotify: {exception.Message}", exception);
        }
    }

    private static (nint Window, string Title) FindMainWindow()
    {
        (nint, string) found = (0, string.Empty);

        foreach (var process in Process.GetProcessesByName(ProcessName))
        {
            using (process)
            {
                try
                {
                    if (found.Item1 == 0 && !process.HasExited && process.MainWindowHandle != 0)
                    {
                        found = (process.MainWindowHandle, process.MainWindowTitle);
                    }
                }
                catch (InvalidOperationException)
                {
                    // The process ended while it was being read.
                }
            }
        }

        return found;
    }
}
