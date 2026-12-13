using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Records launched applications and simulates which ones are running and how closing ends.
/// </summary>
internal sealed class FakeApplicationLauncher : IApplicationLauncher
{
    public List<string> Launched { get; } = [];

    public List<string> Closed { get; } = [];

    public HashSet<string> Running { get; } = new(StringComparer.Ordinal);

    public CloseOutcome CloseResult { get; set; } = CloseOutcome.Closed;

    public void Launch(AllowedApplication application) => Launched.Add(application.Target);

    public bool IsRunning(AllowedApplication application) => Running.Contains(application.Name);

    public Task<CloseOutcome> CloseAsync(AllowedApplication application, CancellationToken cancellationToken)
    {
        Closed.Add(application.Name);
        return Task.FromResult(CloseResult);
    }
}
