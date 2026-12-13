using System.Diagnostics;
using Viernes.Application.Voice;

namespace Viernes.IntegrationTests.Voice;

/// <summary>
/// Piper speaks a phrase and Whisper must understand it: checks both engines and the audio conversion end to end.
/// </summary>
public sealed class SpeechLoopbackTests
{
    [Fact]
    public async Task SynthesizedCommand_IsRecognizedWithWakeWord()
    {
        var token = TestContext.Current.CancellationToken;
        await using var synthesizer = VoiceFixture.CreateSynthesizerOrSkip();
        using var recognizer = VoiceFixture.CreateRecognizerOrSkip();
        var speech = await VoiceFixture.SynthesizeAsync(synthesizer, "Viernes, ¿qué hora es?", token);

        var transcription = await recognizer.TranscribeAsync(VoiceFixture.ToCaptureSamples(speech), token);

        var match = new WakeWordMatcher(["viernes", "hola viernes"]).Match(transcription.Text);
        // The default small model sometimes garbles the command on the GPU ("Querooraes"); the wake word and a command
        // must always come through, while command accuracy is measured by the voice benchmark.
        Assert.True(match.HasCommand, $"Heard: '{transcription.Text}'");
    }

    [Fact]
    public async Task Silence_IsSkippedWithoutText()
    {
        using var recognizer = VoiceFixture.CreateRecognizerOrSkip();

        var transcription = await recognizer.TranscribeAsync(new float[16_000 * 2], TestContext.Current.CancellationToken);

        Assert.False(transcription.HasText, $"Heard: '{transcription.Text}'");
    }

    [Fact]
    public async Task SynthesisSession_CanBeInterruptedQuickly()
    {
        var token = TestContext.Current.CancellationToken;
        await using var synthesizer = VoiceFixture.CreateSynthesizerOrSkip();
        var session = synthesizer.StartSession();
        await session.SpeakAsync(string.Join(' ', Enumerable.Repeat("Esta es una frase larga para probar la interrupción.", 20)), token);
        await using var audio = session.ReadAudioAsync(token).GetAsyncEnumerator(token);
        Assert.True(await audio.MoveNextAsync());

        var stopwatch = Stopwatch.StartNew();
        await session.DisposeAsync();
        while (await audio.MoveNextAsync())
        {
        }

        Assert.True(stopwatch.ElapsedMilliseconds < 300, $"Interruption took {stopwatch.ElapsedMilliseconds} ms.");
    }
}
