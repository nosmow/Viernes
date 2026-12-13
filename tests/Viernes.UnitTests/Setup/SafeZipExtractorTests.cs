using System.IO.Compression;
using Viernes.Core.Setup;
using Viernes.Infrastructure.Setup;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Setup;

public sealed class SafeZipExtractorTests
{
    [Fact]
    public void Extract_DropsRootFolderAndReplacesTarget()
    {
        using var folder = new TemporaryDirectory();
        var zip = CreateZip(folder, "piper/piper.exe", "piper/espeak-ng-data/voice");
        var target = folder.File("piper");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "old.txt"), "old");

        SafeZipExtractor.ExtractSingleRoot(zip, target);

        Assert.True(File.Exists(Path.Combine(target, "piper.exe")));
        Assert.True(File.Exists(Path.Combine(target, "espeak-ng-data", "voice")));
        Assert.False(File.Exists(Path.Combine(target, "old.txt")));
        Assert.False(Directory.Exists(target + ".staging"));
    }

    [Fact]
    public void Extract_EntryEscapingTarget_IsRejectedAndNothingInstalled()
    {
        using var folder = new TemporaryDirectory();
        var zip = CreateZip(folder, "piper/piper.exe", "piper/../../evil.exe");
        var target = folder.File("piper");

        var error = Assert.Throws<SetupException>(() => SafeZipExtractor.ExtractSingleRoot(zip, target));

        Assert.Equal(SetupFailure.InvalidArchive, error.Failure);
        Assert.False(Directory.Exists(target));
        Assert.False(File.Exists(folder.File("evil.exe")));
    }

    [Fact]
    public void Extract_WithoutSingleRoot_IsRejected()
    {
        using var folder = new TemporaryDirectory();
        var zip = CreateZip(folder, "piper.exe", "other/file.dll");

        var error = Assert.Throws<SetupException>(() => SafeZipExtractor.ExtractSingleRoot(zip, folder.File("piper")));

        Assert.Equal(SetupFailure.InvalidArchive, error.Failure);
    }

    private static string CreateZip(TemporaryDirectory folder, params string[] entries)
    {
        var path = folder.File("test.zip");

        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            foreach (var name in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(name);
            }
        }

        return path;
    }
}
