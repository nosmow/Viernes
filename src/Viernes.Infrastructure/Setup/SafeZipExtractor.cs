using System.IO.Compression;
using Viernes.Core.Setup;

namespace Viernes.Infrastructure.Setup;

/// <summary>
/// Extracts a zip whose files live under one root folder (piper/...) into a target folder, dropping that root.
/// Entries that would land outside the target (absolute paths, "..") make the whole archive invalid.
/// The archive is first extracted into a staging folder, so a failure never leaves a half-installed target.
/// </summary>
public static class SafeZipExtractor
{
    public static void ExtractSingleRoot(string archiveFile, string targetDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(archiveFile);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetDirectory);
        var target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(targetDirectory));
        var staging = target + ".staging";
        DeleteIfExists(staging);

        try
        {
            using (var archive = ZipFile.OpenRead(archiveFile))
            {
                var root = FindSingleRoot(archive);

                foreach (var entry in archive.Entries)
                {
                    ExtractEntry(entry, root, staging);
                }
            }

            DeleteIfExists(target);
            Directory.Move(staging, target);
        }
        catch (InvalidDataException exception)
        {
            throw new SetupException(SetupFailure.InvalidArchive, "The archive is damaged.", exception);
        }
        finally
        {
            DeleteIfExists(staging);
        }
    }

    private static string FindSingleRoot(ZipArchive archive)
    {
        var roots = archive.Entries
            .Select(entry => entry.FullName.Replace('\\', '/').Split('/')[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return roots.Length == 1 && roots[0].Length > 0 && archive.Entries.All(entry => entry.FullName.Contains('/', StringComparison.Ordinal))
            ? roots[0]
            : throw new SetupException(SetupFailure.InvalidArchive, "The archive must contain a single root folder.");
    }

    private static void ExtractEntry(ZipArchiveEntry entry, string root, string staging)
    {
        var relative = entry.FullName.Replace('\\', '/')[(root.Length + 1)..];

        if (relative.Length == 0)
        {
            return;
        }

        var destination = Path.GetFullPath(Path.Combine(staging, relative));

        if (!destination.StartsWith(staging + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new SetupException(SetupFailure.InvalidArchive, "An archive entry points outside the target folder.");
        }

        if (relative.EndsWith('/'))
        {
            Directory.CreateDirectory(destination);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        entry.ExtractToFile(destination, overwrite: false);
    }

    private static void DeleteIfExists(string directory)
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
