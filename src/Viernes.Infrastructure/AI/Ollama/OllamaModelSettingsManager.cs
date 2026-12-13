using System.Text.Json.Nodes;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;
using Viernes.Infrastructure.Configuration;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Applies model preferences chosen in the interface: validates them, saves them to settings.json
/// and swaps the running Ollama service so the next turn uses the new model.
/// </summary>
public sealed class OllamaModelSettingsManager : IModelSettingsManager
{
    private readonly HttpClient httpClient;
    private readonly ReconfigurableLanguageModel languageModel;
    private readonly UserSettingsStore store;
    private OllamaOptions options;

    public OllamaModelSettingsManager(
        OllamaOptions options,
        HttpClient httpClient,
        ReconfigurableLanguageModel languageModel,
        UserSettingsStore store)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(languageModel);
        ArgumentNullException.ThrowIfNull(store);

        this.options = options;
        this.httpClient = httpClient;
        this.languageModel = languageModel;
        this.store = store;
    }

    public ModelPreferences Current => new(options.Model, options.Temperature, options.KeepAlive);

    /// <summary>Settings in effect, including the last applied preferences.</summary>
    public OllamaOptions Options => options;

    public IReadOnlyList<string> Validate(ModelPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        return options.With(preferences).Validate();
    }

    public async Task ApplyAsync(ModelPreferences preferences, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        var updated = options.With(preferences);
        var errors = updated.Validate();

        if (errors.Count > 0)
        {
            throw new ArgumentException(string.Join(" ", errors), nameof(preferences));
        }

        var values = new Dictionary<string, JsonNode?>
        {
            [nameof(OllamaOptions.Model)] = updated.Model,
            [nameof(OllamaOptions.Temperature)] = updated.Temperature,
            [nameof(OllamaOptions.KeepAlive)] = updated.KeepAlive,
        };

        await store.SaveSectionValuesAsync(OllamaOptions.SectionName, values, cancellationToken).ConfigureAwait(false);
        languageModel.Replace(new OllamaLanguageModelService(httpClient, updated));
        options = updated;
    }
}
