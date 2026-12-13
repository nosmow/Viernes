namespace Viernes.ModelBenchmark;

/// <summary>
/// Aggregated figures of a benchmark run.
/// </summary>
internal sealed record BenchmarkSummary(
    int Cases,
    int Errors,
    double MedianTimeToFirstTokenMs,
    double MedianTotalMs,
    double MeanTokensPerSecond,
    double ToolDecisionAccuracy,
    double CommandToolAccuracy,
    double CommandArgumentsValid,
    int UnexpectedToolCalls)
{
    public static BenchmarkSummary From(IReadOnlyList<CaseResult> results)
    {
        var answered = results.Where(result => result.Error is null).ToArray();
        var commands = answered.Where(result => result.ExpectedTool is not null).ToArray();

        return new BenchmarkSummary(
            results.Count,
            results.Count - answered.Length,
            Median(answered.Select(result => result.TimeToFirstTokenMs)),
            Median(answered.Select(result => result.TotalMs)),
            Mean(answered.Where(result => result.TokensPerSecond > 0).Select(result => result.TokensPerSecond)),
            Ratio(answered.Count(result => result.ToolCorrect), results.Count),
            Ratio(commands.Count(result => result.ToolCorrect), results.Count(result => result.ExpectedTool is not null)),
            Ratio(commands.Count(result => result.ArgumentsValid == true), commands.Length),
            answered.Count(result => result.ExpectedTool is null && result.ToolCalls.Count > 0));
    }

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();

        if (sorted.Length == 0)
        {
            return 0;
        }

        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private static double Mean(IEnumerable<double> values)
    {
        var array = values.ToArray();
        return array.Length == 0 ? 0 : array.Average();
    }

    private static double Ratio(int part, int total) => total == 0 ? 0 : (double)part / total;
}
