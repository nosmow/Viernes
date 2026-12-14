using Viernes.Application.Assistant;
using Viernes.Application.Voice;
using Viernes.Core.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Voice;

public sealed class VoiceListenerTests
{
    private static readonly AssistantOptions Assistant = new();

    [Fact]
    public async Task RunAsync_WakeWordWithCommand_RaisesCommand()
    {
        var capture = new FakeAudioCapture().Speech(800).Silence(800).Speech(800).Silence(800);
        var listener = Create(capture, new ScriptedSpeechRecognizer("Viernes, ¿qué hora es?", "Otra conversación"));
        var commands = Collect(listener);

        await listener.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["¿qué hora es?"], commands);
    }

    [Fact]
    public async Task RunAsync_WakeWordAlone_TakesNextUtteranceAsCommand()
    {
        var capture = new FakeAudioCapture().Speech(500).Silence(800).Speech(800).Silence(800);
        var listener = Create(capture, new ScriptedSpeechRecognizer("Viernes.", "Abre el navegador"));
        var commands = Collect(listener);
        var awaiting = new List<bool>();
        listener.AwaitingCommandChanged += (_, value) => awaiting.Add(value);

        await listener.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["Abre el navegador"], commands);
        Assert.Equal([true, false], awaiting);
    }

    [Fact]
    public async Task RunAsync_CommandWindowExpires_IgnoresLaterSpeech()
    {
        var time = new ManualTimeProvider();
        var capture = new FakeAudioCapture().Speech(500).Silence(800).Silence(30).Speech(800).Silence(800);
        capture.BeforeChunk = index => time.Advance(index == 2 ? TimeSpan.FromSeconds(10) : TimeSpan.Zero);
        var listener = Create(capture, new ScriptedSpeechRecognizer("Viernes", "Abre el navegador"), time);
        var commands = Collect(listener);

        await listener.RunAsync(TestContext.Current.CancellationToken);

        Assert.Empty(commands);
    }

    [Fact]
    public async Task RunAsync_Speech_ReportsHearingVoiceUntilItEnds()
    {
        var listener = Create(new FakeAudioCapture().Silence(300).Speech(800).Silence(800), new ScriptedSpeechRecognizer("Hola"));
        var hearing = new List<bool>();
        listener.HearingVoiceChanged += (_, value) => hearing.Add(value);

        await listener.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal([true, false], hearing);
    }

    [Fact]
    public async Task RunAsync_WhilePaused_DoesNotTranscribe()
    {
        var recognizer = new ScriptedSpeechRecognizer("Viernes, apaga todo");
        var listener = Create(new FakeAudioCapture().Speech(800).Silence(800), recognizer);
        listener.IsPaused = true;

        await listener.RunAsync(TestContext.Current.CancellationToken);

        Assert.Empty(recognizer.Utterances);
    }

    [Fact]
    public async Task RunAsync_MicrophoneDisconnected_Throws()
    {
        var capture = new FakeAudioCapture { FailAtEnd = new VoiceException(VoiceFailure.DeviceDisconnected, "gone") };
        var listener = Create(capture, new ScriptedSpeechRecognizer());

        var exception = await Assert.ThrowsAsync<VoiceException>(() => listener.RunAsync(TestContext.Current.CancellationToken));

        Assert.Equal(VoiceFailure.DeviceDisconnected, exception.Failure);
    }

    [Fact]
    public async Task RunAsync_Cancelled_StopsListening()
    {
        var listener = Create(new FakeAudioCapture { WaitAtEnd = true }, new ScriptedSpeechRecognizer());
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listener.RunAsync(cancellation.Token));
    }

    private static VoiceListener Create(FakeAudioCapture capture, ScriptedSpeechRecognizer recognizer, TimeProvider? time = null) =>
        new(capture, recognizer, new VoiceOptions(), Assistant, time ?? new ManualTimeProvider());

    private static List<string> Collect(VoiceListener listener)
    {
        var commands = new List<string>();
        listener.CommandRecognized += (_, command) => commands.Add(command);
        return commands;
    }
}
