using Viernes.Application.Automation;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.Automation;

public sealed class InstalledApplicationsTests
{
    private static readonly StartMenuEntry[] StartMenu =
    [
        new("Spotify", "SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify"),
        new("Microsoft Edge", "MSEdge"),
        new("Visual Studio Code", "Microsoft.VisualStudioCode"),
        new("Android Studio", @"{6D809377-6AF0-444B-8957-A3773F02200E}\Android\Android Studio\bin\studio64.exe"),
        new("Visual Studio", "VisualStudio.96472065"),
        new("Bloc de notas", "Microsoft.WindowsNotepad_8wekyb3d8bbwe!App"),
    ];

    [Theory]
    [InlineData("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", @"shell:AppsFolder\SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify", "")]
    [InlineData(@"{6D809377-6AF0-444B-8957-A3773F02200E}\VideoLAN\VLC\vlc.exe", @"shell:AppsFolder\{6D809377-6AF0-444B-8957-A3773F02200E}\VideoLAN\VLC\vlc.exe", "vlc")]
    [InlineData(@"C:\Programs\Ollama\ollama app.exe", @"C:\Programs\Ollama\ollama app.exe", "ollama app")]
    [InlineData("steam://rungameid/431960", "steam://rungameid/431960", "")]
    public void FromStartMenu_KeepsPrograms(string appId, string target, string process)
    {
        var application = InstalledApplications.FromStartMenu(new StartMenuEntry(" App ", appId));

        Assert.NotNull(application);
        Assert.Equal("App", application.Name);
        Assert.Equal(target, application.Target);
        Assert.Equal(process, string.Concat(application.ProcessNames));
    }

    [Theory]
    [InlineData("Docs", "https://nodejs.org/")]
    [InlineData("Manual", @"C:\Python314\Doc\html\index.html")]
    [InlineData("Help", @"{6D809377-6AF0-444B-8957-A3773F02200E}\7-Zip\7-zip.chm")]
    [InlineData("Services", @"{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\services.msc")]
    [InlineData("Recycle bin", "::{645FF040-5081-101B-9F08-00AA002F954E}")]
    [InlineData("Uninstall Zoom", @"C:\Zoom\uninstall.exe")]
    public void FromStartMenu_SkipsDocumentsLinksAndUninstallers(string name, string appId) =>
        Assert.Null(InstalledApplications.FromStartMenu(new StartMenuEntry(name, appId)));

    [Theory]
    [InlineData("abre spotify", null)]
    [InlineData("spotify", "Spotify")]
    [InlineData("la app spotifi", "Spotify")]
    [InlineData("edge", "Microsoft Edge")]
    [InlineData("visual studio code", "Visual Studio Code")]
    [InlineData("visual studio", "Visual Studio")]
    [InlineData("studio", null)]
    public void Catalog_FindsInstalledApps(string spoken, string? expected)
    {
        var catalog = new ApplicationCatalog(new AutomationOptions(), new FakeStartMenu(StartMenu));

        Assert.Equal(expected, catalog.Find(spoken)?.Name);
    }

    [Fact]
    public void Catalog_PrefersTheConfiguredEntry()
    {
        var catalog = new ApplicationCatalog(new AutomationOptions(), new FakeStartMenu(StartMenu));

        Assert.Equal("notepad.exe", catalog.Find("bloc de notas")?.Target);
    }

    [Fact]
    public void Catalog_IgnoresInstalledAppsWhenDiscoveryIsOff()
    {
        var catalog = new ApplicationCatalog(new AutomationOptions { DiscoverInstalledApplications = false }, new FakeStartMenu(StartMenu));

        Assert.Null(catalog.Find("spotify"));
    }

    [Fact]
    public void Catalog_ReadsTheStartMenuAgainForAnAppInstalledLater()
    {
        var startMenu = new FakeStartMenu([]);
        var time = new ManualTime();
        var catalog = new ApplicationCatalog(new AutomationOptions(), startMenu, time);
        Assert.Null(catalog.Find("spotify"));

        startMenu.Entries = StartMenu;
        time.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal("Spotify", catalog.Find("spotify")?.Name);
    }

    private sealed class FakeStartMenu(IReadOnlyList<StartMenuEntry> entries) : IStartMenuReader
    {
        public IReadOnlyList<StartMenuEntry> Entries { get; set; } = entries;

        public IReadOnlyList<StartMenuEntry> ReadEntries() => Entries;
    }

    private sealed class ManualTime : TimeProvider
    {
        private long ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => ticks;

        public void Advance(TimeSpan by) => ticks += by.Ticks;
    }
}
