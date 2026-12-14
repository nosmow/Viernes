using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// play_on_spotify: plays the top Spotify result for a song, artist, album or playlist in the desktop app when the
/// catalog has it; otherwise opens the search in the Spotify web player, where the user picks the result.
/// </summary>
public sealed class PlayOnSpotifyTool : IAssistantTool
{
    public const string WebSearchAddress = "https://open.spotify.com/search/";
    private const string QueryParameter = "query";
    private const string SpotifyName = "spotify";
    private const int MaxQueryLength = 200;
    private readonly ApplicationCatalog catalog;
    private readonly ISpotifyClient spotify;
    private readonly IWebBrowser browser;

    public PlayOnSpotifyTool(ApplicationCatalog catalog, ISpotifyClient spotify, IWebBrowser browser)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this.spotify = spotify ?? throw new ArgumentNullException(nameof(spotify));
        this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "play_on_spotify",
        "Plays a song, artist, album or playlist on Spotify; it opens Spotify itself. Use it whenever the user mentions Spotify.",
        ToolParameter.Text(QueryParameter, "Song, artist, album or playlist, without the word Spotify.", MaxQueryLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var query = arguments.GetString(QueryParameter).Trim();

        return Task.FromResult(new PreparedToolAction(token => PlayAsync(query, token)));
    }

    private async Task<ToolResult> PlayAsync(string query, CancellationToken cancellationToken)
    {
        if (catalog.Find(SpotifyName) is not null)
        {
            var playback = await spotify.PlayAsync(query, cancellationToken).ConfigureAwait(false);
            return ToolResult.Success(playback == SpotifyPlayback.Playing
                ? ToolMessages.SpotifyPlaying(query)
                : ToolMessages.SpotifySearchOpened(query));
        }

        browser.Open(new Uri(WebSearchAddress + Uri.EscapeDataString(query)));
        return ToolResult.Success(ToolMessages.SpotifyWebOpened(query));
    }
}
