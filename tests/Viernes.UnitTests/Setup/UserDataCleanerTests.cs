using Viernes.Infrastructure.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Setup;

public sealed class UserDataCleanerTests
{
    [Fact]
    public void Wipe_RemovesVoiceFilesSettingsAndLogsAndEmptyRoot()
    {
        using var folder = new TemporaryDirectory();
        var paths = new UserDataPaths(folder.File("Viernes"));
        Directory.CreateDirectory(paths.WhisperModelsDirectory);
        Directory.CreateDirectory(paths.LogsDirectory);
        File.WriteAllText(paths.SettingsFile, "{}");
        File.WriteAllText(Path.Combine(paths.WhisperModelsDirectory, "ggml-small.bin"), "x");

        Assert.True(UserDataCleaner.Wipe(paths));
        Assert.False(Directory.Exists(paths.RootDirectory));
    }

    [Fact]
    public void Wipe_KeepsFilesItDoesNotOwn()
    {
        using var folder = new TemporaryDirectory();
        var paths = new UserDataPaths(folder.Path);
        File.WriteAllText(paths.SettingsFile, "{}");
        File.WriteAllText(folder.File("notes.txt"), "user file");

        Assert.True(UserDataCleaner.Wipe(paths));
        Assert.False(File.Exists(paths.SettingsFile));
        Assert.True(File.Exists(folder.File("notes.txt")));
    }
}
