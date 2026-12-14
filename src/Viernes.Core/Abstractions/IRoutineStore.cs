using Viernes.Core.Routines;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Keeps the user's routines between sessions.
/// </summary>
public interface IRoutineStore
{
    /// <summary>The saved routines; empty when none were saved or the file could not be read.</summary>
    Task<IReadOnlyList<Routine>> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Replaces every saved routine with <paramref name="routines"/>.</summary>
    /// <exception cref="IOException">The routines could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    Task SaveAsync(IReadOnlyList<Routine> routines, CancellationToken cancellationToken);
}
