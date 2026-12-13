using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.VoiceBenchmark;

// Usage: Viernes.VoiceBenchmark [output.md] [model[:cpu|:gpu] ...]
// Default: every downloaded model on GPU and CPU. Requires Piper and the Whisper models in %LOCALAPPDATA%\Viernes.
string[] defaultRuns =
[
    "ggml-base.bin:gpu", "ggml-small.bin:gpu", "ggml-large-v3-turbo-q5_0.bin:gpu",
    "ggml-base.bin:cpu", "ggml-small.bin:cpu", "ggml-large-v3-turbo-q5_0.bin:cpu",
];
var output = args.Length > 0 ? args[0] : "VOICE_BENCHMARK.md";
var runs = args.Length > 1 ? args[1..] : defaultRuns;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var paths = UserDataPaths.FromEnvironment();
await using var synthesizer = new PiperSpeechSynthesizer(new PiperOptions(), paths.PiperDirectory, paths.VoicesDirectory);

if (synthesizer.CheckAvailability() is { } failure)
{
    Console.Error.WriteLine($"Piper no está listo ({failure}). Instálalo en {paths.PiperDirectory} y la voz en {paths.VoicesDirectory}.");
    return 2;
}

var phrases = PhraseSet.Load(Path.Combine(AppContext.BaseDirectory, "phrases.es.json"));
Console.WriteLine("Generando clips con Piper…");
var clips = await ClipFactory.CreateAsync(phrases, paths, cancellation.Token);
var synthesis = await SynthesisTiming.MeasureAsync(synthesizer, cancellation.Token);
var results = new List<RunResult>();

foreach (var run in runs)
{
    var parts = run.Split(':');
    var useGpu = parts.Length < 2 || !parts[1].Equals("cpu", StringComparison.OrdinalIgnoreCase);
    Console.WriteLine($"{parts[0]} ({(useGpu ? "GPU" : "CPU")}), {clips.Count} clips");
    results.Add(await RecognitionRun.ExecuteAsync(parts[0], useGpu, clips, paths.WhisperModelsDirectory, cancellation.Token));
}

await File.WriteAllTextAsync(output, ReportWriter.Write(results, synthesis, clips.Count, DateTimeOffset.Now), cancellation.Token);
Console.WriteLine($"Informe escrito en {Path.GetFullPath(output)}");
return 0;
