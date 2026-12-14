using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// The last actions that succeeded, so "guarda esto como modo trabajo" can turn them into a routine.
/// Kept in memory only, for a limited time, and emptied once saved.
/// </summary>
public sealed class RecentActions
{
    public const int MaxSteps = 8;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly TimeProvider timeProvider;
    private readonly Lock gate = new();
    private readonly List<(DateTimeOffset At, ToolCall Call)> actions = [];

    public RecentActions(TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    /// <summary>Remembers <paramref name="call"/> when a routine may hold it; other calls are ignored.</summary>
    public void Record(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!RoutineSteps.IsReplayable(call.Name))
        {
            return;
        }

        // The arguments may belong to a JSON document that is disposed after the turn.
        var copy = call with { Arguments = call.Arguments.Clone() };

        lock (gate)
        {
            actions.Add((timeProvider.GetUtcNow(), copy));

            if (actions.Count > MaxSteps)
            {
                actions.RemoveAt(0);
            }
        }
    }

    /// <summary>The recent actions, oldest first.</summary>
    public IReadOnlyList<ToolCall> Snapshot()
    {
        lock (gate)
        {
            var oldest = timeProvider.GetUtcNow() - Window;
            actions.RemoveAll(action => action.At < oldest);
            return actions.Select(action => action.Call).ToArray();
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            actions.Clear();
        }
    }
}
