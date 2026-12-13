using System.Globalization;
using System.Text;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Writes the benchmark results as Markdown. Only metrics and the benchmark's own phrases appear; no user audio exists.
/// </summary>
internal static class ReportWriter
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-ES");

    public static string Write(IReadOnlyList<RunResult> runs, (TimeSpan Cold, TimeSpan Warm) synthesis, int clipCount, DateTimeOffset date)
    {
        var report = new StringBuilder();
        Line(report, $"# Benchmark de voz ({date:yyyy-MM-dd})");
        Line(report, string.Empty);
        Line(report, $"{clipCount} clips generados con Piper `es_MX-claude-high` (2 ritmos × 3 niveles de ruido), procesados por el `VoiceListener` real.");
        Line(report, "Activación = frases con palabra clave que produjeron un comando. Falsa activación = frases sin palabra clave que produjeron uno.");
        Line(report, string.Empty);
        Line(report, "| Modelo | Disp. | Runtime | Carga | Activación | Falsas act. | WER comando | Comando exacto | Latencia media | Latencia p95 |");
        Line(report, "|---|---|---|---|---|---|---|---|---|---|");

        foreach (var run in runs)
        {
            Line(report, $"| `{run.Model}` | {run.Device} | {run.Runtime} | {Ms(run.LoadTime)} | {Pct(run.ActivationRate)} | {Pct(run.FalseActivationRate)} | {Pct(run.MeanCommandWordErrorRate)} | {Pct(run.ExactCommandRate)} | {Ms(run.MeanLatency)} | {Ms(run.P95Latency)} |");
        }

        WriteConditions(report, runs);
        Line(report, string.Empty);
        Line(report, $"Piper, primer audio de una frase: proceso en frío {Ms(synthesis.Cold)}, proceso precalentado {Ms(synthesis.Warm)}.");
        WriteMisses(report, runs);
        return report.ToString();
    }

    private static void WriteConditions(StringBuilder report, IReadOnlyList<RunResult> runs)
    {
        var conditions = runs[0].Clips.Select(result => result.Clip.Condition).Distinct().ToArray();
        Line(report, string.Empty);
        Line(report, "## Activación por condición");
        Line(report, string.Empty);
        Line(report, "| Modelo | Disp. | " + string.Join(" | ", conditions) + " |");
        Line(report, "|---|---|" + string.Concat(conditions.Select(_ => "---|")));

        foreach (var run in runs)
        {
            Line(report, $"| `{run.Model}` | {run.Device} | " + string.Join(" | ", conditions.Select(c => Pct(run.ActivationRateFor(c)))) + " |");
        }
    }

    private static void WriteMisses(StringBuilder report, IReadOnlyList<RunResult> runs)
    {
        Line(report, string.Empty);
        Line(report, "## Errores (frase → transcripción)");

        foreach (var run in runs)
        {
            var misses = run.Clips.Where(result => result.Activated != result.Clip.ShouldActivate).Take(15).ToList();
            Line(report, string.Empty);
            Line(report, $"**`{run.Model}` {run.Device}**: {misses.Count} mostrados");

            foreach (var miss in misses)
            {
                var kind = miss.Clip.ShouldActivate ? "no activó" : "activó por error";
                Line(report, $"- {kind} ({miss.Clip.Condition}): «{miss.Clip.Text}» → «{miss.Transcript}»");
            }
        }
    }

    private static string Pct(double value) => value.ToString("P0", Spanish);

    private static string Ms(TimeSpan value) => $"{value.TotalMilliseconds.ToString("0", Spanish)} ms";

    private static void Line(StringBuilder report, string text) => report.Append(text).Append('\n');
}
