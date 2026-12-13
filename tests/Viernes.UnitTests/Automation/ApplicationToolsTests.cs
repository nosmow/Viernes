using Viernes.Application.Automation;
using Viernes.Application.Tools;
using Viernes.Core.Automation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class ApplicationToolsTests
{
    private readonly ToolTestKit kit = new();

    [Theory]
    [InlineData("bloc de notas", "notepad.exe")]
    [InlineData("el Bloc de Notas", "notepad.exe")]
    [InlineData("NOTEPAD", "notepad.exe")]
    [InlineData("la calculadora", "calc.exe")]
    [InlineData("calculadra", "calc.exe")]
    [InlineData("configuracion", "ms-settings:")]
    public async Task OpenApp_ResolvesSpokenNamesFromTheAllowList(string spoken, string target)
    {
        var outcome = await kit.RunAsync("open_app", new { app_name = spoken });

        Assert.True(outcome.Result.Succeeded);
        Assert.Equal([target], kit.Launcher.Launched);
    }

    [Theory]
    [InlineData("cmd")]
    [InlineData("powershell")]
    [InlineData("C:\\Windows\\System32\\cmd.exe")]
    [InlineData("notepad.exe & calc")]
    [InlineData("regedit")]
    public async Task OpenApp_RefusesAnythingOutsideTheAllowList(string spoken)
    {
        var outcome = await kit.RunAsync("open_app", new { app_name = spoken });

        Assert.False(outcome.Result.Succeeded);
        Assert.Equal(ToolMessages.AppNotAllowed(spoken), outcome.Result.Message);
        Assert.Empty(kit.Launcher.Launched);
    }

    [Fact]
    public async Task CloseApp_WhenNotRunning_SaysSoWithoutAsking()
    {
        var outcome = await kit.RunAsync("close_app", new { app_name = "paint" });

        Assert.Equal(ToolMessages.AppNotRunning("Paint"), outcome.Result.Message);
        Assert.Empty(kit.Confirmation.Requests);
    }

    [Fact]
    public async Task CloseApp_NeverClosesFileExplorer()
    {
        var outcome = await kit.RunAsync("close_app", new { app_name = "explorador" });

        Assert.Equal(ToolMessages.AppCannotClose("Explorador de archivos"), outcome.Result.Message);
        Assert.Empty(kit.Launcher.Closed);
    }

    [Theory]
    [InlineData(CloseOutcome.StillOpen)]
    [InlineData(CloseOutcome.NoWindow)]
    public async Task CloseApp_ReportsWhenTheAppStaysOpen(CloseOutcome result)
    {
        kit.Launcher.Running.Add("Calculadora");
        kit.Launcher.CloseResult = result;

        var outcome = await kit.RunAsync("close_app", new { app_name = "calculadora" });

        Assert.False(outcome.Result.Succeeded);
    }

    [Fact]
    public void Catalog_UsesConfiguredListInsteadOfDefaults()
    {
        var options = new AutomationOptions
        {
            AllowedApplications = [new() { Name = "Spotify", Aliases = ["música"], Target = "spotify.exe", ProcessNames = ["Spotify"] }],
        };
        var catalog = new ApplicationCatalog(options);

        Assert.Equal("Spotify", catalog.Find("la musica")?.Name);
        Assert.Null(catalog.Find("bloc de notas"));
    }

    [Theory]
    [InlineData("script.bat")]
    [InlineData("C:\\tools\\run.PS1")]
    [InlineData("acceso.lnk")]
    public void Options_RejectScriptTargets(string target)
    {
        var options = new AutomationOptions { AllowedApplications = [new() { Name = "Script", Target = target }] };

        Assert.NotEmpty(options.Validate());
    }

    [Fact]
    public void Options_DefaultsAreValid() => Assert.Empty(new AutomationOptions().Validate());
}
