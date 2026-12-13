using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Core.Assistant;
using Viernes.Core.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class ChatVoiceTurnTests
{
    private readonly AssistantStatusViewModel status = new() { IsListeningEnabled = true };
    private readonly FakeSynthesizer synthesizer = new();
    private readonly FakePlayback playback = new();

    [Fact]
    public async Task SubmitVoiceCommand_SpeaksReplyAndKeepsTypedText()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Son las tres de la tarde."));
        chat.InputText = "borrador sin enviar";

        Assert.True(chat.SubmitVoiceCommand("¿qué hora es?"));
        await WaitUntilIdleAsync(chat);

        Assert.Equal("¿qué hora es?", chat.Messages[0].Text);
        Assert.Equal(["Son las tres de la tarde."], playback.Played);
        Assert.Equal("borrador sin enviar", chat.InputText);
        Assert.Equal(AssistantState.Listening, status.State);
    }

    [Fact]
    public async Task TypedMessage_IsNotSpoken()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Hola."));
        chat.InputText = "Hola";

        await chat.SendCommand.ExecuteAsync(null);

        Assert.Empty(synthesizer.Sessions);
    }

    [Fact]
    public async Task VoiceProblem_KeepsWrittenReplyAndShowsBanner()
    {
        synthesizer.Failure = VoiceFailure.VoiceModelMissing;
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Respuesta escrita."));

        chat.SubmitVoiceCommand("hola");
        await WaitUntilIdleAsync(chat);

        Assert.Equal("Respuesta escrita.", chat.Messages[1].Text);
        Assert.True(status.HasError);
    }

    [Fact]
    public async Task Cancel_StopsSpeakingReply()
    {
        playback.ChunkDuration = TimeSpan.FromSeconds(30);
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Una respuesta larga que se está leyendo en voz alta."));

        chat.SubmitVoiceCommand("cuéntame algo");
        await Task.Delay(100, TestContext.Current.CancellationToken);
        chat.SendCancelCommand.Execute(null);
        await WaitUntilIdleAsync(chat);

        Assert.Equal("Respuesta cancelada.", chat.Messages[1].Note);
        Assert.True(synthesizer.Sessions[0].IsDisposed);
    }

    [Fact]
    public async Task SubmitVoiceCommand_WhileBusy_IsRejected()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Hang());
        chat.InputText = "Hola";
        _ = chat.SendCommand.ExecuteAsync(null);

        Assert.False(chat.SubmitVoiceCommand("otra cosa"));

        chat.SendCancelCommand.Execute(null);
        await WaitUntilIdleAsync(chat);
    }

    private static async Task WaitUntilIdleAsync(ChatViewModel chat)
    {
        while (chat.SendCommand.IsRunning)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }

    private ChatViewModel CreateChat(ScriptedLanguageModel model) =>
        new(
            new ConversationService(model, new ConversationSettings()),
            status,
            new InlineUiDispatcher(),
            TimeProvider.System,
            new ReplySpeaker(new SpeechResponder(synthesizer, playback, new VoiceOptions()), status, NullLogger<ReplySpeaker>.Instance),
            new ConfirmationViewModel(new InlineUiDispatcher()),
            NullLogger<ChatViewModel>.Instance);
}
