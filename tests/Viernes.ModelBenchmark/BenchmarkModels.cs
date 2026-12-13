using System.Text.Json;
using Viernes.Core.Tools;

namespace Viernes.ModelBenchmark;

internal sealed record BenchmarkCase(
    string Id,
    string Category,
    string Prompt,
    string? ExpectedTool,
    JsonElement? ExpectedArguments);

internal sealed record CaseResult(
    string Id,
    string Category,
    string Prompt,
    string? ExpectedTool,
    string Response,
    IReadOnlyList<ToolCall> ToolCalls,
    bool ToolCorrect,
    bool? ArgumentsValid,
    double TimeToFirstTokenMs,
    double TotalMs,
    double TokensPerSecond,
    int GeneratedTokens,
    string? Error);

internal sealed record LoadedModelMemory(long TotalBytes, long VramBytes);

internal sealed record ColdStart(double WallMs, double LoadMs);

internal sealed record BenchmarkConditions(
    string Model,
    int ContextLength,
    double Temperature,
    bool? Think,
    bool CpuOnly,
    int Runs,
    string Machine);

internal sealed record BenchmarkReport(
    DateTimeOffset StartedAt,
    BenchmarkConditions Conditions,
    ColdStart ColdStart,
    LoadedModelMemory? Memory,
    BenchmarkSummary Summary,
    IReadOnlyList<CaseResult> Cases);
