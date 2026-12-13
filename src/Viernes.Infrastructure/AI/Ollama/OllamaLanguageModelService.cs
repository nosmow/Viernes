using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// <see cref="ILanguageModelService"/> backed by the local Ollama REST API.
/// </summary>
public sealed class OllamaLanguageModelService : ILanguageModelService
{
    private const string ChatPath = "api/chat";
    private const string TagsPath = "api/tags";
    private const string LatestTagSuffix = ":latest";

    private readonly HttpClient httpClient;
    private readonly OllamaOptions options;
    private readonly OllamaRequestGuard guard;

    public OllamaLanguageModelService(HttpClient httpClient, OllamaOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        options.EnsureValid();

        this.httpClient = httpClient;
        this.options = options;
        guard = new OllamaRequestGuard(TimeSpan.FromSeconds(options.RequestTimeoutSeconds), options.Model);
    }

    public string ModelName => options.Model;

    public async Task<ModelAvailability> CheckAvailabilityAsync(CancellationToken cancellationToken)
    {
        try
        {
            var installed = await ListInstalledModelsAsync(cancellationToken).ConfigureAwait(false);
            return installed.Any(IsConfiguredModel) ? ModelAvailability.Ready : ModelAvailability.ModelMissing;
        }
        catch (LanguageModelException exception) when (exception.Failure is not LanguageModelFailure.ModelMissing)
        {
            return ModelAvailability.ServiceUnavailable;
        }
    }

    public async Task<IReadOnlyList<string>> ListInstalledModelsAsync(CancellationToken cancellationToken)
    {
        using var timeoutSource = guard.CreateTimeoutSource(cancellationToken);
        var tags = await guard.RunAsync(
            token => GetJsonAsync<OllamaTagsResponse>(TagsPath, token),
            timeoutSource.Token,
            cancellationToken).ConfigureAwait(false);

        return tags.Models.Select(tag => tag.Name).Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var timeoutSource = guard.CreateTimeoutSource(cancellationToken);

        return await guard.RunAsync(
            async token =>
            {
                using var response = await PostChatAsync(request, stream: false, HttpCompletionOption.ResponseContentRead, token)
                    .ConfigureAwait(false);
                var body = await ReadBodyAsync<OllamaChatResponse>(response, token).ConfigureAwait(false);
                ThrowIfReportedError(body);
                return OllamaContractMapper.ToCompletion(body);
            },
            timeoutSource.Token,
            cancellationToken).ConfigureAwait(false);
    }

    public async IAsyncEnumerable<ChatStreamUpdate> StreamAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var timeoutSource = guard.CreateTimeoutSource(cancellationToken);
        var token = timeoutSource.Token;

        using var response = await guard.RunAsync(
            operationToken => PostChatAsync(request, stream: true, HttpCompletionOption.ResponseHeadersRead, operationToken),
            token,
            cancellationToken).ConfigureAwait(false);
        var stream = await guard.RunAsync(response.Content.ReadAsStreamAsync, token, cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);

        while (true)
        {
            var chunk = await guard.RunAsync(operationToken => ReadChunkAsync(reader, operationToken), token, cancellationToken)
                .ConfigureAwait(false);
            yield return OllamaContractMapper.ToStreamUpdate(chunk);

            if (chunk.Done)
            {
                yield break;
            }
        }
    }

    private async Task<HttpResponseMessage> PostChatAsync(
        ChatRequest request,
        bool stream,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        var payload = OllamaContractMapper.ToWire(request, options, stream);
        using var message = new HttpRequestMessage(HttpMethod.Post, BuildUri(ChatPath))
        {
            Content = JsonContent.Create(payload, options: OllamaJson.Options),
        };

        var response = await httpClient.SendAsync(message, completionOption, cancellationToken).ConfigureAwait(false);

        try
        {
            await guard.EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private async Task<T> GetJsonAsync<T>(string path, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(BuildUri(path), cancellationToken).ConfigureAwait(false);
        await guard.EnsureSuccessAsync(response, cancellationToken).ConfigureAwait(false);
        return await ReadBodyAsync<T>(response, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<T> ReadBodyAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync<T>(OllamaJson.Options, cancellationToken).ConfigureAwait(false)
        ?? throw new JsonException("Empty response body.");

    private static async Task<OllamaChatResponse> ReadChunkAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var chunk = JsonSerializer.Deserialize<OllamaChatResponse>(line, OllamaJson.Options)
                ?? throw new JsonException("Empty stream chunk.");
            ThrowIfReportedError(chunk);
            return chunk;
        }

        throw new JsonException("The stream ended before the answer was complete.");
    }

    private static void ThrowIfReportedError(OllamaChatResponse response)
    {
        if (!string.IsNullOrEmpty(response.Error))
        {
            throw OllamaRequestGuard.ServerError(response.Error);
        }
    }

    private bool IsConfiguredModel(string installedName) =>
        string.Equals(Normalize(installedName), Normalize(options.Model), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string modelName) =>
        modelName.Contains(':', StringComparison.Ordinal) ? modelName : modelName + LatestTagSuffix;

    private Uri BuildUri(string path) => new(options.BaseUrl, path);
}
