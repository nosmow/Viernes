using System.Net;
using System.Net.Sockets;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

public sealed class OllamaFailureTests
{
    private static readonly ChatRequest Request = new([ChatMessage.FromUser("hola")]);

    [Fact]
    public async Task CompleteAsync_WhenOllamaIsNotRunning_ReportsServiceUnavailable()
    {
        var handler = FakeHttpMessageHandler.Throwing(
            new HttpRequestException("refused", new SocketException((int)SocketError.ConnectionRefused)));

        var failure = await CompleteAndCatchAsync(handler);

        Assert.Equal(LanguageModelFailure.ServiceUnavailable, failure.Failure);
    }

    [Fact]
    public async Task CompleteAsync_WhenModelIsNotInstalled_ReportsModelMissingWithPullHint()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("""{"error":"model 'qwen3:4b' not found"}""", HttpStatusCode.NotFound);

        var failure = await CompleteAndCatchAsync(handler);

        Assert.Equal(LanguageModelFailure.ModelMissing, failure.Failure);
        Assert.Contains("ollama pull qwen3:4b", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompleteAsync_WhenServerFails_ReportsServerErrorWithDetail()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("""{"error":"out of memory"}""", HttpStatusCode.InternalServerError);

        var failure = await CompleteAndCatchAsync(handler);

        Assert.Equal(LanguageModelFailure.ServerError, failure.Failure);
        Assert.Contains("out of memory", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CompleteAsync_WhenBodyIsNotJson_ReportsInvalidResponse()
    {
        var failure = await CompleteAndCatchAsync(FakeHttpMessageHandler.RespondingWith("<html>"));

        Assert.Equal(LanguageModelFailure.InvalidResponse, failure.Failure);
    }

    [Fact]
    public async Task CompleteAsync_WhenNoAnswerInTime_ReportsTimeout()
    {
        var options = OllamaTestFactory.CreateOptions();
        options.RequestTimeoutSeconds = 1;
        var service = OllamaTestFactory.CreateService(FakeHttpMessageHandler.NeverResponding(), options);

        var failure = await Assert.ThrowsAsync<LanguageModelException>(
            () => service.CompleteAsync(Request, TestContext.Current.CancellationToken));

        Assert.Equal(LanguageModelFailure.Timeout, failure.Failure);
    }

    [Fact]
    public async Task CompleteAsync_WhenCallerCancels_ThrowsOperationCanceled()
    {
        var service = OllamaTestFactory.CreateService(FakeHttpMessageHandler.NeverResponding());
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.CompleteAsync(Request, cancellation.Token));
    }

    private static Task<LanguageModelException> CompleteAndCatchAsync(FakeHttpMessageHandler handler) =>
        Assert.ThrowsAsync<LanguageModelException>(
            () => OllamaTestFactory.CreateService(handler).CompleteAsync(Request, TestContext.Current.CancellationToken));
}
