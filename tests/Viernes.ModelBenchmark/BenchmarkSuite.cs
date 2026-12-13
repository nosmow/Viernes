using System.Text.Json;
using Viernes.Core.Tools;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Test phrases and the tool catalogue offered to the model, loaded from a JSON file.
/// </summary>
internal sealed record BenchmarkSuite(IReadOnlyList<ToolDefinition> Tools, IReadOnlyList<BenchmarkCase> Cases)
{
    public static async Task<BenchmarkSuite> LoadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;

        var tools = root.GetProperty("tools").EnumerateArray()
            .Select(tool => new ToolDefinition(
                tool.GetProperty("name").GetString()!,
                tool.GetProperty("description").GetString()!,
                tool.GetProperty("parameters").Clone()))
            .ToArray();
        var cases = root.GetProperty("cases").Deserialize<BenchmarkCase[]>(JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("No cases found.");

        return new BenchmarkSuite(tools, cases);
    }
}
