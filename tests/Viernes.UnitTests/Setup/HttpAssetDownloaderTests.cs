using System.Net;
using Viernes.Core.Setup;
using Viernes.Infrastructure.Setup;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Setup;

public sealed class HttpAssetDownloaderTests
{
    [Fact]
    public async Task Download_FollowsAllowedRedirectAndKeepsVerifiedFile()
    {
        using var folder = new TemporaryDirectory();
        var handler = new FakeHttpMessageHandler((request, _) => Task.FromResult(
            !request.RequestUri!.AbsolutePath.StartsWith("/cdn/", StringComparison.Ordinal) ? Redirect("/cdn/model.bin") : Ok(SetupTestAssets.Content)));
        var reports = new List<TransferProgress>();

        await Download(handler, SetupTestAssets.File(), folder.File("model.bin"), new InlineProgress<TransferProgress>(reports.Add));

        Assert.Equal(SetupTestAssets.Content, await File.ReadAllBytesAsync(folder.File("model.bin"), TestContext.Current.CancellationToken));
        Assert.Equal(2, handler.RequestUris.Count);
        Assert.Equal(SetupTestAssets.Content.Length, reports[^1].Completed);
    }

    [Fact]
    public async Task Download_WithWrongHash_DeletesFileAndThrows()
    {
        using var folder = new TemporaryDirectory();
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(Ok("tampered content!!"u8.ToArray())));

        var error = await Assert.ThrowsAsync<SetupException>(() =>
            Download(handler, SetupTestAssets.File(), folder.File("model.bin"), new InlineProgress<TransferProgress>(_ => { })));

        Assert.Equal(SetupFailure.HashMismatch, error.Failure);
        Assert.Empty(Directory.GetFiles(folder.Path));
    }

    [Fact]
    public async Task Download_RedirectToOtherHost_IsBlocked()
    {
        using var folder = new TemporaryDirectory();
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(Redirect("https://downloads.example.com/model.bin")));

        var error = await Assert.ThrowsAsync<SetupException>(() =>
            Download(handler, SetupTestAssets.File(), folder.File("model.bin"), new InlineProgress<TransferProgress>(_ => { })));

        Assert.Equal(SetupFailure.HostNotAllowed, error.Failure);
        Assert.Single(handler.RequestUris);
    }

    [Fact]
    public async Task Download_ServerError_IsNetworkFailure()
    {
        using var folder = new TemporaryDirectory();
        var handler = FakeHttpMessageHandler.RespondingWith(string.Empty, HttpStatusCode.NotFound);

        var error = await Assert.ThrowsAsync<SetupException>(() =>
            Download(handler, SetupTestAssets.File(), folder.File("model.bin"), new InlineProgress<TransferProgress>(_ => { })));

        Assert.Equal(SetupFailure.Network, error.Failure);
    }

    private static async Task Download(HttpMessageHandler handler, SetupAsset asset, string file, IProgress<TransferProgress> progress)
    {
        using var client = new HttpClient(handler);
        await new HttpAssetDownloader(client).DownloadAsync(asset, file, progress, TestContext.Current.CancellationToken);
    }

    private static HttpResponseMessage Redirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
        return response;
    }

    private static HttpResponseMessage Ok(byte[] content) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(content) };
}
