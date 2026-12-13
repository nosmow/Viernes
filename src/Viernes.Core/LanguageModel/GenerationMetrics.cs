namespace Viernes.Core.LanguageModel;

/// <summary>
/// Timing and token counts reported by the model runtime for one generation.
/// </summary>
public sealed record GenerationMetrics(
    TimeSpan TotalDuration,
    TimeSpan LoadDuration,
    TimeSpan PromptEvalDuration,
    int PromptTokens,
    TimeSpan EvalDuration,
    int GeneratedTokens)
{
    public static GenerationMetrics Empty { get; } =
        new(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, 0, TimeSpan.Zero, 0);

    public double TokensPerSecond =>
        EvalDuration > TimeSpan.Zero ? GeneratedTokens / EvalDuration.TotalSeconds : 0;
}
