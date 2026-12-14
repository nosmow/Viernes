using Viernes.Application.Assistant;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Application.Voice;

/// <summary>
/// Listens to the microphone and raises <see cref="CommandRecognized"/> when someone says the wake word followed by a command.
/// Saying only the wake word opens a short window in which the next utterance is taken as the command.
/// </summary>
public sealed class VoiceListener
{
    private readonly IAudioCapture capture;
    private readonly ISpeechRecognizer recognizer;
    private readonly VoiceOptions options;
    private readonly WakeWordMatcher matcher;
    private readonly TimeProvider timeProvider;
    private DateTimeOffset? awaitingCommandUntil;
    private volatile bool isPaused;
    private volatile bool commandWindowRequested;
    private bool isHearingVoice;

    public VoiceListener(
        IAudioCapture capture,
        ISpeechRecognizer recognizer,
        VoiceOptions options,
        AssistantOptions assistant,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(assistant);
        this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        this.recognizer = recognizer ?? throw new ArgumentNullException(nameof(recognizer));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        matcher = new WakeWordMatcher(assistant.EffectiveWakeWords);
        InputDeviceId = options.InputDeviceId;
    }

    /// <summary>Microphone used the next time listening starts; null is the Windows default.</summary>
    public string? InputDeviceId { get; set; }

    /// <summary>Raised with the command text, on the listening thread.</summary>
    public event EventHandler<string>? CommandRecognized;

    /// <summary>Raised when the wake word was heard alone (true) and when that window ends (false).</summary>
    public event EventHandler<bool>? AwaitingCommandChanged;

    public event EventHandler<UtteranceHeard>? UtteranceHeard;

    /// <summary>
    /// Raised on the listening thread when the microphone starts picking up speech (true) and when that speech ends,
    /// listening pauses or stops (false).
    /// </summary>
    public event EventHandler<bool>? HearingVoiceChanged;

    /// <summary>While paused (e.g. the assistant is speaking) audio is discarded, so its own voice is never transcribed.</summary>
    public bool IsPaused
    {
        get => isPaused;
        set => isPaused = value;
    }

    /// <summary>
    /// Takes the next utterance as a command without the wake word, as if the wake word had just been said.
    /// Used to hear the answer to a question the assistant asked. Safe to call from any thread.
    /// </summary>
    public void OpenCommandWindow() => commandWindowRequested = true;

    /// <summary>Listens until cancelled.</summary>
    /// <exception cref="VoiceException">The microphone or the recognizer failed.</exception>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var segmenter = new UtteranceSegmenter(options);

        try
        {
            await foreach (var samples in capture.CaptureAsync(InputDeviceId, cancellationToken).ConfigureAwait(false))
            {
                if (isPaused)
                {
                    segmenter.Reset();
                    SetHearingVoice(false);
                    SetAwaiting(null);
                    continue;
                }

                if (commandWindowRequested)
                {
                    commandWindowRequested = false;
                    SetAwaiting(timeProvider.GetUtcNow().AddSeconds(options.CommandTimeoutSeconds));
                }

                ExpireCommandWindow();

                var utterances = segmenter.Feed(samples);
                SetHearingVoice(segmenter.IsInUtterance);

                foreach (var utterance in utterances)
                {
                    await HandleUtteranceAsync(utterance, cancellationToken).ConfigureAwait(false);
                }
            }
        }
        finally
        {
            SetHearingVoice(false);
        }
    }

    private void SetHearingVoice(bool value)
    {
        if (isHearingVoice != value)
        {
            isHearingVoice = value;
            HearingVoiceChanged?.Invoke(this, value);
        }
    }

    private async Task HandleUtteranceAsync(float[] utterance, CancellationToken cancellationToken)
    {
        var transcription = await recognizer.TranscribeAsync(utterance, cancellationToken).ConfigureAwait(false);
        var match = transcription.HasText ? matcher.Match(transcription.Text) : WakeWordMatch.None;
        var duration = TimeSpan.FromSeconds((double)utterance.Length / AudioFormat.CaptureSampleRate);
        UtteranceHeard?.Invoke(this, new UtteranceHeard(duration, transcription, match));

        if (isPaused)
        {
            return;
        }

        if (match.HasCommand)
        {
            Dispatch(match.Command);
        }
        else if (match.Detected)
        {
            SetAwaiting(timeProvider.GetUtcNow().AddSeconds(options.CommandTimeoutSeconds));
        }
        else if (awaitingCommandUntil is not null && transcription.HasText)
        {
            Dispatch(transcription.Text.Trim());
        }
    }

    private void Dispatch(string command)
    {
        SetAwaiting(null);
        CommandRecognized?.Invoke(this, command);
    }

    private void ExpireCommandWindow()
    {
        if (awaitingCommandUntil is { } until && timeProvider.GetUtcNow() >= until)
        {
            SetAwaiting(null);
        }
    }

    private void SetAwaiting(DateTimeOffset? until)
    {
        var changed = (awaitingCommandUntil is null) != (until is null);
        awaitingCommandUntil = until;

        if (changed)
        {
            AwaitingCommandChanged?.Invoke(this, until is not null);
        }
    }
}
