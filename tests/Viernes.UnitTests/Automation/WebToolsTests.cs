using Viernes.Application.Automation;
using Viernes.Application.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class WebToolsTests
{
    private readonly ToolTestKit kit = new();

    [Fact]
    public async Task SearchWeb_OpensEncodedGoogleSearch()
    {
        var outcome = await kit.RunAsync("search_web", new { query = "recetas de arepas & café" });

        Assert.Equal("https://www.google.com/search?q=recetas%20de%20arepas%20%26%20caf%C3%A9", kit.Browser.Opened.Single().AbsoluteUri);
        Assert.Equal(ToolMessages.SearchOpened("recetas de arepas & café"), outcome.Result.Message);
    }

    [Fact]
    public async Task SearchYouTube_PlaysFirstVideo()
    {
        kit.VideoFinder.VideoId = "dQw4w9WgXcQ";

        var outcome = await kit.RunAsync("search_youtube", new { query = " Mellancollia " });

        Assert.Equal("Mellancollia", kit.VideoFinder.Queries.Single());
        Assert.Equal("https://www.youtube.com/watch?v=dQw4w9WgXcQ", kit.Browser.Opened.Single().AbsoluteUri);
        Assert.Equal(ToolMessages.YouTubeVideoOpened("Mellancollia"), outcome.Result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("short")]
    [InlineData("abc&list=xyz")]
    public async Task SearchYouTube_FallsBackToResults_WhenNoValidVideo(string? videoId)
    {
        kit.VideoFinder.VideoId = videoId;

        var outcome = await kit.RunAsync("search_youtube", new { query = " Mellancollia & más " });

        Assert.Equal("https://www.youtube.com/results?search_query=Mellancollia%20%26%20m%C3%A1s", kit.Browser.Opened.Single().AbsoluteUri);
        Assert.Equal(ToolMessages.YouTubeSearchOpened("Mellancollia & más"), outcome.Result.Message);
    }

    [Fact]
    public async Task SearchYouTube_RejectsOverlongQuery()
    {
        var outcome = await kit.RunAsync("search_youtube", new { query = new string('a', 201) });

        Assert.False(outcome.Result.Succeeded);
        Assert.Empty(kit.Browser.Opened);
    }

    [Theory]
    [InlineData("youtube.com", "https://youtube.com/")]
    [InlineData("https://github.com/dotnet", "https://github.com/dotnet")]
    [InlineData("http://example.org/a?b=1", "http://example.org/a?b=1")]
    [InlineData("www.wikipedia.org:443/wiki", "https://www.wikipedia.org/wiki")]
    public async Task OpenUrl_OpensWebAddresses(string requested, string opened)
    {
        var outcome = await kit.RunAsync("open_url", new { url = requested });

        Assert.True(outcome.Result.Succeeded);
        Assert.Equal(opened, kit.Browser.Opened.Single().AbsoluteUri);
    }

    [Theory]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ms-settings:privacy")]
    [InlineData("mailto:alguien@example.com")]
    [InlineData("https://user:password@example.com")]
    [InlineData("youtube punto com")]
    [InlineData("ftp://example.com")]
    [InlineData("https://intranet")]
    [InlineData("C:\\Windows\\notepad.exe")]
    [InlineData("\\\\server\\share")]
    public async Task OpenUrl_RejectsEverythingElse(string requested)
    {
        var outcome = await kit.RunAsync("open_url", new { url = requested });

        Assert.Equal(ToolMessages.UrlRejected, outcome.Result.Message);
        Assert.Empty(kit.Browser.Opened);
    }

    [Fact]
    public void UrlPolicy_RejectsOverlongAddresses() =>
        Assert.Null(UrlPolicy.TryNormalize("https://example.com/" + new string('a', UrlPolicy.MaxLength)));
}
