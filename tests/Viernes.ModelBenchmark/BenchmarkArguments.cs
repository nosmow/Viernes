using System.Globalization;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Parsed command line: "chat" or "bench", plus optional overrides.
/// </summary>
internal sealed record BenchmarkArguments(string Command, string? Model, bool CpuOnly, int Runs, string OutputDirectory, string CasesFile)
{
    public const string Usage = """
        Usage:
          chat  [--model <tag>] [--cpu]
          bench [--model <tag>] [--cpu] [--runs <n>] [--output <dir>] [--cases <file>]
        """;

    private const string DefaultOutputDirectory = "benchmarks/results";
    private const string DefaultCasesFile = "cases.es.json";

    public static BenchmarkArguments? Parse(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("chat" or "bench"))
        {
            return null;
        }

        var result = new BenchmarkArguments(
            args[0], null, false, 1, DefaultOutputDirectory, Path.Combine(AppContext.BaseDirectory, DefaultCasesFile));

        for (var index = 1; index < args.Length; index++)
        {
            result = args[index] switch
            {
                "--cpu" => result with { CpuOnly = true },
                "--model" => result with { Model = ValueAfter(args, ref index) },
                "--runs" => result with { Runs = int.Parse(ValueAfter(args, ref index), CultureInfo.InvariantCulture) },
                "--output" => result with { OutputDirectory = ValueAfter(args, ref index) },
                "--cases" => result with { CasesFile = ValueAfter(args, ref index) },
                _ => throw new ArgumentException($"Unknown option '{args[index]}'."),
            };
        }

        return result.Runs > 0 ? result : throw new ArgumentException("--runs must be positive.");
    }

    private static string ValueAfter(string[] args, ref int index) =>
        ++index < args.Length ? args[index] : throw new ArgumentException($"Missing value for '{args[index - 1]}'.");
}
