using System.Net;
using Viernes.Infrastructure.Windows.Automation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class YouTubeVideoFinderTests
{
    private const string ResultsPage =
        "{\"adSlotRenderer\":{\"videoId\":\"AAAAAAAAAAA\"}},{\"reelItemRenderer\":{\"videoId\":\"BBBBBBBBBBB\"}},"
        + "{\"videoRenderer\":{\"videoId\":\"abc-DEF_123\",\"title\":\"x\"}},{\"videoRenderer\":{\"videoId\":\"zzzzzzzzzzz\"}}";

    [Fact]
    public void ExtractFirstVideoId_SkipsAdsAndShorts() =>
        Assert.Equal("abc-DEF_123", YouTubeVideoFinder.ExtractFirstVideoId(ResultsPage));

    [Fact]
    public async Task FindFirstVideoId_RequestsEncodedSearch()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(ResultsPage);
        var finder = new YouTubeVideoFinder(new HttpClient(handler));

        var videoId = await finder.FindFirstVideoIdAsync("Mon Laferte & más", TestContext.Current.CancellationToken);

        Assert.Equal("abc-DEF_123", videoId);
        Assert.Equal("https://www.youtube.com/results?search_query=Mon%20Laferte%20%26%20m%C3%A1s", handler.RequestUris.Single().AbsoluteUri);
    }

    [Fact]
    public async Task FindFirstVideoId_ReturnsNull_WhenSiteFails()
    {
        var failing = new YouTubeVideoFinder(new HttpClient(FakeHttpMessageHandler.Throwing(new HttpRequestException("offline"))));
        var refused = new YouTubeVideoFinder(new HttpClient(FakeHttpMessageHandler.RespondingWith(string.Empty, HttpStatusCode.TooManyRequests)));

        Assert.Null(await failing.FindFirstVideoIdAsync("x", TestContext.Current.CancellationToken));
        Assert.Null(await refused.FindFirstVideoIdAsync("x", TestContext.Current.CancellationToken));
    }
}
