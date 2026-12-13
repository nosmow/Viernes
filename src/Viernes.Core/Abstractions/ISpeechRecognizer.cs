using Viernes.Core.Voice;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Speech to text for one complete utterance.
/// </summary>
public interface ISpeechRecognizer
{
    /// <summary>Returns the reason the recognizer cannot work, or null when it is ready.</summary>
    VoiceFailure? CheckAvailability();

    /// <summary>Loads the model ahead of time so the first command is not delayed.</summary>
    /// <exception cref="VoiceException">The model is missing or cannot be loaded.</exception>
    Task PrepareAsync(CancellationToken cancellationToken);

    /// <summary>Frees the model's memory (RAM and GPU); the next call loads it again.</summary>
    Task ReleaseAsync();

    /// <param name="samples">Mono samples at <see cref="AudioFormat.CaptureSampleRate"/>.</param>
    /// <exception cref="VoiceException">The model is missing or recognition failed.</exception>
    Task<Transcription> TranscribeAsync(float[] samples, CancellationToken cancellationToken);
}
