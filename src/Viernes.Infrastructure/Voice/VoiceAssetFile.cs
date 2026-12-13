namespace Viernes.Infrastructure.Voice;

/// <summary>
/// Model and voice names in settings must be plain file names inside the app's data folders, never paths.
/// </summary>
internal static class VoiceAssetFile
{
    public static bool IsPlainFileName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
        && name is not "." and not ".."
        && string.Equals(Path.GetFileName(name), name, StringComparison.Ordinal);
}
