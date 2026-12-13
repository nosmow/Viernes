using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Voice;
using Viernes.Core.Voice;

namespace Viernes.App.ViewModels;

/// <summary>
/// Speaks replies to voice commands. A voice problem is reported but never loses the written reply.
/// </summary>
public sealed class ReplySpeaker
{
    private readonly SpeechResponder responder;
    private readonly AssistantStatusViewModel status;
    private readonly ILogger<ReplySpeaker> logger;

    public ReplySpeaker(SpeechResponder responder, AssistantStatusViewModel status, ILogger<ReplySpeaker> logger)
    {
        this.responder = responder;
        this.status = status;
        this.logger = logger;
    }

    /// <summary>Returns null when speech cannot start; the reason is shown in the banner.</summary>
    public SpokenReply? TryStart(CancellationToken cancellationToken)
    {
        try
        {
            return responder.Start(cancellationToken);
        }
        catch (VoiceException exception)
        {
            Report(exception);
            return null;
        }
    }

    /// <summary>Waits until the reply was heard; returns a note for the message when speaking failed.</summary>
    /// <exception cref="OperationCanceledException">The user interrupted the reply.</exception>
    public async Task<string?> FinishAsync(SpokenReply reply)
    {
        ArgumentNullException.ThrowIfNull(reply);

        try
        {
            await reply.CompleteAsync();
            return null;
        }
        catch (VoiceException exception)
        {
            Report(exception);
            return UserMessages.SpeechFailedNote;
        }
    }

    private void Report(VoiceException exception)
    {
        logger.LogWarning(exception, "Spoken reply failed: {Failure}", exception.Failure);
        status.ShowError(UserMessages.Voice(exception.Failure), operationFailed: false);
    }
}
