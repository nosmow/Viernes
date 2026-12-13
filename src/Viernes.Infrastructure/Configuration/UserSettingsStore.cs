using System.Text.Json;
using System.Text.Json.Nodes;

namespace Viernes.Infrastructure.Configuration;

/// <summary>
/// Updates individual values of the user's settings.json while keeping every other value untouched.
/// Writes go to a temporary file first so a crash never leaves a half-written settings file.
/// </summary>
public sealed class UserSettingsStore
{
    private const string TemporarySuffix = ".tmp";
    private const string BackupSuffix = ".invalid.bak";

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private readonly string settingsFile;
    private readonly SemaphoreSlim writeGate = new(1, 1);

    public UserSettingsStore(string settingsFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFile);
        this.settingsFile = settingsFile;
    }

    /// <summary>
    /// Sets <paramref name="values"/> inside <paramref name="sectionName"/>. A settings file that is not valid JSON
    /// is kept as a backup and replaced, because the user asked to save new values from the interface.
    /// </summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or folder is not writable.</exception>
    public async Task SaveSectionValuesAsync(
        string sectionName,
        IReadOnlyDictionary<string, JsonNode?> values,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);
        ArgumentNullException.ThrowIfNull(values);
        await writeGate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var root = await ReadRootAsync(cancellationToken).ConfigureAwait(false);

            if (root[sectionName] is not JsonObject section)
            {
                section = [];
                root[sectionName] = section;
            }

            foreach (var (key, value) in values)
            {
                section[key] = value?.DeepClone();
            }

            await WriteAtomicallyAsync(root, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            writeGate.Release();
        }
    }

    private async Task<JsonObject> ReadRootAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(settingsFile))
        {
            return [];
        }

        var text = await File.ReadAllTextAsync(settingsFile, cancellationToken).ConfigureAwait(false);

        try
        {
            return JsonNode.Parse(text) as JsonObject ?? throw new JsonException("The root is not an object.");
        }
        catch (JsonException)
        {
            File.Copy(settingsFile, settingsFile + BackupSuffix, overwrite: true);
            return [];
        }
    }

    private async Task WriteAtomicallyAsync(JsonObject root, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsFile)!);
        var temporaryFile = settingsFile + TemporarySuffix;
        await File.WriteAllTextAsync(temporaryFile, root.ToJsonString(WriteOptions), cancellationToken).ConfigureAwait(false);
        File.Move(temporaryFile, settingsFile, overwrite: true);
    }
}
