using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Synthesizer stub: each sentence becomes one audio chunk holding its UTF-8 bytes, so tests can check what was "said".
/// </summary>
internal sealed class FakeSynthesizer : ISpeechSynthesizer
{
    public List<FakeSession> Sessions { get; } = [];

    public VoiceFailure? Failure { get; set; }

    public VoiceFailure? CheckAvailability() => Failure;

    public int PrepareCount { get; private set; }

    public void Prepare() => PrepareCount++;

    public ISynthesisSession StartSession()
    {
        if (Failure is { } failure)
        {
            throw new VoiceException(failure, "Synthesizer unavailable.");
        }

        var session = new FakeSession();
        Sessions.Add(session);
        return session;
    }

    internal sealed class FakeSession : ISynthesisSession
    {
        private readonly Channel<ReadOnlyMemory<byte>> audio = Channel.CreateUnbounded<ReadOnlyMemory<byte>>();

        public int SampleRate => 22_050;

        public List<string> Sentences { get; } = [];

        public bool IsDisposed { get; private set; }

        public Task SpeakAsync(string sentence, CancellationToken cancellationToken)
        {
            Sentences.Add(sentence);
            audio.Writer.TryWrite(System.Text.Encoding.UTF8.GetBytes(sentence));
            return Task.CompletedTask;
        }

        public void Complete() => audio.Writer.TryComplete();

        public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAudioAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var chunk in audio.Reader.ReadAllAsync(cancellationToken))
            {
                yield return chunk;
            }
        }

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            audio.Writer.TryComplete();
            return ValueTask.CompletedTask;
        }
    }
}
