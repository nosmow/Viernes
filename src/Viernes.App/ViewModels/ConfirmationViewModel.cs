using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Presentation;
using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.App.ViewModels;

/// <summary>
/// Shows a sensitive action's question with Yes and No buttons. During a voice turn the question is also spoken
/// and the next utterance is taken as the answer. Only a clear yes runs the action.
/// </summary>
public sealed partial class ConfirmationViewModel : ObservableObject, IConfirmationPrompt
{
    private readonly IUiDispatcher dispatcher;
    private TaskCompletionSource<bool>? pending;
    private volatile bool awaitingVoiceAnswer;

    public ConfirmationViewModel(IUiDispatcher dispatcher)
    {
        this.dispatcher = dispatcher;
    }

    [ObservableProperty]
    public partial string? Question { get; private set; }

    [ObservableProperty]
    public partial bool IsPending { get; private set; }

    /// <summary>True while a spoken question waits for a spoken answer; read from the listening thread.</summary>
    public bool IsAwaitingVoiceAnswer => awaitingVoiceAnswer;

    /// <summary>Set by the chat during a voice turn: speaks the question and returns once it has been heard.</summary>
    public Func<string, Task>? SpeakQuestionAsync { get; set; }

    /// <summary>Raised after the question was spoken, so the microphone can listen for the answer.</summary>
    public event EventHandler? VoiceAnswerExpected;

    /// <summary>Raised when the question was answered, rejected or timed out.</summary>
    public event EventHandler? Settled;

    public async Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var speak = SpeakQuestionAsync;
        dispatcher.Post(() => Show(answer, request.Question));
        using var registration = cancellationToken.Register(() => answer.TrySetCanceled(cancellationToken));

        try
        {
            if (speak is not null)
            {
                await speak(request.Question).WaitAsync(cancellationToken);
                awaitingVoiceAnswer = true;
                VoiceAnswerExpected?.Invoke(this, EventArgs.Empty);
            }

            return await answer.Task;
        }
        finally
        {
            awaitingVoiceAnswer = false;
            dispatcher.Post(() => Hide(answer));
            Settled?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Takes a recognised utterance as the answer; anything but a clear yes is a no.</summary>
    public void AnswerByVoice(string spoken)
    {
        ArgumentNullException.ThrowIfNull(spoken);
        pending?.TrySetResult(ConfirmationAnswer.IsYes(spoken));
    }

    [RelayCommand]
    private void Accept() => pending?.TrySetResult(true);

    [RelayCommand]
    private void Reject() => pending?.TrySetResult(false);

    private void Show(TaskCompletionSource<bool> answer, string question)
    {
        pending = answer;
        Question = question;
        IsPending = true;
    }

    private void Hide(TaskCompletionSource<bool> answer)
    {
        if (pending != answer)
        {
            return;
        }

        pending = null;
        Question = null;
        IsPending = false;
    }
}
