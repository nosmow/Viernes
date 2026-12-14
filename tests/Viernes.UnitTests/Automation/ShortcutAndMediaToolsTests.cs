using Viernes.Application.Automation;
using Viernes.Application.Tools;
using Viernes.Core.Automation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class ShortcutAndMediaToolsTests
{
    private static readonly AutomationOptions Apps = new()
    {
        DiscoverInstalledApplications = false,
        AllowedApplications =
        [
            new() { Name = "Bloc de notas", Aliases = ["notepad"], Target = "notepad.exe", ProcessNames = ["Notepad"] },
            new() { Name = "Símbolo del sistema", Aliases = ["cmd"], Target = "cmd.exe", ProcessNames = ["cmd"] },
        ],
    };

    [Theory]
    [InlineData("ctrl+s", KeyModifiers.Control, 0x53, "Ctrl+S")]
    [InlineData("Ctrl + Shift + N", KeyModifiers.Control | KeyModifiers.Shift, 0x4E, "Ctrl+Mayús+N")]
    [InlineData("alt+f4", KeyModifiers.Alt, 0x73, "Alt+F4")]
    [InlineData("enter", KeyModifiers.None, 0x0D, "Intro")]
    [InlineData("F12", KeyModifiers.None, 0x7B, "F12")]
    public void Parse_ReadsShortcuts(string text, KeyModifiers modifiers, int key, string display)
    {
        Assert.Equal(new KeyChord(modifiers, (ushort)key, display), KeyChordParser.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ctrl")]
    [InlineData("win+r")]
    [InlineData("ctrl+ctrl+s")]
    [InlineData("ctrl+s+a")]
    [InlineData("f13")]
    [InlineData("ctrl+é")]
    public void Parse_RejectsUnknownOrIncompleteShortcuts(string text)
    {
        Assert.Null(KeyChordParser.Parse(text));
    }

    [Fact]
    public async Task PressKeys_OpensAppThenPresses_WithoutAskingForSafeShortcut()
    {
        var kit = new ToolTestKit(Apps);

        var outcome = await kit.RunAsync("press_keys", new { app_name = "bloc de notas", keys = "ctrl+s" });

        Assert.Equal(["notepad.exe"], kit.Launcher.Launched);
        Assert.Equal("Ctrl+S", kit.Typer.Pressed.Single().Chord.Display);
        Assert.Empty(kit.Confirmation.Requests);
        Assert.Equal(ToolMessages.KeysPressed("Ctrl+S", "Bloc de notas"), outcome.Result.Message);
    }

    [Theory]
    [InlineData("enter")]
    [InlineData("alt+f4")]
    [InlineData("ctrl+w")]
    [InlineData("delete")]
    public async Task PressKeys_AsksFirst_ForShortcutsThatSendDeleteOrClose(string keys)
    {
        var kit = new ToolTestKit(Apps);
        kit.Confirmation.Answer = false;

        var outcome = await kit.RunAsync("press_keys", new { app_name = "notepad", keys });

        Assert.Single(kit.Confirmation.Requests);
        Assert.Empty(kit.Typer.Pressed);
        Assert.Equal(ToolMessages.Declined, outcome.Result.Message);
    }

    [Theory]
    [InlineData("cmd", "ctrl+v")]
    [InlineData("bloc de notas", "win+r")]
    [InlineData("aplicación inventada", "ctrl+s")]
    public async Task PressKeys_RefusesConsolesUnknownShortcutsAndApps(string app, string keys)
    {
        var kit = new ToolTestKit(Apps);

        var outcome = await kit.RunAsync("press_keys", new { app_name = app, keys });

        Assert.False(outcome.Result.Succeeded);
        Assert.Empty(kit.Typer.Pressed);
        Assert.Empty(kit.Launcher.Launched);
    }

    [Theory]
    [InlineData("pause", MediaCommand.Pause)]
    [InlineData("Next", MediaCommand.Next)]
    [InlineData("previous", MediaCommand.Previous)]
    [InlineData("play", MediaCommand.Play)]
    public async Task MediaControl_SendsCommand(string action, MediaCommand command)
    {
        var kit = new ToolTestKit(Apps);

        var outcome = await kit.RunAsync("media_control", new { action });

        Assert.Equal([command], kit.Media.Sent);
        Assert.Equal(ToolMessages.MediaDone(command), outcome.Result.Message);
    }

    [Fact]
    public async Task MediaControl_SaysNothingIsPlaying_WithoutSession()
    {
        var kit = new ToolTestKit(Apps);
        kit.Media.Outcome = MediaOutcome.NoSession;

        var outcome = await kit.RunAsync("media_control", new { action = "pause" });

        Assert.False(outcome.Result.Succeeded);
        Assert.Equal(ToolMessages.NoMediaPlaying, outcome.Result.Message);
    }

    [Fact]
    public async Task MediaControl_RejectsUnknownAction()
    {
        var kit = new ToolTestKit(Apps);

        var outcome = await kit.RunAsync("media_control", new { action = "louder" });

        Assert.False(outcome.Result.Succeeded);
        Assert.Empty(kit.Media.Sent);
    }
}
