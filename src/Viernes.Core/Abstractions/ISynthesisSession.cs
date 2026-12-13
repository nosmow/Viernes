using Viernes.Core.Voice;

namespace Viernes.Core.Abstractions;

/// <summary>
/// One spoken reply. Disposing it stops synthesis at once.
/// </summary>
public interface ISynthesisSession : IAsyncDisposable
{
    int SampleRate { get; }

    /// <exception cref="VoiceException">The engine stopped unexpectedly.</exception>
    Task SpeakAsync(string sentence, CancellationToken cancellationToken);

    /// <summary>Signals that no more sentences will follow, so the audio stream can end.</summary>
    void Complete();

    /// <summary>Mono 16-bit PCM, available while sentences are still being added.</summary>
    IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAudioAsync(CancellationToken cancellationToken);
}
