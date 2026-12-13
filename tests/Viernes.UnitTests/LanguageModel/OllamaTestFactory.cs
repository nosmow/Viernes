using Viernes.Infrastructure.AI.Ollama;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

internal static class OllamaTestFactory
{
    public const string Model = "qwen3:4b";

    public static OllamaOptions CreateOptions() => new() { Model = Model, RequestTimeoutSeconds = 5 };

    public static OllamaLanguageModelService CreateService(FakeHttpMessageHandler handler, OllamaOptions? options = null) =>
        new(new HttpClient(handler), options ?? CreateOptions());
}
