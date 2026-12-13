using Viernes.Application.Conversation;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Voice.Audio;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.ResourceProfile;

/// <summary>
/// Goes through the stages of a voice session (Piper, Whisper, language model, idle, unload) and measures each one.
/// </summary>
internal sealed class ProfileRun(
    PiperSpeechSynthesizer synthesizer,
    WhisperSpeechRecognizer recognizer,
    ConversationService conversation,
    IModelResidency residency,
    OllamaPresence ollama)
{
    private const string Phrase = "Viernes, ¿qué hora es?";
    private const int Repetitions = 3;
    private static readonly TimeSpan IdleWindow = TimeSpan.FromSeconds(10);
    private readonly List<StageResult> stages = [];

    public async Task<IReadOnlyList<StageResult>> ExecuteAsync(CancellationToken cancellationToken)
    {
        await residency.UnloadAsync(cancellationToken);
        await ollama.WaitUntilEmptyAsync(cancellationToken);
        await IdleAsync("Reposo, nada cargado", cancellationToken);

        var speech = await StageAsync("Piper: primera frase (arranca el proceso)", () => SynthesizeAsync(Phrase, cancellationToken));
        await StageAsync("Piper: frase en caliente", () => SynthesizeAsync(Phrase, cancellationToken));

        await StageAsync("Whisper: carga y calentamiento", async () => { await recognizer.PrepareAsync(cancellationToken); return 0; });
        await IdleAsync("Reposo con Whisper y Piper cargados (micrófono encendido, sin hablar)", cancellationToken);

        for (var index = 0; index < Repetitions; index++)
        {
            await StageAsync($"Whisper: transcribir {speech.Length / 16_000.0:0.0} s de voz", () => recognizer.TranscribeAsync(speech, cancellationToken));
        }

        await StageAsync("Modelo de lenguaje: precarga", () => residency.PreloadAsync(cancellationToken));

        for (var index = 0; index < Repetitions; index++)
        {
            conversation.Reset();
            await StageAsync("Modelo de lenguaje: respuesta corta", () => conversation.SendAsync("¿Qué hora es?", cancellationToken));
        }

        await IdleAsync("Reposo con todo cargado", cancellationToken);

        await StageAsync("Modelo de lenguaje: descarga (hasta liberar memoria)", async () =>
        {
            await residency.UnloadAsync(cancellationToken);
            await ollama.WaitUntilEmptyAsync(cancellationToken);
            return 0;
        });
        await StageAsync("Whisper: liberar (micrófono apagado)", async () => { await recognizer.ReleaseAsync(); return 0; });
        return stages;
    }

    private async Task<T> StageAsync<T>(string name, Func<Task<T>> stage)
    {
        var (result, duration, cpu) = await ResourceSampler.MeasureAsync(stage);
        stages.Add(new StageResult(name, ResourceSampler.Take(), duration, cpu));
        Console.WriteLine($"{name,-70} {duration,8:0} ms");
        return result;
    }

    private Task IdleAsync(string name, CancellationToken cancellationToken) =>
        StageAsync(name, async () => { await Task.Delay(IdleWindow, cancellationToken); return 0; });

    private async Task<float[]> SynthesizeAsync(string text, CancellationToken cancellationToken)
    {
        await using var session = synthesizer.StartSession();
        await session.SpeakAsync(text, cancellationToken);
        session.Complete();
        using var pcm = new MemoryStream();

        await foreach (var chunk in session.ReadAudioAsync(cancellationToken))
        {
            pcm.Write(chunk.Span);
        }

        return SpeechAudio.ToCaptureSamples(pcm.ToArray(), session.SampleRate);
    }
}
