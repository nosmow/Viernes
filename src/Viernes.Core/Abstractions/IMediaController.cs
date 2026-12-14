using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Controls the media session Windows shows in its volume flyout, whichever app owns it.
/// </summary>
public interface IMediaController
{
    Task<MediaOutcome> SendAsync(MediaCommand command, CancellationToken cancellationToken);
}
