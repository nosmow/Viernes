using System.Net.Http.Json;
using System.Text.Json;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Benchmark-only Ollama calls: unload the model (cold start) and read its memory use from /api/ps.
/// </summary>
internal sealed class OllamaAdminClient
{
    private readonly HttpClient httpClient;
    private readonly OllamaOptions options;

    public OllamaAdminClient(HttpClient httpClient, OllamaOptions options)
    {
        this.httpClient = httpClient;
        this.options = options;
    }

    public async Task UnloadAsync(CancellationToken cancellationToken)
    {
        var body = new Dictionary<string, object> { ["model"] = options.Model, ["keep_alive"] = 0 };
        using var response = await httpClient.PostAsJsonAsync(new Uri(options.BaseUrl, "api/generate"), body, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<LoadedModelMemory?> GetMemoryAsync(CancellationToken cancellationToken)
    {
        using var document = JsonDocument.Parse(
            await httpClient.GetStringAsync(new Uri(options.BaseUrl, "api/ps"), cancellationToken));

        foreach (var model in document.RootElement.GetProperty("models").EnumerateArray())
        {
            if (string.Equals(model.GetProperty("name").GetString(), options.Model, StringComparison.OrdinalIgnoreCase))
            {
                return new LoadedModelMemory(
                    model.GetProperty("size").GetInt64(),
                    model.TryGetProperty("size_vram", out var vram) ? vram.GetInt64() : 0);
            }
        }

        return null;
    }
}
