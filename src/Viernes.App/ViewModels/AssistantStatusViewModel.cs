using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Presentation;
using Viernes.Core.Assistant;

namespace Viernes.App.ViewModels;

/// <summary>
/// Shared assistant state (drives the face) and the error banner shown at the top of the window.
/// </summary>
public sealed partial class AssistantStatusViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateLabel))]
    public partial AssistantState State { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyCanExecuteChangedFor(nameof(DismissErrorCommand))]
    public partial string? ErrorMessage { get; set; }

    /// <summary>True while the microphone is on; the resting state is then "listening" instead of "idle".</summary>
    [ObservableProperty]
    public partial bool IsListeningEnabled { get; set; }

    /// <summary>True while the microphone is picking up speech; the face changes color then.</summary>
    [ObservableProperty]
    public partial bool IsHearingVoice { get; set; }

    public string StateLabel => UserMessages.StateLabel(State);

    public bool HasError => ErrorMessage is not null;

    /// <summary>Shows <paramref name="message"/> in the banner; a failed operation also turns the face red.</summary>
    public void ShowError(string message, bool operationFailed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ErrorMessage = message;

        if (operationFailed)
        {
            State = AssistantState.Error;
        }
    }

    /// <summary>Removes the banner only if it still shows <paramref name="message"/>.</summary>
    public void ClearError(string message)
    {
        if (ErrorMessage == message)
        {
            DismissError();
        }
    }

    /// <summary>Returns to the resting state once a turn ends.</summary>
    public void SetIdle() => State = IsListeningEnabled ? AssistantState.Listening : AssistantState.Idle;

    partial void OnIsListeningEnabledChanged(bool value)
    {
        if (State is AssistantState.Idle or AssistantState.Listening)
        {
            SetIdle();
        }
    }

    [RelayCommand(CanExecute = nameof(HasError))]
    private void DismissError()
    {
        ErrorMessage = null;

        if (State == AssistantState.Error)
        {
            SetIdle();
        }
    }
}
