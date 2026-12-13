using System.Text.Json;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

public sealed class OllamaStreamingTests
{
    private static readonly ChatRequest Request = new([ChatMessage.FromUser("hola")]);

    [Fact]
    public async Task StreamAsync_YieldsDeltasAndFinalMetrics()
    {
        const string body = """
            {"message":{"role":"assistant","content":"Ho"},"done":false}

            {"message":{"role":"assistant","content":"la"},"done":false}
            {"message":{"role":"assistant","content":""},"done":true,"eval_count":2,"eval_duration":1000000000}
            """;
        var handler = FakeHttpMessageHandler.RespondingWith(body);

        var updates = await CollectAsync(OllamaTestFactory.CreateService(handler));

        Assert.Equal("Hola", string.Concat(updates.Select(update => update.ContentDelta)));
        Assert.True(updates[^1].IsFinal);
        Assert.Equal(2, updates[^1].FinalMetrics!.GeneratedTokens);
        using var request = JsonDocument.Parse(handler.RequestBodies.Single());
        Assert.True(request.RootElement.GetProperty("stream").GetBoolean());
    }

    [Fact]
    public async Task StreamAsync_WhenStreamReportsError_ReportsServerError()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("""{"error":"model crashed"}""");

        var failure = await Assert.ThrowsAsync<LanguageModelException>(
            () => CollectAsync(OllamaTestFactory.CreateService(handler)));

        Assert.Equal(LanguageModelFailure.ServerError, failure.Failure);
    }

    [Fact]
    public async Task StreamAsync_WhenStreamIsTruncated_ReportsInvalidResponse()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("""{"message":{"role":"assistant","content":"Ho"},"done":false}""");

        var failure = await Assert.ThrowsAsync<LanguageModelException>(
            () => CollectAsync(OllamaTestFactory.CreateService(handler)));

        Assert.Equal(LanguageModelFailure.InvalidResponse, failure.Failure);
    }

    private static async Task<List<ChatStreamUpdate>> CollectAsync(Viernes.Core.Abstractions.ILanguageModelService service)
    {
        var updates = new List<ChatStreamUpdate>();

        await foreach (var update in service.StreamAsync(Request, TestContext.Current.CancellationToken))
        {
            updates.Add(update);
        }

        return updates;
    }
}
