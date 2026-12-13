using System.Globalization;
using System.Text;

namespace Viernes.ResourceProfile;

/// <summary>Markdown table of the stages; GPU memory is shown as the change from the first stage.</summary>
internal static class ReportWriter
{
    public static string Write(string title, string conditions, IReadOnlyList<StageResult> stages)
    {
        var text = new StringBuilder();
        var gpuBaseline = stages[0].After.GpuUsedMb;
        Line(text, $"### {title}");
        Line(text, conditions);
        Line(text, string.Empty);
        Line(text, "| Etapa | Duración | CPU (todo el equipo) | RAM VIERNES | RAM Piper | RAM Ollama | GPU sobre reposo |");
        Line(text, "|---|---|---|---|---|---|---|");

        foreach (var stage in stages)
        {
            var after = stage.After;
            var gpu = after.GpuUsedMb is { } used && gpuBaseline is { } baseline ? $"{used - baseline:+0;-0;0} MB" : "n/d";
            Line(text, string.Create(CultureInfo.InvariantCulture,
                $"| {stage.Name} | {stage.DurationMs:0} ms | {stage.CpuPercent:0.0} % | {after.AppPrivateMb:0} MB | {after.PiperMb:0} MB | " +
                $"{after.OllamaMb:0} MB | {gpu} |"));
        }

        Line(text, string.Empty);
        return text.ToString();
    }

    private static void Line(StringBuilder text, string value) => text.Append(value).Append('\n');
}
