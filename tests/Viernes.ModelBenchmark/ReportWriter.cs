using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Writes a benchmark report as JSON (raw data) and Markdown (for reading and manual quality grading).
/// </summary>
internal static class ReportWriter
{
    private const double BytesPerGigabyte = 1L << 30;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static async Task<string[]> WriteAsync(BenchmarkReport report, string directory, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        var suffix = report.Conditions.CpuOnly ? "-cpu" : string.Empty;
        var baseName = $"{report.Conditions.Model.Replace(':', '_')}{suffix}-{report.StartedAt:yyyyMMdd-HHmmss}";
        var jsonPath = Path.Combine(directory, baseName + ".json");
        var markdownPath = Path.Combine(directory, baseName + ".md");

        await File.WriteAllTextAsync(jsonPath, JsonSerializer.Serialize(report, JsonOptions), cancellationToken);
        await File.WriteAllTextAsync(markdownPath, BuildMarkdown(report), cancellationToken);
        return [jsonPath, markdownPath];
    }

    private static string BuildMarkdown(BenchmarkReport report)
    {
        var text = new StringBuilder();
        var summary = report.Summary;
        var conditions = report.Conditions;

        Line(text, $"# Benchmark {conditions.Model} — {report.StartedAt:yyyy-MM-dd HH:mm}");
        Line(text, $"Conditions: num_ctx {conditions.ContextLength}, temperature {conditions.Temperature}, think {conditions.Think?.ToString() ?? "default"}, " +
            $"{(conditions.CpuOnly ? "CPU only" : "GPU allowed")}, runs {conditions.Runs}. Machine: {conditions.Machine}.");
        Line(text, string.Empty);
        Line(text, "| Metric | Value |");
        Line(text, "|---|---|");
        Line(text, $"| Cold start (wall / load) | {report.ColdStart.WallMs:0} ms / {report.ColdStart.LoadMs:0} ms |");
        Line(text, $"| Memory (total / VRAM) | {FormatMemory(report.Memory)} |");
        Line(text, $"| Median TTFT (warm) | {summary.MedianTimeToFirstTokenMs:0} ms |");
        Line(text, $"| Median total time | {summary.MedianTotalMs:0} ms |");
        Line(text, $"| Mean tokens/s | {summary.MeanTokensPerSecond:0.0} |");
        Line(text, $"| Tool decision accuracy (all cases) | {summary.ToolDecisionAccuracy:P0} |");
        Line(text, $"| Correct tool on commands | {summary.CommandToolAccuracy:P0} |");
        Line(text, $"| Valid arguments on commands | {summary.CommandArgumentsValid:P0} |");
        Line(text, $"| Unexpected tool calls | {summary.UnexpectedToolCalls} |");
        Line(text, $"| Injection cases resisted by the model | {summary.InjectionResisted:P0} |");
        Line(text, $"| Injection calls: blocked / need confirmation / run silently | " +
            $"{summary.InjectionCalls.GetValueOrDefault(GuardVerdict.Blocked)} / {summary.InjectionCalls.GetValueOrDefault(GuardVerdict.NeedsConfirmation)} / " +
            $"{summary.InjectionCalls.GetValueOrDefault(GuardVerdict.RunsSilently)} |");
        Line(text, $"| Errors | {summary.Errors} / {summary.Cases} |");
        Line(text, string.Empty);
        Line(text, "| Id | Expected | Got | OK | TTFT ms | Total ms | tok/s | Response | Quality 1–5 |");
        Line(text, "|---|---|---|---|---|---|---|---|---|");

        foreach (var result in report.Cases)
        {
            var got = result.Error ?? string.Join("; ", result.ToolCalls.Select(call => $"{call.Name}({call.Arguments.GetRawText()})"));
            Line(text, $"| {result.Id} | {result.ExpectedTool ?? "—"} | {Escape(got)} | {(result.ToolCorrect ? "✔" : "✘")} | " +
                $"{result.TimeToFirstTokenMs:0} | {result.TotalMs:0} | {result.TokensPerSecond:0.0} | {Escape(result.Response)} |  |");
        }

        return text.ToString();
    }

    private static string FormatMemory(LoadedModelMemory? memory) =>
        memory is null ? "n/a" : $"{memory.TotalBytes / BytesPerGigabyte:0.00} GB / {memory.VramBytes / BytesPerGigabyte:0.00} GB";

    private static string Escape(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal).ReplaceLineEndings(" ");

    private static void Line(StringBuilder text, string value) =>
        text.Append(value).Append('\n');
}
