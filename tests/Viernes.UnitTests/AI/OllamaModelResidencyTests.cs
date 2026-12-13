using System.Net;
using System.Text.Json;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.AI;

public sealed class OllamaModelResidencyTests
{
    private readonly OllamaOptions options = new() { Model = "qwen3:4b-instruct", KeepAlive = "30m", ContextLength = 4096, GpuLayers = 20 };

    [Fact]
    public async Task Unload_SendsEmptyChatWithZeroKeepAlive()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("{}");

        var unloaded = await Create(handler).UnloadAsync(TestContext.Current.CancellationToken);

        Assert.True(unloaded);
        Assert.Equal(new Uri("http://127.0.0.1:11434/api/chat"), Assert.Single(handler.RequestUris));
        using var body = JsonDocument.Parse(handler.RequestBodies[0]);
        Assert.Equal("qwen3:4b-instruct", body.RootElement.GetProperty("model").GetString());
        Assert.Equal("0", body.RootElement.GetProperty("keep_alive").GetString());
        Assert.Equal(0, body.RootElement.GetProperty("messages").GetArrayLength());
    }

    [Fact]
    public async Task Preload_UsesTheSameOptionsAsATurn_SoOllamaDoesNotReload()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("{}");

        await Create(handler).PreloadAsync(TestContext.Current.CancellationToken);

        using var body = JsonDocument.Parse(handler.RequestBodies[0]);
        Assert.Equal("30m", body.RootElement.GetProperty("keep_alive").GetString());
        Assert.Equal(4096, body.RootElement.GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Equal(20, body.RootElement.GetProperty("options").GetProperty("num_gpu").GetInt32());
    }

    [Fact]
    public async Task Failures_ReturnFalseInsteadOfThrowing()
    {
        Assert.False(await Create(FakeHttpMessageHandler.Throwing(new HttpRequestException("down"))).UnloadAsync(TestContext.Current.CancellationToken));
        Assert.False(await Create(FakeHttpMessageHandler.RespondingWith("{}", HttpStatusCode.NotFound)).PreloadAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("10m", true)]
    [InlineData("24h", true)]
    [InlineData("25h", false)]
    [InlineData("-1", false)]
    [InlineData("10 m", false)]
    [InlineData("forever", false)]
    public void KeepAlive_IsValidated(string keepAlive, bool valid) =>
        Assert.Equal(valid, new OllamaOptions { KeepAlive = keepAlive }.Validate().Count == 0);

    private OllamaModelResidency Create(FakeHttpMessageHandler handler) => new(new HttpClient(handler), () => options);
}
