using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Voice;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.App.ViewModels;

/// <summary>
/// Microphone switch. While on, recognised commands are sent to the chat and listening pauses during each reply,
/// so the assistant never hears itself. The microphone is off by default.
/// </summary>
public sealed partial class VoiceViewModel : ObservableObject, IDisposable
{
    private readonly VoiceListener listener;
    private readonly ISpeechRecognizer recognizer;
    private readonly ISpeechSynthesizer synthesizer;
    private readonly ChatViewModel chat;
    private readonly VoiceAnswerRouter answers;
    private readonly AssistantStatusViewModel status;
    private readonly IUiDispatcher dispatcher;
    private readonly ILogger<VoiceViewModel> logger;
    private static readonly TimeSpan RestartPollInterval = TimeSpan.FromMilliseconds(20);
    private CancellationTokenSource? listening;
    private bool restarting;

    public VoiceViewModel(
        VoiceListener listener,
        ISpeechRecognizer recognizer,
        ISpeechSynthesizer synthesizer,
        ChatViewModel chat,
        VoiceAnswerRouter answers,
        AssistantStatusViewModel status,
        IUiDispatcher dispatcher,
        ILogger<VoiceViewModel> logger)
    {
        this.listener = listener;
        this.recognizer = recognizer;
        this.synthesizer = synthesizer;
        this.chat = chat;
        this.answers = answers;
        this.status = status;
        this.dispatcher = dispatcher;
        this.logger = logger;
        listener.CommandRecognized += OnCommandRecognized;
        listener.AwaitingCommandChanged += (_, awaiting) => dispatcher.Post(() => IsAwaitingCommand = awaiting);
        listener.UtteranceHeard += (_, heard) => LogUtterance(heard);
        listener.HearingVoiceChanged += (_, hearing) => dispatcher.Post(() => status.IsHearingVoice = hearing && IsListening);
        chat.SendCommand.PropertyChanged += OnChatCommandChanged;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MicrophoneLabel))]
    public partial bool IsListening { get; private set; }

    [ObservableProperty]
    public partial bool IsAwaitingCommand { get; private set; }

    public string MicrophoneLabel => IsListening ? UserMessages.MicrophoneOn : UserMessages.MicrophoneOff;

    [RelayCommand]
    private async Task ToggleListeningAsync(CancellationToken cancellationToken)
    {
        if (listening is not null)
        {
            await listening.CancelAsync();
            return;
        }

        if (recognizer.CheckAvailability() is { } failure)
        {
            status.ShowError(UserMessages.Voice(failure), operationFailed: false);
            return;
        }

        try
        {
            synthesizer.Prepare();
            await recognizer.PrepareAsync(cancellationToken);
        }
        catch (VoiceException exception)
        {
            ReportFailure(exception);
            return;
        }

        var session = new CancellationTokenSource();
        listening = session;
        SetListening(true);
        _ = RunListenerAsync(session);
    }

    /// <summary>Restarts listening with the newly selected microphone; does nothing while the microphone is off.</summary>
    public async Task RestartIfListeningAsync()
    {
        if (listening is not { } session)
        {
            return;
        }

        restarting = true;
        await session.CancelAsync();

        // The listener reports that it stopped through the dispatcher, which keeps running during this wait.
        while (listening is not null)
        {
            await Task.Delay(RestartPollInterval);
        }

        restarting = false;
        await ToggleListeningCommand.ExecuteAsync(null);
    }

    public void Dispose() => listening?.Cancel();

    private async Task RunListenerAsync(CancellationTokenSource session)
    {
        try
        {
            await Task.Run(() => listener.RunAsync(session.Token), session.Token);
        }
        catch (OperationCanceledException)
        {
            // Switched off by the user.
        }
        catch (VoiceException exception)
        {
            dispatcher.Post(() => ReportFailure(exception));
        }
        finally
        {
            // Disposed on the UI thread, where the switch may still be cancelling it.
            dispatcher.Post(() =>
            {
                // With the microphone off the model only takes memory (about 1 GB of RAM and 600 MB of GPU); a microphone
                // change keeps it. Read before clearing the session, because that is what lets the restart go on.
                var releaseModel = !restarting;
                listening = null;
                session.Dispose();
                SetListening(false);
                if (releaseModel)
                {
                    _ = recognizer.ReleaseAsync();
                }
            });
        }
    }

    private void OnCommandRecognized(object? sender, string command)
    {
        // Pause at once on the listening thread; the chat resumes listening when the reply ends.
        listener.IsPaused = true;

        if (answers.TryAnswer(command))
        {
            return;
        }

        dispatcher.Post(() =>
        {
            if (!chat.SubmitVoiceCommand(command))
            {
                listener.IsPaused = chat.SendCommand.IsRunning;
            }
        });
    }

    private void OnChatCommandChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(IAsyncRelayCommand.IsRunning))
        {
            listener.IsPaused = chat.SendCommand.IsRunning;
        }
    }

    private void SetListening(bool value)
    {
        IsListening = value;
        IsAwaitingCommand = false;
        status.IsListeningEnabled = value;
    }

    private void ReportFailure(VoiceException exception)
    {
        logger.LogWarning(exception, "Voice input failed: {Failure}", exception.Failure);
        status.ShowError(UserMessages.Voice(exception.Failure), operationFailed: false);
    }

    // Only timings and outcomes are logged, never what was said; they are used to measure the activation rate.
    private void LogUtterance(UtteranceHeard heard) =>
        logger.LogInformation(
            "Utterance of {AudioMs} ms recognised in {RecognitionMs} ms; wake word {WakeWord}, command {HasCommand}",
            (int)heard.AudioDuration.TotalMilliseconds,
            (int)heard.Transcription.ProcessingTime.TotalMilliseconds,
            heard.Match.Detected,
            heard.Match.HasCommand);
}
