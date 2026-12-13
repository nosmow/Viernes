using Viernes.Core.Tools;

namespace Viernes.Core.LanguageModel;

/// <summary>
/// Complete answer of the model for one turn: text, requested tool calls and metrics.
/// </summary>
public sealed record ChatCompletion(string Content, IReadOnlyList<ToolCall> ToolCalls, GenerationMetrics Metrics);
