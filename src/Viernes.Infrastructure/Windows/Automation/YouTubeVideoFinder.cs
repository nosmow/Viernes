using System.Text.RegularExpressions;
using Viernes.Core.Abstractions;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Reads the YouTube results page (no API key) and keeps only the id of the first regular video result.
/// Ads and shorts use other renderers, so they are skipped. Any failure returns null and the caller falls back to the results page.
/// </summary>
public sealed partial class YouTubeVideoFinder : IVideoFinder
{
    public const string ResultsAddress = "https://www.youtube.com/results?search_query=";
    private const int MaxPageCharacters = 4 * 1024 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);
    private readonly HttpClient httpClient;

    public YouTubeVideoFinder(HttpClient httpClient)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<string?> FindFirstVideoIdAsync(string query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, ResultsAddress + Uri.EscapeDataString(query.Trim()));
            request.Headers.TryAddWithoutValidation("Accept-Language", "es");
            request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");

            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var page = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            return ExtractFirstVideoId(page.Length > MaxPageCharacters ? page[..MaxPageCharacters] : page);
        }
        catch (Exception exception) when (exception is HttpRequestException or RegexMatchTimeoutException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null;
        }
    }

    public static string? ExtractFirstVideoId(string page)
    {
        ArgumentNullException.ThrowIfNull(page);
        var match = FirstVideoPattern().Match(page);
        return match.Success ? match.Groups[1].Value : null;
    }

    [GeneratedRegex("\"videoRenderer\":\\{\"videoId\":\"([A-Za-z0-9_-]{11})\"", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 2000)]
    private static partial Regex FirstVideoPattern();
}
