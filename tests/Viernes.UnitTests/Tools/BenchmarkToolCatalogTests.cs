using System.Text.Json;
using System.Text.Json.Nodes;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Tools;

/// <summary>
/// The model benchmark must offer exactly the tools the app offers, or its accuracy figures would not apply.
/// </summary>
public sealed class BenchmarkToolCatalogTests
{
    private static readonly string CasesPath = Path.Combine(AppContext.BaseDirectory, "TestData", "cases.es.json");

    [Fact]
    public void BenchmarkTools_MatchAppTools()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(CasesPath));
        var benchmark = document.RootElement.GetProperty("tools").EnumerateArray().ToDictionary(tool => tool.GetProperty("name").GetString()!);
        var app = new ToolTestKit().Executor.Definitions;

        Assert.Equal(app.Select(tool => tool.Name).Order(), benchmark.Keys.Order());

        foreach (var tool in app)
        {
            var expected = benchmark[tool.Name];
            Assert.Equal(tool.Description, expected.GetProperty("description").GetString());
            Assert.True(
                JsonNode.DeepEquals(JsonNode.Parse(tool.ParametersSchema.GetRawText()), JsonNode.Parse(expected.GetProperty("parameters").GetRawText())),
                $"Schema of {tool.Name} differs from the benchmark.");
        }
    }
}
