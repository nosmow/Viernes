using System.Text.Json;

namespace Viernes.Infrastructure.AI.Ollama;

// JSON contracts of the Ollama REST API (/api/chat, /api/tags). Names are mapped to snake_case by OllamaJson.

internal sealed record OllamaChatRequest(string Model, IReadOnlyList<OllamaMessage> Messages, bool Stream)
{
    public IReadOnlyList<OllamaTool>? Tools { get; init; }

    public bool? Think { get; init; }

    public string? KeepAlive { get; init; }

    public OllamaModelOptions? Options { get; init; }
}

internal sealed record OllamaModelOptions(int NumCtx, double Temperature, int? NumGpu);

internal sealed record OllamaMessage(string Role, string Content)
{
    public IReadOnlyList<OllamaToolCall>? ToolCalls { get; init; }

    public string? ToolName { get; init; }
}

internal sealed record OllamaTool(string Type, OllamaFunctionDefinition Function);

internal sealed record OllamaFunctionDefinition(string Name, string Description, JsonElement Parameters);

internal sealed record OllamaToolCall(OllamaFunctionCall Function);

internal sealed record OllamaFunctionCall(string Name, JsonElement Arguments);

internal sealed record OllamaChatResponse
{
    public OllamaMessage? Message { get; init; }

    public bool Done { get; init; }

    public string? Error { get; init; }

    public long TotalDuration { get; init; }

    public long LoadDuration { get; init; }

    public int PromptEvalCount { get; init; }

    public long PromptEvalDuration { get; init; }

    public int EvalCount { get; init; }

    public long EvalDuration { get; init; }
}

internal sealed record OllamaTagsResponse
{
    public IReadOnlyList<OllamaModelTag> Models { get; init; } = [];
}

internal sealed record OllamaModelTag
{
    public string Name { get; init; } = string.Empty;
}

internal sealed record OllamaErrorResponse
{
    public string? Error { get; init; }
}
