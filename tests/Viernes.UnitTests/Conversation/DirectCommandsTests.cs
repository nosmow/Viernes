using Viernes.Application.Automation;
using Viernes.Application.Conversation;
using Viernes.Application.Tools;
using Viernes.Core.Automation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Conversation;

public sealed class DirectCommandsTests
{
    [Theory]
    [InlineData("Pausa la música.", "pause")]
    [InlineData("Viernes, pausa", "pause")]
    [InlineData("detén la canción por favor", "pause")]
    [InlineData("Reanuda la música", "play")]
    [InlineData("Pasa a la siguiente canción.", "next")]
    [InlineData("siguiente", "next")]
    [InlineData("otra canción", "next")]
    [InlineData("Vuelve a la canción anterior", "previous")]
    public void MediaPhrases_BecomeMediaControl(string text, string action)
    {
        var call = DirectCommands.Match(text);

        Assert.NotNull(call);
        Assert.Equal(("media_control", action), (call.Name, call.Arguments.GetProperty("action").GetString()));
    }

    [Theory]
    [InlineData("Guarda esto como la rutina modo trabajo.", "modo trabajo")]
    [InlineData("recuerda esto como Modo Música", "modo música")]
    [InlineData("Aprende eso como rutina de la mañana", "de la mañana")]
    [InlineData("guarda como rutina cine", "cine")]
    public void SavePhrases_BecomeSaveRoutine(string text, string name)
    {
        var call = DirectCommands.Match(text);

        Assert.NotNull(call);
        Assert.Equal(("save_routine", name), (call.Name, call.Arguments.GetProperty("name").GetString()));
    }

    [Theory]
    [InlineData("Pausa la música y abre Word")]
    [InlineData("para")]
    [InlineData("¿Qué canción es la siguiente?")]
    [InlineData("Guarda el documento del bloc de notas")]
    [InlineData("guarda el documento como informe")]
    [InlineData("Abre Spotify")]
    public void OtherPhrases_GoToTheModel(string text)
    {
        Assert.Null(DirectCommands.Match(text));
    }

    [Fact]
    public async Task DirectPhrase_RunsTheToolWithoutAskingTheModel()
    {
        var kit = new ToolTestKit();
        var model = new ScriptedLanguageModel();
        var conversation = new ConversationService(model, new ConversationSettings(), TimeProvider.System, kit.Executor);
        var streamed = new List<string>();

        var reply = await conversation.SendStreamingAsync("Pausa la música", streamed.Add, TestContext.Current.CancellationToken);

        Assert.Empty(model.Requests);
        Assert.Equal([MediaCommand.Pause], kit.Media.Sent);
        Assert.Equal(ToolMessages.MediaDone(MediaCommand.Pause), reply.Content);
        Assert.Equal([reply.Content], streamed);
    }

    [Fact]
    public async Task DisabledTool_LeavesThePhraseToTheModel()
    {
        var kit = new ToolTestKit();
        var options = new AutomationOptions { DisabledTools = ["media_control"] };
        var executor = new ToolCallExecutor(new ToolRegistry(kit.Tools, options), kit.Confirmation, options, TimeProvider.System);
        var model = new ScriptedLanguageModel().Answer("No puedo controlar la música.");
        var conversation = new ConversationService(model, new ConversationSettings(), TimeProvider.System, executor);

        await conversation.SendAsync("Pausa la música", TestContext.Current.CancellationToken);

        Assert.Single(model.Requests);
        Assert.Empty(kit.Media.Sent);
    }
}
