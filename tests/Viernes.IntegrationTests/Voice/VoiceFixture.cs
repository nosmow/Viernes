using Viernes.Core.Abstractions;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Voice.Audio;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.IntegrationTests.Voice;

/// <summary>
/// Real Whisper and Piper installed in the user data folder. Tests are skipped when they are missing.
/// The Whisper model can be overridden with VIERNES_WHISPER_MODEL (e.g. ggml-base.bin).
/// </summary>
internal static class VoiceFixture
{
    private const string WhisperModelVariable = "VIERNES_WHISPER_MODEL";

    public static UserDataPaths Paths { get; } = UserDataPaths.FromEnvironment();

    public static WhisperSpeechRecognizer CreateRecognizerOrSkip()
    {
        var options = new WhisperOptions();
        var model = Environment.GetEnvironmentVariable(WhisperModelVariable);

        if (!string.IsNullOrWhiteSpace(model))
        {
            options.Model = model;
        }

        var recognizer = new WhisperSpeechRecognizer(options, Paths.WhisperModelsDirectory);
        Assert.SkipWhen(recognizer.CheckAvailability() is not null, $"Whisper model '{options.Model}' is not installed.");
        return recognizer;
    }

    public static PiperSpeechSynthesizer CreateSynthesizerOrSkip()
    {
        var synthesizer = new PiperSpeechSynthesizer(new PiperOptions(), Paths.PiperDirectory, Paths.VoicesDirectory);
        Assert.SkipWhen(synthesizer.CheckAvailability() is not null, "Piper or its voice is not installed.");
        return synthesizer;
    }

    public static async Task<(byte[] Pcm, int SampleRate)> SynthesizeAsync(ISpeechSynthesizer synthesizer, string text, CancellationToken cancellationToken)
    {
        await using var session = synthesizer.StartSession();
        await session.SpeakAsync(text, cancellationToken);
        session.Complete();
        using var audio = new MemoryStream();

        await foreach (var chunk in session.ReadAudioAsync(cancellationToken))
        {
            audio.Write(chunk.Span);
        }

        return (audio.ToArray(), session.SampleRate);
    }

    public static float[] ToCaptureSamples((byte[] Pcm, int SampleRate) speech) =>
        SpeechAudio.ToCaptureSamples(speech.Pcm, speech.SampleRate);
}
