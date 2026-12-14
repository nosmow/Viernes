using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Records media commands and returns a chosen outcome.</summary>
internal sealed class FakeMediaController : IMediaController
{
    public List<MediaCommand> Sent { get; } = [];

    public MediaOutcome Outcome { get; set; } = MediaOutcome.Done;

    public Task<MediaOutcome> SendAsync(MediaCommand command, CancellationToken cancellationToken)
    {
        Sent.Add(command);
        return Task.FromResult(Outcome);
    }
}
