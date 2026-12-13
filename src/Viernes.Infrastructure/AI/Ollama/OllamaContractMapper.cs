using System.Text.Json;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Translates between domain types and the Ollama JSON contracts.
/// </summary>
internal static class OllamaContractMapper
{
    private const string FunctionToolType = "function";
    private const long NanosecondsPerTick = 100;
    private static readonly JsonElement EmptyArguments = JsonDocument.Parse("{}").RootElement.Clone();

    public static OllamaChatRequest ToWire(ChatRequest request, OllamaOptions options, bool stream) =>
        new(options.Model, request.Messages.Select(ToWire).ToArray(), stream)
        {
            Tools = request.Tools.Count == 0 ? null : request.Tools.Select(ToWire).ToArray(),
            Think = options.Think,
            KeepAlive = options.KeepAlive,
            Options = new OllamaModelOptions(options.ContextLength, options.Temperature, options.GpuLayers),
        };

    public static ChatCompletion ToCompletion(OllamaChatResponse response) =>
        new(response.Message?.Content ?? string.Empty, ToToolCalls(response.Message), ToMetrics(response));

    public static ChatStreamUpdate ToStreamUpdate(OllamaChatResponse chunk) =>
        new(chunk.Message?.Content ?? string.Empty, ToToolCalls(chunk.Message))
        {
            FinalMetrics = chunk.Done ? ToMetrics(chunk) : null,
        };

    private static OllamaMessage ToWire(ChatMessage message) =>
        new(ToWireRole(message.Role), message.Content)
        {
            ToolCalls = message.ToolCalls.Count == 0
                ? null
                : message.ToolCalls.Select(call => new OllamaToolCall(new OllamaFunctionCall(call.Name, call.Arguments))).ToArray(),
            ToolName = message.ToolName,
        };

    private static OllamaTool ToWire(ToolDefinition tool) =>
        new(FunctionToolType, new OllamaFunctionDefinition(tool.Name, tool.Description, tool.ParametersSchema));

    private static string ToWireRole(ChatRole role) => role switch
    {
        ChatRole.System => "system",
        ChatRole.User => "user",
        ChatRole.Assistant => "assistant",
        ChatRole.Tool => "tool",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown chat role."),
    };

    private static IReadOnlyList<ToolCall> ToToolCalls(OllamaMessage? message)
    {
        if (message?.ToolCalls is not { Count: > 0 } calls)
        {
            return [];
        }

        return calls
            .Select(call => new ToolCall(
                call.Function.Name,
                call.Function.Arguments.ValueKind == JsonValueKind.Object ? call.Function.Arguments : EmptyArguments))
            .ToArray();
    }

    private static GenerationMetrics ToMetrics(OllamaChatResponse response) =>
        new(
            FromNanoseconds(response.TotalDuration),
            FromNanoseconds(response.LoadDuration),
            FromNanoseconds(response.PromptEvalDuration),
            response.PromptEvalCount,
            FromNanoseconds(response.EvalDuration),
            response.EvalCount);

    private static TimeSpan FromNanoseconds(long nanoseconds) => TimeSpan.FromTicks(nanoseconds / NanosecondsPerTick);
}
