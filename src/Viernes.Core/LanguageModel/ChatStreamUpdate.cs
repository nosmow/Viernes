using Viernes.Core.Tools;

namespace Viernes.Core.LanguageModel;

/// <summary>
/// Incremental piece of a streamed answer. The last update carries the final metrics.
/// </summary>
public sealed record ChatStreamUpdate(string ContentDelta, IReadOnlyList<ToolCall> ToolCalls)
{
    public GenerationMetrics? FinalMetrics { get; init; }

    public bool IsFinal => FinalMetrics is not null;
}
