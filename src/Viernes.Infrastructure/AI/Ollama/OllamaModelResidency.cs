using System.Net.Http.Json;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Loads or unloads the current model with an empty /api/chat request. The request carries the same context size and
/// GPU options as a normal turn, so a preloaded model is the same one the next answer uses.
/// </summary>
public sealed class OllamaModelResidency : IModelResidency
{
    private const string ChatPath = "api/chat";
    private const string UnloadNow = "0";
    private static readonly TimeSpan RequestLimit = TimeSpan.FromSeconds(60);

    private readonly HttpClient httpClient;
    private readonly Func<OllamaOptions> currentOptions;

    public OllamaModelResidency(HttpClient httpClient, Func<OllamaOptions> currentOptions)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.currentOptions = currentOptions ?? throw new ArgumentNullException(nameof(currentOptions));
    }

    public Task<bool> PreloadAsync(CancellationToken cancellationToken)
    {
        var options = currentOptions();
        return SendAsync(options, options.KeepAlive, cancellationToken);
    }

    public Task<bool> UnloadAsync(CancellationToken cancellationToken) =>
        SendAsync(currentOptions(), UnloadNow, cancellationToken);

    private async Task<bool> SendAsync(OllamaOptions options, string keepAlive, CancellationToken cancellationToken)
    {
        var body = OllamaContractMapper.ToWire(new ChatRequest([]), options, stream: false) with { KeepAlive = keepAlive };
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(RequestLimit);

        try
        {
            using var response = await httpClient
                .PostAsJsonAsync(new Uri(options.BaseUrl, ChatPath), body, OllamaJson.Options, limit.Token)
                .ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
