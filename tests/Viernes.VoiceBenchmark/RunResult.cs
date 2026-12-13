namespace Viernes.VoiceBenchmark;

/// <summary>
/// What the listener did with one clip.
/// </summary>
internal sealed record ClipResult(Clip Clip, string? Command, string Transcript, IReadOnlyList<TimeSpan> Latencies)
{
    public bool Activated => Command is not null;

    public double? CommandWordErrorRate =>
        Clip.ExpectedCommand is { } expected && Command is { } heard ? WordErrorRate.Compute(expected, heard) : null;
}

/// <summary>
/// All clips for one Whisper model and device, with the summary metrics of the report.
/// </summary>
internal sealed record RunResult(string Model, string Device, string Runtime, TimeSpan LoadTime, IReadOnlyList<ClipResult> Clips)
{
    public double ActivationRate => Rate(Clips.Where(result => result.Clip.ShouldActivate));

    public double FalseActivationRate => Rate(Clips.Where(result => !result.Clip.ShouldActivate));

    public double MeanCommandWordErrorRate =>
        Clips.Select(result => result.CommandWordErrorRate).OfType<double>().DefaultIfEmpty(1).Average();

    public double ExactCommandRate =>
        (double)Clips.Count(result => result.CommandWordErrorRate == 0) / Math.Max(1, Clips.Count(result => result.Clip.ShouldActivate));

    public TimeSpan MeanLatency => TimeSpan.FromMilliseconds(Latencies.DefaultIfEmpty(0).Average());

    public TimeSpan P95Latency
    {
        get
        {
            var sorted = Latencies.Order().ToArray();
            return TimeSpan.FromMilliseconds(sorted.Length == 0 ? 0 : sorted[(int)Math.Ceiling(sorted.Length * 0.95) - 1]);
        }
    }

    public double ActivationRateFor(string condition) =>
        Rate(Clips.Where(result => result.Clip.ShouldActivate && result.Clip.Condition == condition));

    private IEnumerable<double> Latencies => Clips.SelectMany(result => result.Latencies).Select(latency => latency.TotalMilliseconds);

    private static double Rate(IEnumerable<ClipResult> results)
    {
        var list = results.ToList();
        return list.Count == 0 ? 0 : (double)list.Count(result => result.Activated) / list.Count;
    }
}
