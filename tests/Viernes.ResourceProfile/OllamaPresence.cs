using System.Text.Json;

namespace Viernes.ResourceProfile;

/// <summary>Polls Ollama's /api/ps until no model is loaded, so unloading is timed until memory is really free.</summary>
internal sealed class OllamaPresence(HttpClient httpClient, Uri baseUrl)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    public async Task WaitUntilEmptyAsync(CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + Limit;

        while (DateTime.UtcNow < deadline)
        {
            using var document = JsonDocument.Parse(await httpClient.GetStringAsync(new Uri(baseUrl, "api/ps"), cancellationToken));

            if (document.RootElement.GetProperty("models").GetArrayLength() == 0)
            {
                return;
            }

            await Task.Delay(PollInterval, cancellationToken);
        }

        throw new TimeoutException("Ollama did not unload the model in 30 s.");
    }
}
