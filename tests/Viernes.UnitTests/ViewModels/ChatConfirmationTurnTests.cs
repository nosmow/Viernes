using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Conversation;
using Viernes.Application.Tools;
using Viernes.Application.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class ChatConfirmationTurnTests
{
    private readonly AssistantStatusViewModel status = new() { IsListeningEnabled = true };
    private readonly FakePlayback playback = new();
    private readonly ToolTestKit kit = new();
    private readonly ConfirmationViewModel confirmation = new(new InlineUiDispatcher());

    [Fact]
    public async Task VoiceTurn_SpeaksQuestionBeforeListeningAndActsOnSpokenYes()
    {
        kit.Launcher.Running.Add("Paint");
        var chat = CreateChat(new ScriptedLanguageModel().AnswerWithTools(ToolTestKit.Call("close_app", new { app_name = "paint" })));
        var spokenBeforeListening = new List<string>();
        confirmation.VoiceAnswerExpected += (_, _) => spokenBeforeListening.AddRange(playback.Played);

        chat.SubmitVoiceCommand("cierra paint");
        await WaitForAsync(() => confirmation.IsAwaitingVoiceAnswer);
        confirmation.AnswerByVoice("sí");
        await WaitForAsync(() => !chat.SendCommand.IsRunning);

        Assert.Contains(ToolMessages.CloseQuestion("Paint"), string.Join(' ', spokenBeforeListening), StringComparison.Ordinal);
        Assert.Equal(["Paint"], kit.Launcher.Closed);
        Assert.Equal(ToolMessages.AppClosed("Paint"), chat.Messages[1].Text);
        Assert.Contains(ToolMessages.AppClosed("Paint"), string.Join(' ', playback.Played), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TypedTurn_UsesButtonsOnly()
    {
        kit.Launcher.Running.Add("Paint");
        var chat = CreateChat(new ScriptedLanguageModel().AnswerWithTools(ToolTestKit.Call("close_app", new { app_name = "paint" })));
        chat.InputText = "cierra paint";

        var turn = chat.SendCommand.ExecuteAsync(null);
        await WaitForAsync(() => confirmation.IsPending);
        Assert.False(confirmation.IsAwaitingVoiceAnswer);
        confirmation.RejectCommand.Execute(null);
        await turn;

        Assert.Empty(kit.Launcher.Closed);
        Assert.Equal(ToolMessages.Declined, chat.Messages[1].Text);
        Assert.Empty(playback.Played);
    }

    private ChatViewModel CreateChat(ScriptedLanguageModel model)
    {
        var executor = new ToolCallExecutor(new ToolRegistry(kit.Tools, kit.Options), confirmation, kit.Options, TimeProvider.System);
        return new ChatViewModel(
            new ConversationService(model, new ConversationSettings(), TimeProvider.System, executor),
            status,
            new InlineUiDispatcher(),
            TimeProvider.System,
            new ReplySpeaker(new SpeechResponder(new FakeSynthesizer(), playback, new VoiceOptions()), status, NullLogger<ReplySpeaker>.Instance),
            confirmation,
            NullLogger<ChatViewModel>.Instance);
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "Condition not reached in time.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
