using Viernes.Application.Setup;
using Viernes.Infrastructure.Setup;

namespace Viernes.UnitTests.Setup;

public sealed class DownloadPolicyTests
{
    [Theory]
    [InlineData("https://huggingface.co/ggerganov/whisper.cpp/resolve/x/ggml-small.bin")]
    [InlineData("https://us.aws.cdn.hf.co/xet-bridge-us/abc")]
    [InlineData("https://release-assets.githubusercontent.com/asset")]
    public void OfficialHttpsHosts_AreAllowed(string address) =>
        Assert.True(DownloadHostPolicy.IsAllowed(new Uri(address)));

    [Theory]
    [InlineData("http://huggingface.co/model.bin")]
    [InlineData("https://evilhuggingface.co/model.bin")]
    [InlineData("https://huggingface.co.evil.com/model.bin")]
    [InlineData("https://user:pass@github.com/file.zip")]
    [InlineData("file:///C:/Windows/notepad.exe")]
    public void OtherAddresses_AreRejected(string address) =>
        Assert.False(DownloadHostPolicy.IsAllowed(new Uri(address)));

    [Fact]
    public void Catalog_IsPinnedVerifiedAndOnAllowedHosts()
    {
        foreach (var asset in SetupCatalog.Voice)
        {
            Assert.True(DownloadHostPolicy.IsAllowed(asset.Source), asset.Id);
            Assert.Matches("^[0-9a-f]{64}$", asset.Sha256);
            Assert.DoesNotContain("/main/", asset.Source.AbsolutePath, StringComparison.Ordinal);
            Assert.True(asset.SizeBytes > 0);
        }

        Assert.Equal(SetupCatalog.Voice.Count, SetupCatalog.Voice.Select(a => (a.Folder, a.TargetFile)).Distinct().Count());
    }
}
