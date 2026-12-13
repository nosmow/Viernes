using System.Diagnostics;
using Viernes.Application.Assistant;
using Viernes.Application.Voice;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Plays every clip through the real <see cref="VoiceListener"/> with one Whisper configuration and records what it did.
/// </summary>
internal static class RecognitionRun
{
    public static async Task<RunResult> ExecuteAsync(
        string model,
        bool useGpu,
        IReadOnlyList<Clip> clips,
        string modelsDirectory,
        CancellationToken cancellationToken)
    {
        using var recognizer = new WhisperSpeechRecognizer(new WhisperOptions { Model = model, UseGpu = useGpu }, modelsDirectory);
        var load = Stopwatch.StartNew();
        await recognizer.PrepareAsync(cancellationToken);
        load.Stop();
        var results = new List<ClipResult>(clips.Count);

        foreach (var clip in clips)
        {
            results.Add(await RunClipAsync(clip, recognizer, cancellationToken));
            Console.Write('.');
        }

        Console.WriteLine();
        return new RunResult(model, useGpu ? "GPU" : "CPU", recognizer.Runtime ?? "?", load.Elapsed, results);
    }

    private static async Task<ClipResult> RunClipAsync(Clip clip, WhisperSpeechRecognizer recognizer, CancellationToken cancellationToken)
    {
        var listener = new VoiceListener(new ClipCapture(clip.Samples), recognizer, new VoiceOptions(), new AssistantOptions(), TimeProvider.System);
        var commands = new List<string>();
        var latencies = new List<TimeSpan>();
        var transcripts = new List<string>();
        listener.CommandRecognized += (_, command) => commands.Add(command);
        listener.UtteranceHeard += (_, heard) =>
        {
            latencies.Add(heard.Transcription.ProcessingTime);
            transcripts.Add(heard.Transcription.Text);
        };

        await listener.RunAsync(cancellationToken);
        return new ClipResult(clip, commands.FirstOrDefault(), string.Join(" | ", transcripts), latencies);
    }
}
