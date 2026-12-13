using System.Net.Sockets;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

public sealed class OllamaAvailabilityTests
{
    [Theory]
    [InlineData("""{"models":[{"name":"qwen3:4b"}]}""", "qwen3:4b", ModelAvailability.Ready)]
    [InlineData("""{"models":[{"name":"llama3.2:latest"}]}""", "llama3.2", ModelAvailability.Ready)]
    [InlineData("""{"models":[{"name":"qwen3:1.7b"}]}""", "qwen3:4b", ModelAvailability.ModelMissing)]
    [InlineData("""{"models":[]}""", "qwen3:4b", ModelAvailability.ModelMissing)]
    public async Task CheckAvailabilityAsync_MatchesInstalledModels(string tags, string model, ModelAvailability expected)
    {
        var handler = FakeHttpMessageHandler.RespondingWith(tags);
        var options = OllamaTestFactory.CreateOptions();
        options.Model = model;

        var availability = await OllamaTestFactory.CreateService(handler, options)
            .CheckAvailabilityAsync(TestContext.Current.CancellationToken);

        Assert.Equal(expected, availability);
        Assert.EndsWith("/api/tags", handler.RequestUris.Single().ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_WhenOllamaIsNotRunning_ReportsServiceUnavailable()
    {
        var handler = FakeHttpMessageHandler.Throwing(
            new HttpRequestException("refused", new SocketException((int)SocketError.ConnectionRefused)));

        var availability = await OllamaTestFactory.CreateService(handler)
            .CheckAvailabilityAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModelAvailability.ServiceUnavailable, availability);
    }
}
