using Viernes.Core.Setup;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Setup;

public sealed class OllamaModelInstallerTests
{
    private static readonly Uri BaseUrl = new("http://127.0.0.1:11434");

    [Fact]
    public async Task Install_ReportsProgressAndSendsModelName()
    {
        const string Lines = """
            {"status":"pulling manifest"}
            {"status":"pulling abc","total":200,"completed":50}
            {"status":"pulling abc","total":200,"completed":200}
            {"status":"success"}
            """;
        var handler = FakeHttpMessageHandler.RespondingWith(Lines);
        var reports = new List<TransferProgress>();

        await Install(handler, new InlineProgress<TransferProgress>(reports.Add));

        Assert.Equal(new Uri(BaseUrl, "api/pull"), handler.RequestUris.Single());
        Assert.Contains("\"model\":\"qwen3:4b-instruct\"", handler.RequestBodies.Single(), StringComparison.Ordinal);
        Assert.Equal([0.25, 1.0], reports.Select(r => r.Fraction));
    }

    [Fact]
    public async Task Install_ErrorLine_Throws()
    {
        var handler = FakeHttpMessageHandler.RespondingWith("{\"error\":\"pull model manifest: file does not exist\"}");

        var error = await Assert.ThrowsAsync<SetupException>(() => Install(handler, new InlineProgress<TransferProgress>(_ => { })));

        Assert.Equal(SetupFailure.ModelPullFailed, error.Failure);
    }

    [Fact]
    public async Task Install_OllamaNotRunning_IsReported()
    {
        var handler = FakeHttpMessageHandler.Throwing(new HttpRequestException("refused"));

        var error = await Assert.ThrowsAsync<SetupException>(() => Install(handler, new InlineProgress<TransferProgress>(_ => { })));

        Assert.Equal(SetupFailure.OllamaUnavailable, error.Failure);
    }

    private static async Task Install(HttpMessageHandler handler, IProgress<TransferProgress> progress)
    {
        using var client = new HttpClient(handler);
        await new OllamaModelInstaller(client, () => BaseUrl)
            .InstallAsync("qwen3:4b-instruct", progress, TestContext.Current.CancellationToken);
    }
}
