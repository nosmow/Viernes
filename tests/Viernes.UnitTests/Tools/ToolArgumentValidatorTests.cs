using System.Text.Json;
using Viernes.Application.Tools;

namespace Viernes.UnitTests.Tools;

public sealed class ToolArgumentValidatorTests
{
    private static readonly Viernes.Core.Tools.ToolDefinition Definition = ToolSchema.Define(
        "sample",
        "Sample tool.",
        ToolParameter.Text("name", "A name.", 10),
        ToolParameter.Integer("level", "A level.", 0, 100),
        ToolParameter.Flag("on", "A switch.") with { IsRequired = false });

    [Theory]
    [InlineData("""{"name":"bloc","level":30}""")]
    [InlineData("""{"name":"bloc","level":30.0,"on":true}""")]
    [InlineData("""{"name":"bloc","level":0}""")]
    [InlineData("""{"name":"bloc","level":100}""")]
    public void Validate_AcceptsWellFormedArguments(string json) =>
        Assert.Null(ToolArgumentValidator.Validate(Definition, Parse(json)));

    [Theory]
    [InlineData("""[]""")]
    [InlineData("""{"level":30}""")]
    [InlineData("""{"name":"bloc","level":30,"extra":1}""")]
    [InlineData("""{"name":42,"level":30}""")]
    [InlineData("""{"name":"   ","level":30}""")]
    [InlineData("""{"name":"demasiado largo","level":30}""")]
    [InlineData("""{"name":"a\u0000b","level":30}""")]
    [InlineData("""{"name":"bloc","level":"30"}""")]
    [InlineData("""{"name":"bloc","level":30.5}""")]
    [InlineData("""{"name":"bloc","level":30,"on":"true"}""")]
    public void Validate_RejectsMalformedArguments(string json)
    {
        var problem = ToolArgumentValidator.Validate(Definition, Parse(json));

        Assert.NotNull(problem);
        Assert.Equal(ToolMessages.InvalidArguments, problem.UserMessage);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    [InlineData(100000)]
    public void Validate_ExplainsOutOfRangeIntegers(int level)
    {
        var problem = ToolArgumentValidator.Validate(Definition, Parse($$"""{"name":"bloc","level":{{level}}}"""));

        Assert.Equal(ToolMessages.OutOfRange(0, 100), problem?.UserMessage);
    }

    [Fact]
    public void Define_BuildsJsonSchemaWithRequiredList()
    {
        var schema = Definition.ParametersSchema;

        Assert.Equal("object", schema.GetProperty("type").GetString());
        Assert.Equal(["name", "level"], schema.GetProperty("required").EnumerateArray().Select(item => item.GetString()));
        Assert.Equal(100, schema.GetProperty("properties").GetProperty("level").GetProperty("maximum").GetInt32());
    }

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
