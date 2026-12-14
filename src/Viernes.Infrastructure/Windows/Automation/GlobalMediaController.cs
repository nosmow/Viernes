using System.Runtime.InteropServices;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Windows.Media.Control;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Sends play, pause, next and previous to the current media session through the Windows Runtime
/// (GlobalSystemMediaTransportControlsSessionManager): the same session the volume flyout and the media keys control.
/// Unlike a media key, pause only pauses, so "pausa" never starts music that was stopped.
/// </summary>
public sealed class GlobalMediaController : IMediaController
{
    public async Task<MediaOutcome> SendAsync(MediaCommand command, CancellationToken cancellationToken)
    {
        GlobalSystemMediaTransportControlsSessionManager manager;

        try
        {
            manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask(cancellationToken).ConfigureAwait(false);
        }
        catch (COMException)
        {
            return MediaOutcome.NoSession;
        }

        if (manager.GetCurrentSession() is not { } session)
        {
            return MediaOutcome.NoSession;
        }

        var operation = command switch
        {
            MediaCommand.Play => session.TryPlayAsync(),
            MediaCommand.Pause => session.TryPauseAsync(),
            MediaCommand.Next => session.TrySkipNextAsync(),
            _ => session.TrySkipPreviousAsync(),
        };

        try
        {
            return await operation.AsTask(cancellationToken).ConfigureAwait(false) ? MediaOutcome.Done : MediaOutcome.Refused;
        }
        catch (COMException)
        {
            // The app closed its session between the lookup and the command.
            return MediaOutcome.NoSession;
        }
    }
}
