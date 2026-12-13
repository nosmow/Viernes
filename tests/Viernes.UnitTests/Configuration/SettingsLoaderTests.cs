using Viernes.App.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Configuration;

/// <summary>
/// The app must always start: bad settings fall back to defaults and are explained instead of crashing.
/// </summary>
public sealed class SettingsLoaderTests : IDisposable
{
    private readonly TemporaryDirectory directory = new();

    [Fact]
    public void Load_WithoutFile_UsesDefaultsWithoutProblems()
    {
        var settings = SettingsLoader.Load(directory.File("settings.json"));

        Assert.False(settings.HasProblems);
        Assert.Equal("qwen3:4b-instruct", settings.Ollama.Model);
        Assert.Equal(["viernes", "hola viernes"], settings.Assistant.EffectiveWakeWords);
    }

    [Fact]
    public void Load_WithValidFile_AppliesValues()
    {
        var settings = LoadJson("""{ "Ollama": { "Model": "qwen3:1.7b", "Temperature": 0.5 }, "Assistant": { "WakeWords": ["oye viernes"] } }""");

        Assert.False(settings.HasProblems);
        Assert.Equal(("qwen3:1.7b", 0.5), (settings.Ollama.Model, settings.Ollama.Temperature));
        Assert.Equal(["oye viernes"], settings.Assistant.EffectiveWakeWords);
    }

    [Fact]
    public void Load_WithMalformedJson_ReportsProblemAndUsesDefaults()
    {
        var settings = LoadJson("{ \"Ollama\": { \"Model\": ");

        Assert.Contains(settings.Problems, problem => problem.StartsWith("settings.json", StringComparison.Ordinal));
        Assert.Equal("qwen3:4b-instruct", settings.Ollama.Model);
    }

    [Theory]
    [InlineData("""{ "Ollama": { "BaseUrl": "http://example.com:11434" } }""")]
    [InlineData("""{ "Ollama": { "Temperature": "warm" } }""")]
    [InlineData("""{ "Ollama": { "RequestTimeoutSeconds": 0 } }""")]
    public void Load_WithInvalidOllamaSection_ReportsProblemAndKeepsSafeDefaults(string json)
    {
        var settings = LoadJson(json);

        Assert.Contains(settings.Problems, problem => problem.StartsWith("Ollama", StringComparison.Ordinal));
        Assert.Empty(settings.Ollama.Validate());
        Assert.True(settings.Ollama.BaseUrl.IsLoopback);
    }

    [Fact]
    public void Load_WithUnsupportedLanguage_ReportsProblem()
    {
        var settings = LoadJson("""{ "Assistant": { "Language": "en" } }""");

        Assert.Contains(settings.Problems, problem => problem.StartsWith("Assistant", StringComparison.Ordinal));
        Assert.Equal("es", settings.Assistant.Language);
    }

    public void Dispose() => directory.Dispose();

    private LoadedSettings LoadJson(string json)
    {
        var path = directory.File("settings.json");
        File.WriteAllText(path, json);
        return SettingsLoader.Load(path);
    }
}
