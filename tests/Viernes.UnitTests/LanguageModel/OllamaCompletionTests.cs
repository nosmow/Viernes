using System.Text.Json;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

public sealed class OllamaCompletionTests
{
    private const string ToolCallResponse = """
        {"model":"qwen3:4b","message":{"role":"assistant","content":"",
         "tool_calls":[{"function":{"name":"set_volume","arguments":{"level":30}}}]},
         "done":true,"total_duration":2000000000,"load_duration":500000000,
         "prompt_eval_count":40,"prompt_eval_duration":100000000,"eval_count":20,"eval_duration":1000000000}
        """;

    private static readonly ChatRequest Request = new([ChatMessage.FromSystem("sys"), ChatMessage.FromUser("hola")]);

    [Fact]
    public async Task CompleteAsync_SendsConfiguredModelOptionsAndTools()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(ToolCallResponse);
        var options = OllamaTestFactory.CreateOptions();
        options.GpuLayers = 0;
        var tool = new ToolDefinition("set_volume", "Sets volume", JsonDocument.Parse("""{"type":"object"}""").RootElement);

        await OllamaTestFactory.CreateService(handler, options)
            .CompleteAsync(Request with { Tools = [tool] }, TestContext.Current.CancellationToken);

        Assert.Equal("http://127.0.0.1:11434/api/chat", handler.RequestUris.Single().ToString());
        using var body = JsonDocument.Parse(handler.RequestBodies.Single());
        var root = body.RootElement;
        Assert.Equal(OllamaTestFactory.Model, root.GetProperty("model").GetString());
        Assert.False(root.GetProperty("stream").GetBoolean());
        Assert.False(root.GetProperty("think").GetBoolean());
        Assert.Equal("10m", root.GetProperty("keep_alive").GetString());
        Assert.Equal(4096, root.GetProperty("options").GetProperty("num_ctx").GetInt32());
        Assert.Equal(0, root.GetProperty("options").GetProperty("num_gpu").GetInt32());
        Assert.Equal("system", root.GetProperty("messages")[0].GetProperty("role").GetString());
        Assert.Equal("set_volume", root.GetProperty("tools")[0].GetProperty("function").GetProperty("name").GetString());
    }

    [Fact]
    public async Task CompleteAsync_OmitsToolsWhenNoneAreOffered()
    {
        var handler = FakeHttpMessageHandler.RespondingWith(ToolCallResponse);

        await OllamaTestFactory.CreateService(handler).CompleteAsync(Request, TestContext.Current.CancellationToken);

        using var body = JsonDocument.Parse(handler.RequestBodies.Single());
        Assert.False(body.RootElement.TryGetProperty("tools", out _));
    }

    [Fact]
    public async Task CompleteAsync_ParsesToolCallsAndMetrics()
    {
        var service = OllamaTestFactory.CreateService(FakeHttpMessageHandler.RespondingWith(ToolCallResponse));

        var completion = await service.CompleteAsync(Request, TestContext.Current.CancellationToken);

        var call = Assert.Single(completion.ToolCalls);
        Assert.Equal("set_volume", call.Name);
        Assert.Equal(30, call.Arguments.GetProperty("level").GetInt32());
        Assert.Equal(TimeSpan.FromSeconds(2), completion.Metrics.TotalDuration);
        Assert.Equal(TimeSpan.FromMilliseconds(500), completion.Metrics.LoadDuration);
        Assert.Equal(20, completion.Metrics.GeneratedTokens);
        Assert.Equal(20, completion.Metrics.TokensPerSecond, precision: 3);
    }
}
