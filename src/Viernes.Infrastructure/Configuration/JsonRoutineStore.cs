using System.Text.Json;
using Viernes.Core.Abstractions;
using Viernes.Core.Routines;

namespace Viernes.Infrastructure.Configuration;

/// <summary>
/// Keeps routines in routines.json in the user's data folder. Writes go to a temporary file first, and a file that
/// is not valid JSON is kept as a backup instead of being lost.
/// </summary>
public sealed class JsonRoutineStore : IRoutineStore
{
    private const string TemporarySuffix = ".tmp";
    private const string BackupSuffix = ".invalid.bak";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string file;

    public JsonRoutineStore(string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        this.file = file;
    }

    public async Task<IReadOnlyList<Routine>> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(file);
            var routines = await JsonSerializer.DeserializeAsync<List<Routine>>(stream, Options, cancellationToken).ConfigureAwait(false);
            return routines?.Where(IsComplete).ToArray() ?? [];
        }
        catch (JsonException)
        {
            File.Copy(file, file + BackupSuffix, overwrite: true);
            return [];
        }
    }

    public async Task SaveAsync(IReadOnlyList<Routine> routines, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(routines);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var temporaryFile = file + TemporarySuffix;

        await using (var stream = File.Create(temporaryFile))
        {
            await JsonSerializer.SerializeAsync(stream, routines, Options, cancellationToken).ConfigureAwait(false);
        }

        File.Move(temporaryFile, file, overwrite: true);
    }

    private static bool IsComplete(Routine? routine) =>
        routine is { Name: not null, Steps: not null } && routine.Steps.All(step => step is { ToolName: not null });
}
