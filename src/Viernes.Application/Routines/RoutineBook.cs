using Viernes.Application.Automation;
using Viernes.Application.Voice;
using Viernes.Core.Abstractions;
using Viernes.Core.Routines;

namespace Viernes.Application.Routines;

/// <summary>
/// The user's routines, loaded once and written back on every change. Names are matched the way they sound,
/// ignoring "la rutina" and small speech-to-text slips.
/// </summary>
public sealed class RoutineBook
{
    public const int MaxRoutines = 30;
    public const int MaxNameLength = 40;

    private static readonly HashSet<string> Fillers = new(StringComparer.Ordinal) { "la", "el", "mi", "rutina" };

    private readonly IRoutineStore store;
    private readonly SemaphoreSlim gate = new(1, 1);
    private List<Routine>? routines;

    public RoutineBook(IRoutineStore store)
    {
        this.store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>The words that identify a routine name; empty when nothing meaningful was said.</summary>
    public static string[] Key(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var words = SpokenNameIndex.Words(name);
        return words.SkipWhile(Fillers.Contains).ToArray();
    }

    public async Task<IReadOnlyList<Routine>> AllAsync(CancellationToken cancellationToken) =>
        (await LoadedAsync(cancellationToken).ConfigureAwait(false)).ToArray();

    public async Task<Routine?> FindAsync(string name, CancellationToken cancellationToken)
    {
        var loaded = await LoadedAsync(cancellationToken).ConfigureAwait(false);
        var key = Key(name);
        return key.Length == 0 ? null : loaded.FirstOrDefault(routine => SameKey(Key(routine.Name), key));
    }

    /// <summary>Adds <paramref name="routine"/>, replacing one with the same name.</summary>
    /// <returns>False when the book is full and nothing was replaced.</returns>
    public async Task<bool> SaveAsync(Routine routine, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(routine);
        return await ChangeAsync(
            list =>
            {
                var removed = list.RemoveAll(existing => SameKey(Key(existing.Name), Key(routine.Name)));

                if (removed == 0 && list.Count >= MaxRoutines)
                {
                    return false;
                }

                list.Add(routine);
                return true;
            },
            cancellationToken).ConfigureAwait(false);
    }

    /// <returns>False when no routine has that name.</returns>
    public Task<bool> DeleteAsync(string name, CancellationToken cancellationToken)
    {
        var key = Key(name);
        return ChangeAsync(list => key.Length > 0 && list.RemoveAll(routine => SameKey(Key(routine.Name), key)) > 0, cancellationToken);
    }

    private async Task<bool> ChangeAsync(Func<List<Routine>, bool> change, CancellationToken cancellationToken)
    {
        await LoadedAsync(cancellationToken).ConfigureAwait(false);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var updated = routines!.ToList();

            if (!change(updated))
            {
                return false;
            }

            await store.SaveAsync(updated, cancellationToken).ConfigureAwait(false);
            routines = updated;
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<List<Routine>> LoadedAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            routines ??= (await store.LoadAsync(cancellationToken).ConfigureAwait(false)).ToList();
            return routines;
        }
        finally
        {
            gate.Release();
        }
    }

    private static bool SameKey(string[] first, string[] second) =>
        first.Length == second.Length && first.Zip(second).All(pair => SpokenWord.SoundsAlike(pair.First, pair.Second));
}
