using System.Security.Cryptography;
using System.Text;
using Viernes.Core.Setup;

namespace Viernes.UnitTests.Setup;

/// <summary>
/// Small in-memory assets with matching hashes for setup tests.
/// </summary>
internal static class SetupTestAssets
{
    public static readonly byte[] Content = Encoding.UTF8.GetBytes("viernes test asset");

    public static SetupAsset File(string source = "https://huggingface.co/org/repo/resolve/abc/model.bin", byte[]? content = null)
    {
        var bytes = content ?? Content;
        return new SetupAsset(
            "test",
            "Test asset",
            new Uri(source),
            Convert.ToHexStringLower(SHA256.HashData(bytes)),
            bytes.Length,
            "MIT",
            SetupFolder.WhisperModels,
            "model.bin");
    }
}
