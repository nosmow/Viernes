namespace Viernes.Infrastructure.Configuration;

/// <summary>
/// Locations of per-user data (settings, logs), kept apart from the installation folder.
/// Defaults to %LOCALAPPDATA%\Viernes; the VIERNES_DATA_DIR environment variable overrides it.
/// </summary>
public sealed class UserDataPaths
{
    public const string DataDirectoryVariable = "VIERNES_DATA_DIR";

    private const string ApplicationFolderName = "Viernes";
    private const string SettingsFileName = "settings.json";
    private const string LogsFolderName = "logs";

    public UserDataPaths(string rootDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        if (!Path.IsPathFullyQualified(rootDirectory))
        {
            throw new ArgumentException("The data directory must be an absolute path.", nameof(rootDirectory));
        }

        RootDirectory = rootDirectory;
    }

    public string RootDirectory { get; }

    public string SettingsFile => Path.Combine(RootDirectory, SettingsFileName);

    public string LogsDirectory => Path.Combine(RootDirectory, LogsFolderName);

    public static UserDataPaths FromEnvironment()
    {
        var overridden = Environment.GetEnvironmentVariable(DataDirectoryVariable);

        if (!string.IsNullOrWhiteSpace(overridden))
        {
            return new UserDataPaths(overridden);
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return new UserDataPaths(Path.Combine(localAppData, ApplicationFolderName));
    }
}
