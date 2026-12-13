using System.Net.Http.Json;
using System.Text.Json;
using Viernes.Core.Abstractions;
using Viernes.Core.Setup;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Asks the local Ollama server to download a model (/api/pull) and turns its streamed status lines into progress.
/// VIERNES never downloads model weights itself; Ollama fetches and verifies them from its own registry.
/// </summary>
public sealed class OllamaModelInstaller : ILanguageModelInstaller
{
    private const string PullPath = "api/pull";
    private const string ExecutableName = "ollama.exe";

    private readonly HttpClient httpClient;
    private readonly Func<Uri> baseUrl;

    public OllamaModelInstaller(HttpClient httpClient, Func<Uri> baseUrl)
    {
        this.httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        this.baseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
    }

    public bool IsServerInstalled()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (File.Exists(Path.Combine(localAppData, "Programs", "Ollama", ExecutableName)))
        {
            return true;
        }

        var searchPath = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        return searchPath
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(folder => Path.IsPathFullyQualified(folder) && File.Exists(Path.Combine(folder, ExecutableName)));
    }

    public async Task InstallAsync(string modelName, IProgress<TransferProgress> progress, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        ArgumentNullException.ThrowIfNull(progress);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUrl(), PullPath))
            {
                Content = JsonContent.Create(new PullRequest(modelName, Stream: true), options: OllamaJson.Options),
            };
            using var response = await httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new SetupException(SetupFailure.ModelPullFailed, $"Ollama answered {(int)response.StatusCode}.");
            }

            await ReadStatusLinesAsync(response, progress, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException exception)
        {
            throw new SetupException(SetupFailure.OllamaUnavailable, "Ollama is not reachable.", exception);
        }
    }

    private static async Task ReadStatusLinesAsync(
        HttpResponseMessage response,
        IProgress<TransferProgress> progress,
        CancellationToken cancellationToken)
    {
        var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);
        var succeeded = false;

        while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var status = Parse(line);

            if (!string.IsNullOrEmpty(status.Error))
            {
                throw new SetupException(SetupFailure.ModelPullFailed, "Ollama could not download the model.");
            }

            if (status.Total is > 0)
            {
                progress.Report(new TransferProgress(status.Completed ?? 0, status.Total.Value));
            }

            succeeded |= string.Equals(status.Status, "success", StringComparison.OrdinalIgnoreCase);
        }

        if (!succeeded)
        {
            throw new SetupException(SetupFailure.ModelPullFailed, "Ollama ended the download without success.");
        }
    }

    private static PullStatus Parse(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<PullStatus>(line, OllamaJson.Options) ?? new PullStatus(null, null, null, null);
        }
        catch (JsonException exception)
        {
            throw new SetupException(SetupFailure.ModelPullFailed, "Ollama sent an unreadable status.", exception);
        }
    }

    private sealed record PullRequest(string Model, bool Stream);

    private sealed record PullStatus(string? Status, string? Error, long? Total, long? Completed);
}
