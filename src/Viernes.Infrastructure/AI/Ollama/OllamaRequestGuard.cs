using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Viernes.Core.LanguageModel;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Applies the request timeout and turns transport and HTTP errors into <see cref="LanguageModelException"/>.
/// Cancellation requested by the caller is left as <see cref="OperationCanceledException"/>.
/// </summary>
internal sealed class OllamaRequestGuard
{
    private readonly TimeSpan timeout;
    private readonly string modelName;

    public OllamaRequestGuard(TimeSpan timeout, string modelName)
    {
        this.timeout = timeout;
        this.modelName = modelName;
    }

    public CancellationTokenSource CreateTimeoutSource(CancellationToken callerToken)
    {
        var source = CancellationTokenSource.CreateLinkedTokenSource(callerToken);
        source.CancelAfter(timeout);
        return source;
    }

    public async Task<T> RunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken operationToken,
        CancellationToken callerToken)
    {
        try
        {
            return await operation(operationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException exception) when (!callerToken.IsCancellationRequested)
        {
            throw new LanguageModelException(
                LanguageModelFailure.Timeout,
                $"Ollama did not answer within {timeout.TotalSeconds:0} seconds.",
                exception);
        }
        catch (HttpRequestException exception)
        {
            throw new LanguageModelException(
                LanguageModelFailure.ServiceUnavailable,
                "Cannot reach Ollama. Check that it is installed and running.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new LanguageModelException(
                LanguageModelFailure.InvalidResponse,
                "Ollama returned a response that could not be read.",
                exception);
        }
    }

    public async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var detail = await ReadErrorAsync(response, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new LanguageModelException(
                LanguageModelFailure.ModelMissing,
                $"Model '{modelName}' is not installed in Ollama. Install it with: ollama pull {modelName}");
        }

        throw ServerError(detail ?? $"HTTP {(int)response.StatusCode}");
    }

    public static LanguageModelException ServerError(string detail) =>
        new(LanguageModelFailure.ServerError, $"Ollama reported an error: {detail}");

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await response.Content
                .ReadFromJsonAsync<OllamaErrorResponse>(OllamaJson.Options, cancellationToken)
                .ConfigureAwait(false);
            return body?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
