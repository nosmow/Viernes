using System.Text.Json.Nodes;
using Viernes.Infrastructure.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Configuration;

public sealed class UserSettingsStoreTests : IDisposable
{
    private readonly TemporaryDirectory directory = new();

    [Fact]
    public async Task Save_CreatesFileAndFolder()
    {
        var path = Path.Combine(directory.Path, "nested", "settings.json");

        await new UserSettingsStore(path).SaveSectionValuesAsync("Ollama", Values("qwen3:1.7b"), TestContext.Current.CancellationToken);

        Assert.Equal("qwen3:1.7b", (string?)ReadRoot(path)["Ollama"]?["Model"]);
    }

    [Fact]
    public async Task Save_KeepsOtherSectionsAndValues()
    {
        var path = directory.File("settings.json");
        await File.WriteAllTextAsync(
            path,
            """{ "Ollama": { "Model": "old", "KeepAlive": "5m" }, "Conversation": { "MaxHistoryMessages": 8 } }""",
            TestContext.Current.CancellationToken);

        await new UserSettingsStore(path).SaveSectionValuesAsync("Ollama", Values("new"), TestContext.Current.CancellationToken);

        var root = ReadRoot(path);
        Assert.Equal("new", (string?)root["Ollama"]?["Model"]);
        Assert.Equal("5m", (string?)root["Ollama"]?["KeepAlive"]);
        Assert.Equal(8, (int?)root["Conversation"]?["MaxHistoryMessages"]);
    }

    [Fact]
    public async Task Save_OverInvalidJson_KeepsBackupAndWritesValidFile()
    {
        var path = directory.File("settings.json");
        await File.WriteAllTextAsync(path, "{ broken", TestContext.Current.CancellationToken);

        await new UserSettingsStore(path).SaveSectionValuesAsync("Ollama", Values("new"), TestContext.Current.CancellationToken);

        Assert.Equal("{ broken", await File.ReadAllTextAsync(path + ".invalid.bak", TestContext.Current.CancellationToken));
        Assert.Equal("new", (string?)ReadRoot(path)["Ollama"]?["Model"]);
        Assert.False(File.Exists(path + ".tmp"));
    }

    public void Dispose() => directory.Dispose();

    private static Dictionary<string, JsonNode?> Values(string model) => new() { ["Model"] = model };

    private static JsonNode ReadRoot(string path) => JsonNode.Parse(File.ReadAllText(path))!;
}
