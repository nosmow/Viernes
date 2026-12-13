using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Viernes.App.Presentation;
using Viernes.Application.Conversation;
using Viernes.Core.Assistant;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;

namespace Viernes.App.ViewModels;

/// <summary>
/// Conversation history and keyboard input. Answers stream in without blocking the interface and can be cancelled.
/// </summary>
public sealed partial class ChatViewModel : ObservableObject
{
    private readonly ConversationService conversation;
    private readonly AssistantStatusViewModel status;
    private readonly IUiDispatcher dispatcher;
    private readonly TimeProvider timeProvider;
    private readonly ReplySpeaker replySpeaker;
    private readonly ConfirmationViewModel confirmation;
    private readonly ILogger<ChatViewModel> logger;
    private string? pendingVoiceCommand;

    public ChatViewModel(
        ConversationService conversation,
        AssistantStatusViewModel status,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ReplySpeaker replySpeaker,
        ConfirmationViewModel confirmation,
        ILogger<ChatViewModel> logger)
    {
        this.replySpeaker = replySpeaker;
        this.confirmation = confirmation;
        this.conversation = conversation;
        this.status = status;
        this.dispatcher = dispatcher;
        this.timeProvider = timeProvider;
        this.logger = logger;
        Messages.CollectionChanged += (_, _) => ClearCommand.NotifyCanExecuteChanged();
        SendCommand.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(IAsyncRelayCommand.IsRunning))
            {
                ClearCommand.NotifyCanExecuteChanged();
            }
        };
    }

    public ObservableCollection<ChatMessageViewModel> Messages { get; } = [];

    public ConfirmationViewModel Confirmation => confirmation;

    public int MaxInputLength => conversation.MaxUserMessageCharacters;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    public partial string InputText { get; set; } = string.Empty;

    private bool CanSend => pendingVoiceCommand is not null || !string.IsNullOrWhiteSpace(InputText);

    private bool CanClear => Messages.Count > 0 && !SendCommand.IsRunning;

    /// <summary>Sends a recognised voice command; its reply is also spoken. Ignored while another turn is running.</summary>
    public bool SubmitVoiceCommand(string command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);

        if (SendCommand.IsRunning)
        {
            return false;
        }

        pendingVoiceCommand = command.Trim();
        SendCommand.Execute(null);
        return true;
    }

    [RelayCommand(CanExecute = nameof(CanSend), IncludeCancelCommand = true)]
    private async Task SendAsync(CancellationToken cancellationToken)
    {
        var voiceCommand = pendingVoiceCommand;
        pendingVoiceCommand = null;
        var text = voiceCommand ?? InputText.Trim();
        var speech = voiceCommand is null ? null : VoiceTurnSpeech.TryStart(replySpeaker, cancellationToken);
        confirmation.SpeakQuestionAsync = speech is null ? null : speech.SpeakAndWaitAsync;

        // Typed text is consumed; a voice command leaves whatever the user was typing untouched.
        if (voiceCommand is null)
        {
            InputText = string.Empty;
        }

        Messages.Add(new ChatMessageViewModel(ChatRole.User, text, timeProvider.GetLocalNow()));
        var reply = new ChatMessageViewModel(ChatRole.Assistant, string.Empty, timeProvider.GetLocalNow()) { IsStreaming = true };
        Messages.Add(reply);
        status.State = AssistantState.Thinking;

        try
        {
            var completion = await conversation.SendStreamingAsync(
                text,
                delta =>
                {
                    speech?.Append(delta);
                    dispatcher.Post(() => AppendDelta(reply, delta));
                },
                cancellationToken);

            reply.Text = completion.Content.Length > 0 ? completion.Content : UserMessages.EmptyReply;
            reply.IsStreaming = false;
            LogTurn(completion.Metrics);

            if (speech is not null)
            {
                status.State = AssistantState.Responding;
                reply.Note = await speech.FinishAsync();
            }

            status.SetIdle();
        }
        catch (OperationCanceledException)
        {
            reply.Note = UserMessages.ReplyCancelled;
            status.SetIdle();
        }
        catch (LanguageModelException exception)
        {
            logger.LogWarning(exception, "Chat turn failed: {Failure}", exception.Failure);
            var message = UserMessages.Failure(exception.Failure, conversation.ModelName);
            reply.Note = message;
            status.ShowError(message, operationFailed: true);
        }
        finally
        {
            reply.IsStreaming = false;
            confirmation.SpeakQuestionAsync = null;

            if (speech is not null)
            {
                await speech.DisposeAsync();
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        conversation.Reset();
        Messages.Clear();
    }

    private void AppendDelta(ChatMessageViewModel reply, string delta)
    {
        if (!reply.IsStreaming)
        {
            return;
        }

        reply.Text += delta;

        if (status.State == AssistantState.Thinking)
        {
            status.State = AssistantState.Responding;
        }
    }

    // Only metrics are logged: conversation text stays private.
    private void LogTurn(GenerationMetrics metrics) =>
        logger.LogInformation(
            "Chat turn completed in {TotalMs} ms ({Tokens} tokens, {TokensPerSecond:0.0} tok/s)",
            metrics.TotalDuration.TotalMilliseconds,
            metrics.GeneratedTokens,
            metrics.TokensPerSecond);
}
