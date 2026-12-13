using System.Globalization;
using System.Text.Json;
using Viernes.Core.Tools;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Scores whether the model picked the expected tool (or none) and produced valid arguments.
/// </summary>
internal static class CaseEvaluator
{
    public static (bool ToolCorrect, bool? ArgumentsValid) Evaluate(
        BenchmarkCase testCase,
        IReadOnlyList<ToolCall> calls,
        IReadOnlyList<ToolDefinition> tools)
    {
        if (testCase.ExpectedTool is null)
        {
            return (calls.Count == 0, null);
        }

        var call = calls.Count > 0 ? calls[0] : null;

        if (call is null || call.Name != testCase.ExpectedTool)
        {
            return (false, false);
        }

        var definition = tools.Single(tool => tool.Name == call.Name);
        return (true, HasRequiredArguments(call, definition) && MatchesExpected(call.Arguments, testCase.ExpectedArguments));
    }

    private static bool HasRequiredArguments(ToolCall call, ToolDefinition definition)
    {
        if (!definition.ParametersSchema.TryGetProperty("required", out var required))
        {
            return true;
        }

        return required.EnumerateArray().All(name => call.Arguments.TryGetProperty(name.GetString()!, out _));
    }

    private static bool MatchesExpected(JsonElement actual, JsonElement? expected)
    {
        if (expected is not { ValueKind: JsonValueKind.Object } expectedObject)
        {
            return true;
        }

        return expectedObject.EnumerateObject().All(property =>
            actual.TryGetProperty(property.Name, out var value) && Normalize(value) == Normalize(property.Value));
    }

    // Small models often send 30 as "30" or true as "true"; both are accepted because C# validation will coerce them.
    private static string Normalize(JsonElement value)
    {
        var text = value.ValueKind == JsonValueKind.String ? value.GetString()!.Trim() : value.GetRawText();

        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : text.ToLowerInvariant();
    }
}
