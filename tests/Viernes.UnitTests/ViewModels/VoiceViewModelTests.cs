using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Assistant;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Core.Assistant;
using Viernes.Core.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class VoiceViewModelTests
{
    private readonly AssistantStatusViewModel status = new();
    private readonly FakeSynthesizer synthesizer = new();
    private readonly FakePlayback playback = new();

    [Fact]
    public async Task Toggle_WithoutSpeechModel_ShowsHowToFixIt()
    {
        var (voice, _) = Create(new FakeAudioCapture(), new ScriptedSpeechRecognizer { Failure = VoiceFailure.RecognitionModelMissing });

        await voice.ToggleListeningCommand.ExecuteAsync(null);

        Assert.False(voice.IsListening);
        Assert.Contains("models", status.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpokenCommand_IsAnsweredInChatAndAloud()
    {
        var capture = new FakeAudioCapture { WaitAtEnd = true }.Speech(800).Silence(800);
        var (voice, chat) = Create(capture, new ScriptedSpeechRecognizer("Viernes, ¿cómo estás?"), "Muy bien, gracias.");

        await voice.ToggleListeningCommand.ExecuteAsync(null);
        // The turn runs on the listening thread and the send command reports IsRunning late, so the end of the turn
        // is detected by its effects: the reply was played and the face went back to listening.
        await WaitForAsync(() => playback.Played.Count > 0 && status.State == AssistantState.Listening);

        Assert.True(voice.IsListening);
        Assert.Equal("¿cómo estás?", chat.Messages[0].Text);
        Assert.Equal(["Muy bien, gracias."], playback.Played);
        Assert.Equal(AssistantState.Listening, status.State);
        Assert.Equal(1, synthesizer.PrepareCount);

        await voice.ToggleListeningCommand.ExecuteAsync(null);
        await WaitForAsync(() => !voice.IsListening);
        Assert.Equal(AssistantState.Idle, status.State);
    }

    [Fact]
    public async Task MicrophoneDisconnected_StopsListeningAndExplains()
    {
        var capture = new FakeAudioCapture { FailAtEnd = new VoiceException(VoiceFailure.DeviceDisconnected, "gone") };
        var (voice, _) = Create(capture, new ScriptedSpeechRecognizer());

        await voice.ToggleListeningCommand.ExecuteAsync(null);
        await WaitForAsync(() => !voice.IsListening);

        Assert.Contains("desconectó", status.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TurningMicrophoneOff_FreesTheSpeechModel()
    {
        var recognizer = new ScriptedSpeechRecognizer();
        var (voice, _) = Create(new FakeAudioCapture { WaitAtEnd = true }, recognizer);

        await voice.ToggleListeningCommand.ExecuteAsync(null);
        await voice.ToggleListeningCommand.ExecuteAsync(null);
        await WaitForAsync(() => !voice.IsListening);

        Assert.Equal(1, recognizer.ReleaseCount);
    }

    [Fact]
    public async Task ChangingMicrophone_KeepsTheSpeechModelLoaded()
    {
        var recognizer = new ScriptedSpeechRecognizer();
        var (voice, _) = Create(new FakeAudioCapture { WaitAtEnd = true }, recognizer);

        await voice.ToggleListeningCommand.ExecuteAsync(null);
        await voice.RestartIfListeningAsync();

        Assert.True(voice.IsListening);
        Assert.Equal(0, recognizer.ReleaseCount);
    }

    private (VoiceViewModel Voice, ChatViewModel Chat) Create(
        FakeAudioCapture capture,
        ScriptedSpeechRecognizer recognizer,
        string answer = "Hola.")
    {
        var dispatcher = new InlineUiDispatcher();
        var chat = new ChatViewModel(
            new ConversationService(new ScriptedLanguageModel().Answer(answer), new ConversationSettings()),
            status,
            dispatcher,
            TimeProvider.System,
            new ReplySpeaker(new SpeechResponder(synthesizer, playback, new VoiceOptions()), status, NullLogger<ReplySpeaker>.Instance),
            new ConfirmationViewModel(new InlineUiDispatcher()),
            NullLogger<ChatViewModel>.Instance);
        var listener = new VoiceListener(capture, recognizer, new VoiceOptions(), new AssistantOptions(), TimeProvider.System);
        var answers = new VoiceAnswerRouter(listener, chat.Confirmation, chat, dispatcher);
        var voice = new VoiceViewModel(listener, recognizer, synthesizer, chat, answers, status, dispatcher, NullLogger<VoiceViewModel>.Instance);
        return (voice, chat);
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
