namespace Viernes.Infrastructure.Configuration;

/// <summary>
/// Locations of per-user data (settings, routines, logs, voice models), kept apart from the installation folder.
/// Defaults to %LOCALAPPDATA%\Viernes; the VIERNES_DATA_DIR environment variable overrides it.
/// </summary>
public sealed class UserDataPaths
{
    public const string DataDirectoryVariable = "VIERNES_DATA_DIR";

    private const string ApplicationFolderName = "Viernes";
    private const string SettingsFileName = "settings.json";
    private const string RoutinesFileName = "routines.json";
    private const string LogsFolderName = "logs";
    private const string WhisperModelsFolder = @"models\whisper";
    private const string VoicesFolderName = "voices";
    private const string PiperFolderName = "piper";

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

    public string RoutinesFile => Path.Combine(RootDirectory, RoutinesFileName);

    public string LogsDirectory => Path.Combine(RootDirectory, LogsFolderName);

    public string WhisperModelsDirectory => Path.Combine(RootDirectory, WhisperModelsFolder);

    public string VoicesDirectory => Path.Combine(RootDirectory, VoicesFolderName);

    public string PiperDirectory => Path.Combine(RootDirectory, PiperFolderName);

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
