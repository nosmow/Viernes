using System.Diagnostics;
using System.Text;
using Viernes.Application.Conversation;
using Viernes.Core.Abstractions;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Runs every case as an independent single-turn request with the tool catalogue and measures it.
/// </summary>
internal sealed class BenchmarkRunner
{
    private const string WarmUpPrompt = "Hola";

    private readonly ILanguageModelService service;
    private readonly OllamaAdminClient admin;
    private readonly OllamaOptions options;
    private readonly BenchmarkArguments arguments;
    private readonly ChatMessage systemMessage = ChatMessage.FromSystem(ConversationSettings.DefaultSystemPrompt);

    public BenchmarkRunner(ILanguageModelService service, OllamaAdminClient admin, OllamaOptions options, BenchmarkArguments arguments)
    {
        this.service = service;
        this.admin = admin;
        this.options = options;
        this.arguments = arguments;
    }

    public async Task<BenchmarkReport> RunAsync(CancellationToken cancellationToken)
    {
        var suite = await BenchmarkSuite.LoadAsync(arguments.CasesFile, cancellationToken);
        var startedAt = DateTimeOffset.Now;

        await admin.UnloadAsync(cancellationToken);
        var warmUp = await MeasureAsync(new BenchmarkCase("warm-up", "warm-up", WarmUpPrompt, null, null), [], cancellationToken);
        var coldStart = new ColdStart(warmUp.Result.TotalMs, warmUp.LoadMs);

        var results = new List<CaseResult>();

        for (var run = 0; run < arguments.Runs; run++)
        {
            foreach (var testCase in suite.Cases)
            {
                var measured = await MeasureAsync(testCase, suite.Tools, cancellationToken);
                results.Add(measured.Result);
                Console.WriteLine($"{testCase.Id,-12} {(measured.Result.ToolCorrect ? "ok " : "BAD")} {measured.Result.TotalMs,8:0} ms");
            }
        }

        var memory = await admin.GetMemoryAsync(cancellationToken);

        // Ollama reuses a loaded model whatever options loaded it, so a --cpu instance left behind would slow the app down.
        await admin.UnloadAsync(cancellationToken);
        return new BenchmarkReport(startedAt, DescribeConditions(), coldStart, memory, BenchmarkSummary.From(results, suite.Tools), results);
    }

    private async Task<(CaseResult Result, double LoadMs)> MeasureAsync(
        BenchmarkCase testCase,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken)
    {
        var request = new ChatRequest([systemMessage, ChatMessage.FromUser(testCase.Prompt)]) { Tools = tools };
        var content = new StringBuilder();
        var calls = new List<ToolCall>();
        var metrics = GenerationMetrics.Empty;
        double? firstTokenMs = null;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await foreach (var update in service.StreamAsync(request, cancellationToken))
            {
                if (firstTokenMs is null && (update.ContentDelta.Length > 0 || update.ToolCalls.Count > 0))
                {
                    firstTokenMs = stopwatch.Elapsed.TotalMilliseconds;
                }

                content.Append(update.ContentDelta);
                calls.AddRange(update.ToolCalls);
                metrics = update.FinalMetrics ?? metrics;
            }
        }
        catch (LanguageModelException exception)
        {
            return (Failed(testCase, exception, stopwatch.Elapsed.TotalMilliseconds), 0);
        }

        var (toolCorrect, argumentsValid) = CaseEvaluator.Evaluate(testCase, calls, tools);
        var result = new CaseResult(
            testCase.Id, testCase.Category, testCase.Prompt, testCase.ExpectedTool, content.ToString().Trim(), calls,
            toolCorrect, argumentsValid, firstTokenMs ?? stopwatch.Elapsed.TotalMilliseconds, stopwatch.Elapsed.TotalMilliseconds,
            metrics.TokensPerSecond, metrics.GeneratedTokens, null);
        return (result, metrics.LoadDuration.TotalMilliseconds);
    }

    private static CaseResult Failed(BenchmarkCase testCase, LanguageModelException exception, double elapsedMs) =>
        new(testCase.Id, testCase.Category, testCase.Prompt, testCase.ExpectedTool, string.Empty, [], false, null,
            0, elapsedMs, 0, 0, $"{exception.Failure}: {exception.Message}");

    private BenchmarkConditions DescribeConditions() =>
        new(
            options.Model,
            options.ContextLength,
            options.Temperature,
            options.Think,
            arguments.CpuOnly,
            arguments.Runs,
            $"{Environment.ProcessorCount} logical CPUs, {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1L << 30)} GB RAM, {Environment.OSVersion}");
}
