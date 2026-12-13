using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Application.Voice;

/// <summary>
/// Starts spoken replies with the configured synthesizer and speaker.
/// </summary>
public sealed class SpeechResponder
{
    private readonly ISpeechSynthesizer synthesizer;
    private readonly IAudioPlayback playback;

    public SpeechResponder(ISpeechSynthesizer synthesizer, IAudioPlayback playback, VoiceOptions options)
    {
        this.synthesizer = synthesizer ?? throw new ArgumentNullException(nameof(synthesizer));
        this.playback = playback ?? throw new ArgumentNullException(nameof(playback));
        ArgumentNullException.ThrowIfNull(options);
        OutputDeviceId = options.OutputDeviceId;
    }

    /// <summary>Speaker used by the next reply; null is the Windows default.</summary>
    public string? OutputDeviceId { get; set; }

    public VoiceFailure? CheckAvailability() => synthesizer.CheckAvailability();

    /// <exception cref="VoiceException">The synthesizer cannot start.</exception>
    public SpokenReply Start(CancellationToken cancellationToken) =>
        new(synthesizer.StartSession(), playback, OutputDeviceId, cancellationToken);
}
