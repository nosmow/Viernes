using Viernes.Core.LanguageModel;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.IntegrationTests.LanguageModel;

/// <summary>
/// Builds a service against the local Ollama. The model can be overridden with VIERNES_OLLAMA_MODEL.
/// </summary>
internal static class OllamaFixture
{
    private const string ModelVariable = "VIERNES_OLLAMA_MODEL";

    public static async Task<OllamaLanguageModelService> CreateOrSkipAsync()
    {
        var options = new OllamaOptions { RequestTimeoutSeconds = 180 };
        var model = Environment.GetEnvironmentVariable(ModelVariable);

        if (!string.IsNullOrWhiteSpace(model))
        {
            options.Model = model;
        }

        // The service enforces RequestTimeoutSeconds itself; HttpClient's default 100 s limit would cut in first.
        var service = new OllamaLanguageModelService(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, options);
        var availability = await service.CheckAvailabilityAsync(TestContext.Current.CancellationToken);
        Assert.SkipWhen(availability != ModelAvailability.Ready, $"Ollama model '{options.Model}' not available: {availability}.");
        return service;
    }
}
