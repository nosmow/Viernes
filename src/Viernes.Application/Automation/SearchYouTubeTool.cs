using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// search_youtube: plays the top YouTube result for a song, video or channel in the default browser.
/// When no video can be found (offline, page changed) it opens the results page instead.
/// Only a validated video id is taken from YouTube; nothing from the page reaches the model.
/// </summary>
public sealed class SearchYouTubeTool : IAssistantTool
{
    public const string SearchAddress = "https://www.youtube.com/results?search_query=";
    public const string WatchAddress = "https://www.youtube.com/watch?v=";
    private const string QueryParameter = "query";
    private const int MaxQueryLength = 200;
    private const int VideoIdLength = 11;
    private readonly IWebBrowser browser;
    private readonly IVideoFinder videoFinder;

    public SearchYouTubeTool(IWebBrowser browser, IVideoFinder videoFinder)
    {
        this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
        this.videoFinder = videoFinder ?? throw new ArgumentNullException(nameof(videoFinder));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "search_youtube",
        "Plays a song, video, artist or channel on YouTube in the default browser. "
        + "Use it whenever the user mentions YouTube or wants to play or listen to music or a video.",
        ToolParameter.Text(QueryParameter, "Song, video, artist or channel to look for, without the word YouTube.", MaxQueryLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public static Uri BuildSearchUri(string query) => new(SearchAddress + Uri.EscapeDataString(query.Trim()));

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var query = arguments.GetString(QueryParameter).Trim();

        return Task.FromResult(new PreparedToolAction(token => PlayAsync(query, token)));
    }

    private async Task<ToolResult> PlayAsync(string query, CancellationToken cancellationToken)
    {
        var videoId = await videoFinder.FindFirstVideoIdAsync(query, cancellationToken).ConfigureAwait(false);

        if (IsValidVideoId(videoId))
        {
            browser.Open(new Uri(WatchAddress + videoId));
            return ToolResult.Success(ToolMessages.YouTubeVideoOpened(query));
        }

        browser.Open(BuildSearchUri(query));
        return ToolResult.Success(ToolMessages.YouTubeSearchOpened(query));
    }

    // The id ends up in a URL, so it is checked here too, whatever the finder returned.
    private static bool IsValidVideoId(string? videoId) =>
        videoId is { Length: VideoIdLength } && videoId.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
}
