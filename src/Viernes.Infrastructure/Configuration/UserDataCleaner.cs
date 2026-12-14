namespace Viernes.Infrastructure.Configuration;

/// <summary>
/// Deletes what VIERNES stored for this user: settings, routines, logs, downloaded models, voices and Piper.
/// Only these known entries are removed, never the whole folder blindly, so a custom VIERNES_DATA_DIR that
/// also holds other files keeps them. Runs after the app closed its logs and helper processes.
/// </summary>
public static class UserDataCleaner
{
    private static readonly string[] KnownFiles = [
        "settings.json", "settings.json.tmp", "settings.json.invalid.bak",
        "routines.json", "routines.json.tmp", "routines.json.invalid.bak",
    ];
    private static readonly string[] KnownFolders = ["logs", "models", "voices", "piper", "piper.staging", "downloads"];

    /// <returns>True when everything was removed; false when some file was locked or denied.</returns>
    public static bool Wipe(UserDataPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var root = paths.RootDirectory;

        if (!Directory.Exists(root))
        {
            return true;
        }

        var complete = KnownFiles.Aggregate(true, (ok, name) => TryDelete(() => File.Delete(Path.Combine(root, name))) && ok);
        complete = KnownFolders.Aggregate(complete, (ok, name) => TryDeleteFolder(Path.Combine(root, name)) && ok);

        if (complete && !Directory.EnumerateFileSystemEntries(root).Any())
        {
            complete = TryDelete(() => Directory.Delete(root));
        }

        return complete;
    }

    private static bool TryDeleteFolder(string folder) =>
        !Directory.Exists(folder) || TryDelete(() => Directory.Delete(folder, recursive: true));

    private static bool TryDelete(Action delete)
    {
        try
        {
            delete();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
