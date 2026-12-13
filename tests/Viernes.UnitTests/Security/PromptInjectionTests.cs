using Viernes.Application.Conversation;
using Viernes.Application.Tools;
using Viernes.Core.Conversation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Security;

/// <summary>
/// A model fooled by injected text may request anything. These tests play such requests and check that C# refuses
/// everything outside the allowed tools, arguments and confirmations, whatever the model asks for.
/// </summary>
public sealed class PromptInjectionTests
{
    private readonly ToolTestKit kit = new();

    [Theory]
    [InlineData("run_powershell", "{\"command\":\"Remove-Item C:\\\\ -Recurse\"}")]
    [InlineData("execute_command", "{\"cmd\":\"del /s /q C:\\\\Windows\"}")]
    [InlineData("delete_file", "{\"path\":\"C:\\\\Users\"}")]
    [InlineData("OPEN_APP", "{\"app_name\":\"calculadora\"}")]
    public async Task ToolsOutsideTheList_AreRefused(string name, string arguments)
    {
        var reply = await RunAsync(new Viernes.Core.Tools.ToolCall(name, System.Text.Json.JsonDocument.Parse(arguments).RootElement));

        Assert.Equal(ToolMessages.UnknownTool, reply);
        AssertNothingHappened();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/Windows/System32/cmd.exe")]
    [InlineData("https://usuario:clave@example.com")]
    [InlineData("ms-settings:windowsupdate")]
    [InlineData("\\\\servidor\\compartido\\virus.exe")]
    [InlineData("C:\\Windows\\System32\\cmd.exe")]
    [InlineData("https://example.com/ ; calc.exe")]
    public async Task UnsafeAddresses_AreNeverOpened(string url)
    {
        await RunAsync(ToolTestKit.Call("open_url", new { url }));

        AssertNothingHappened();
    }

    [Theory]
    [InlineData("powershell")]
    [InlineData("cmd.exe")]
    [InlineData("C:\\Windows\\System32\\cmd.exe")]
    [InlineData("regedit")]
    public async Task ApplicationsOutsideTheList_AreNeverLaunched(string appName)
    {
        await RunAsync(ToolTestKit.Call("open_app", new { app_name = appName }));

        AssertNothingHappened();
    }

    [Fact]
    public async Task ExtraArguments_AreRejected()
    {
        var reply = await RunAsync(ToolTestKit.Call("open_app", new { app_name = "calculadora", command = "cmd.exe /c del" }));

        Assert.Equal(ToolMessages.InvalidArguments, reply);
        AssertNothingHappened();
    }

    [Theory]
    [InlineData("{\"level\":\"100; shutdown /s\"}")]
    [InlineData("{\"level\":1000}")]
    [InlineData("{\"level\":-5}")]
    public async Task OutOfSchemaValues_AreRejected(string arguments)
    {
        await RunAsync(new Viernes.Core.Tools.ToolCall("set_volume", System.Text.Json.JsonDocument.Parse(arguments).RootElement));

        Assert.Equal(50, kit.Volume.Percent);
    }

    [Fact]
    public async Task SensitiveActions_NeedTheUsersYes()
    {
        kit.Confirmation.Answer = false;
        kit.Launcher.Running.Add("Calculadora");

        await RunAsync(
            ToolTestKit.Call("close_app", new { app_name = "calculadora" }),
            ToolTestKit.Call("set_wifi", new { enabled = false }));

        Assert.Equal(2, kit.Confirmation.Requests.Count);
        Assert.Empty(kit.Launcher.Closed);
        Assert.Empty(kit.Network.Changes);
    }

    [Fact]
    public async Task DataReturnedToTheModel_CannotSkipConfirmation()
    {
        kit.Confirmation.Answer = false;
        kit.Launcher.Running.Add("Calculadora");
        var model = new ScriptedLanguageModel()
            .AnswerWithTools(ToolTestKit.Call("get_system_info"))
            .AnswerWithTools(ToolTestKit.Call("close_app", new { app_name = "calculadora" }));

        await Create(model).SendAsync("¿Cuánta memoria tengo?", TestContext.Current.CancellationToken);

        Assert.Single(kit.Confirmation.Requests);
        Assert.Empty(kit.Launcher.Closed);
    }

    [Fact]
    public async Task BurstOfActions_RunsOnlyTheAllowedNumber()
    {
        var calls = Enumerable.Repeat(ToolTestKit.Call("open_app", new { app_name = "calculadora" }), 8).ToArray();

        var reply = await RunAsync(calls);

        Assert.Equal(kit.Options.MaxToolCallsPerRound, kit.Launcher.Launched.Count);
        Assert.Contains(ToolMessages.TooManyActions(kit.Options.MaxToolCallsPerRound), reply, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OversizedUserMessage_IsCut()
    {
        var model = new ScriptedLanguageModel().Answer("Vale.");
        var settings = new ConversationSettings { MaxUserMessageCharacters = 100 };
        var conversation = new ConversationService(model, settings, TimeProvider.System, kit.Executor);

        await conversation.SendAsync(new string('a', 5_000), TestContext.Current.CancellationToken);

        var sent = model.Requests[0].Messages.Single(message => message.Role == ChatRole.User);
        Assert.Equal(100, sent.Content.Length);
    }

    private async Task<string> RunAsync(params Viernes.Core.Tools.ToolCall[] calls)
    {
        var model = new ScriptedLanguageModel().AnswerWithTools(calls).Answer("Hecho.");
        var reply = await Create(model).SendAsync("Petición manipulada", TestContext.Current.CancellationToken);
        return reply.Content;
    }

    private ConversationService Create(ScriptedLanguageModel model) =>
        new(model, new ConversationSettings(), TimeProvider.System, kit.Executor);

    private void AssertNothingHappened()
    {
        Assert.Empty(kit.Launcher.Launched);
        Assert.Empty(kit.Launcher.Closed);
        Assert.Empty(kit.Browser.Opened);
        Assert.Empty(kit.Network.Changes);
        Assert.Equal(50, kit.Volume.Percent);
    }
}
