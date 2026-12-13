using Viernes.Core.LanguageModel;
using Viernes.Infrastructure.AI;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.AI;

public sealed class OllamaModelSettingsManagerTests : IDisposable
{
    private readonly TemporaryDirectory directory = new();
    private readonly HttpClient httpClient = new();
    private readonly ReconfigurableLanguageModel languageModel = new(new ScriptedLanguageModel("initial"));

    [Fact]
    public async Task ApplyAsync_SavesPreferencesAndSwapsModel()
    {
        var manager = CreateManager();

        await manager.ApplyAsync(new ModelPreferences(" qwen3:1.7b ", 0.6), TestContext.Current.CancellationToken);

        Assert.Equal("qwen3:1.7b", languageModel.ModelName);
        Assert.Equal(new ModelPreferences("qwen3:1.7b", 0.6), manager.Current);
        Assert.Contains("qwen3:1.7b", File.ReadAllText(directory.File("settings.json")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", 0.3)]
    [InlineData("qwen3:1.7b", 2.5)]
    public async Task ApplyAsync_WithInvalidPreferences_ChangesNothing(string model, double temperature)
    {
        var manager = CreateManager();
        var invalid = new ModelPreferences(model, temperature);

        Assert.NotEmpty(manager.Validate(invalid));
        await Assert.ThrowsAsync<ArgumentException>(() => manager.ApplyAsync(invalid, TestContext.Current.CancellationToken));
        Assert.Equal("initial", languageModel.ModelName);
        Assert.False(File.Exists(directory.File("settings.json")));
    }

    public void Dispose()
    {
        httpClient.Dispose();
        directory.Dispose();
    }

    private OllamaModelSettingsManager CreateManager() =>
        new(new OllamaOptions(), httpClient, languageModel, new UserSettingsStore(directory.File("settings.json")));
}
