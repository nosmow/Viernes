using System.Text;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Speaker stub that records the audio it played; it can fail or hold each chunk to simulate a long reply.
/// </summary>
internal sealed class FakePlayback : IAudioPlayback
{
    public List<string> Played { get; } = [];

    public VoiceException? Failure { get; set; }

    public TimeSpan ChunkDuration { get; set; } = TimeSpan.Zero;

    public IReadOnlyList<AudioDeviceInfo> ListDevices() => [new AudioDeviceInfo("spk-1", "Altavoz de prueba", true)];

    public async Task PlayAsync(
        IAsyncEnumerable<ReadOnlyMemory<byte>> pcm,
        int sampleRate,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        await foreach (var chunk in pcm.WithCancellation(cancellationToken))
        {
            Played.Add(Encoding.UTF8.GetString(chunk.Span));
            await Task.Delay(ChunkDuration, cancellationToken);
        }
    }
}
