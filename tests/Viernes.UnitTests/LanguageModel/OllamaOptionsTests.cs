using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.UnitTests.LanguageModel;

public sealed class OllamaOptionsTests
{
    [Fact]
    public void Defaults_AreValid() => Assert.Empty(new OllamaOptions().Validate());

    [Theory]
    [InlineData("http://192.168.1.20:11434")]
    [InlineData("https://ollama.example.com")]
    [InlineData("ftp://127.0.0.1")]
    public void Validate_RejectsNonLoopbackOrNonHttpEndpoints(string baseUrl) =>
        Assert.Single(new OllamaOptions { BaseUrl = new Uri(baseUrl) }.Validate());

    [Fact]
    public void Validate_ReportsEveryInvalidValue()
    {
        var options = new OllamaOptions
        {
            Model = " ",
            RequestTimeoutSeconds = 0,
            ContextLength = 10,
            Temperature = 3,
            GpuLayers = -1,
        };

        Assert.Equal(5, options.Validate().Count);
    }

    [Fact]
    public void Service_RejectsInvalidOptions() =>
        Assert.Throws<InvalidOperationException>(
            () => new OllamaLanguageModelService(new HttpClient(), new OllamaOptions { Model = string.Empty }));
}
