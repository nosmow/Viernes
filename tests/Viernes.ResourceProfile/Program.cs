using System.Globalization;
using Viernes.Application.Conversation;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;
using Viernes.ResourceProfile;

// Usage: Viernes.ResourceProfile [--cpu] [output.md]
// Needs Ollama with the default model, Piper and the Whisper model in %LOCALAPPDATA%\Viernes. Appends a section to output.md.
var cpuOnly = args.Contains("--cpu", StringComparer.OrdinalIgnoreCase);
var output = args.FirstOrDefault(arg => !arg.StartsWith("--", StringComparison.Ordinal)) ?? "RESOURCE_PROFILE.md";

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var paths = UserDataPaths.FromEnvironment();
var ollamaOptions = new OllamaOptions { GpuLayers = cpuOnly ? 0 : null };
var whisperOptions = new WhisperOptions { UseGpu = !cpuOnly };
using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
await using var synthesizer = new PiperSpeechSynthesizer(new PiperOptions(), paths.PiperDirectory, paths.VoicesDirectory);
using var recognizer = new WhisperSpeechRecognizer(whisperOptions, paths.WhisperModelsDirectory);

if (synthesizer.CheckAvailability() is not null || recognizer.CheckAvailability() is not null)
{
    Console.Error.WriteLine($"Faltan Piper o el modelo de Whisper en {paths.RootDirectory}.");
    return 2;
}

var conversation = new ConversationService(new OllamaLanguageModelService(httpClient, ollamaOptions), new ConversationSettings());
var run = new ProfileRun(
    synthesizer,
    recognizer,
    conversation,
    new OllamaModelResidency(httpClient, () => ollamaOptions),
    new OllamaPresence(httpClient, ollamaOptions.BaseUrl));
var stages = await run.ExecuteAsync(cancellation.Token);

var title = $"{(cpuOnly ? "Solo CPU" : "GPU permitida")} — {DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}";
var conditions = $"LLM `{ollamaOptions.Model}` (num_ctx {ollamaOptions.ContextLength}), Whisper `{whisperOptions.Model}`, voz `{new PiperOptions().Voice}`. " +
    $"Equipo: {Environment.ProcessorCount} hilos lógicos, {Environment.OSVersion.VersionString}.";
await File.AppendAllTextAsync(output, ReportWriter.Write(title, conditions, stages), cancellation.Token);
Console.WriteLine($"Informe añadido a {Path.GetFullPath(output)}");
return 0;
