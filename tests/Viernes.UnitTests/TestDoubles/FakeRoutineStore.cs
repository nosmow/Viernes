using Viernes.Core.Abstractions;
using Viernes.Core.Routines;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Keeps routines in memory and counts writes.</summary>
internal sealed class FakeRoutineStore : IRoutineStore
{
    public List<Routine> Routines { get; } = [];

    public int Saves { get; private set; }

    public Task<IReadOnlyList<Routine>> LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Routine>>(Routines.ToArray());

    public Task SaveAsync(IReadOnlyList<Routine> routines, CancellationToken cancellationToken)
    {
        Saves++;
        Routines.Clear();
        Routines.AddRange(routines);
        return Task.CompletedTask;
    }
}
