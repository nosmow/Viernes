using Viernes.App.Presentation;
using Viernes.Application.Voice;

namespace Viernes.App.ViewModels;

/// <summary>
/// Lets the user answer a confirmation question by voice. Listening resumes only after the question was heard in full,
/// so the microphone cannot pick up the assistant's own voice, and the next utterance needs no wake word.
/// </summary>
public sealed class VoiceAnswerRouter
{
    private readonly ConfirmationViewModel confirmation;
    private readonly IUiDispatcher dispatcher;

    public VoiceAnswerRouter(VoiceListener listener, ConfirmationViewModel confirmation, ChatViewModel chat, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(listener);
        ArgumentNullException.ThrowIfNull(chat);
        this.confirmation = confirmation;
        this.dispatcher = dispatcher;
        confirmation.VoiceAnswerExpected += (_, _) =>
        {
            listener.IsPaused = false;
            listener.OpenCommandWindow();
        };
        confirmation.Settled += (_, _) => dispatcher.Post(() => listener.IsPaused = chat.SendCommand.IsRunning);
    }

    /// <summary>Delivers <paramref name="utterance"/> as the answer when a spoken question is waiting; called on the listening thread.</summary>
    public bool TryAnswer(string utterance)
    {
        if (!confirmation.IsAwaitingVoiceAnswer)
        {
            return false;
        }

        dispatcher.Post(() => confirmation.AnswerByVoice(utterance));
        return true;
    }
}
