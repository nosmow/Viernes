using Viernes.Core.Voice;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Text to speech. A session accepts sentences while the reply is still being generated and streams audio back.
/// </summary>
public interface ISpeechSynthesizer
{
    /// <summary>Returns the reason the synthesizer cannot work, or null when it is ready.</summary>
    VoiceFailure? CheckAvailability();

    /// <summary>Starts loading the voice in the background so the first reply speaks sooner. Never throws.</summary>
    void Prepare();

    /// <exception cref="VoiceException">The engine or the voice is missing.</exception>
    ISynthesisSession StartSession();
}
