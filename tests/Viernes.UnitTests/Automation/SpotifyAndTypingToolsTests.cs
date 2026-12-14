using Viernes.Application.Automation;
using Viernes.Application.Tools;
using Viernes.Core.Automation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class SpotifyAndTypingToolsTests
{
    private static readonly AutomationOptions WithSpotify = new()
    {
        DiscoverInstalledApplications = false,
        AllowedApplications =
        [
            new() { Name = "Spotify", Target = "spotify.exe", ProcessNames = ["Spotify"] },
            new() { Name = "Bloc de notas", Aliases = ["notepad"], Target = "notepad.exe", ProcessNames = ["Notepad"] },
            new() { Name = "Símbolo del sistema", Aliases = ["cmd"], Target = "cmd.exe", ProcessNames = ["cmd"] },
        ],
    };

    [Fact]
    public async Task PlayOnSpotify_PlaysInDesktopApp_WhenInstalled()
    {
        var kit = new ToolTestKit(WithSpotify);

        var outcome = await kit.RunAsync("play_on_spotify", new { query = " Tusa " });

        Assert.Equal(["Tusa"], kit.Spotify.Searches);
        Assert.Empty(kit.Browser.Opened);
        Assert.Equal(ToolMessages.SpotifyPlaying("Tusa"), outcome.Result.Message);
    }

    [Fact]
    public async Task PlayOnSpotify_SaysSearchIsOpen_WhenPlayCouldNotBePressed()
    {
        var kit = new ToolTestKit(WithSpotify);
        kit.Spotify.Playback = SpotifyPlayback.Searched;

        var outcome = await kit.RunAsync("play_on_spotify", new { query = "Tusa" });

        Assert.True(outcome.Result.Succeeded);
        Assert.Equal(ToolMessages.SpotifySearchOpened("Tusa"), outcome.Result.Message);
    }

    [Fact]
    public async Task PlayOnSpotify_OpensWebPlayer_WhenNotInstalled()
    {
        var kit = new ToolTestKit(new AutomationOptions { DiscoverInstalledApplications = false });

        var outcome = await kit.RunAsync("play_on_spotify", new { query = "Tusa & más" });

        Assert.Empty(kit.Spotify.Searches);
        Assert.Equal("https://open.spotify.com/search/Tusa%20%26%20m%C3%A1s", kit.Browser.Opened.Single().AbsoluteUri);
        Assert.True(outcome.Result.Succeeded);
    }

    [Fact]
    public async Task TypeText_OpensAppThenTypes()
    {
        var kit = new ToolTestKit(WithSpotify);

        var outcome = await kit.RunAsync("type_text", new { app_name = "bloc de notas", text = "Hello World" });

        Assert.Equal(["notepad.exe"], kit.Launcher.Launched);
        Assert.Equal([("Bloc de notas", "Hello World")], kit.Typer.Typed);
        Assert.Equal(ToolMessages.TextTyped("Bloc de notas"), outcome.Result.Message);
    }

    [Fact]
    public async Task TypeText_DoesNotRelaunchRunningApp()
    {
        var kit = new ToolTestKit(WithSpotify);
        kit.Launcher.Running.Add("Bloc de notas");

        await kit.RunAsync("type_text", new { app_name = "notepad", text = "hola" });

        Assert.Empty(kit.Launcher.Launched);
        Assert.Single(kit.Typer.Typed);
    }

    [Theory]
    [InlineData("cmd", "dir")]
    [InlineData("bloc de notas", "linea\nnueva")]
    [InlineData("bloc de notas", "   ")]
    [InlineData("aplicación inventada", "hola")]
    public async Task TypeText_RefusesConsolesControlCharactersAndUnknownApps(string app, string text)
    {
        var kit = new ToolTestKit(WithSpotify);

        var outcome = await kit.RunAsync("type_text", new { app_name = app, text });

        Assert.False(outcome.Result.Succeeded);
        Assert.Empty(kit.Typer.Typed);
        Assert.Empty(kit.Launcher.Launched);
    }

    [Fact]
    public async Task TypeText_ReportsInterruption()
    {
        var kit = new ToolTestKit(WithSpotify);
        kit.Typer.Outcome = TypingOutcome.Interrupted;

        var outcome = await kit.RunAsync("type_text", new { app_name = "bloc de notas", text = "hola" });

        Assert.False(outcome.Result.Succeeded);
        Assert.Equal(ToolMessages.TypingInterrupted("Bloc de notas"), outcome.Result.Message);
    }
}
