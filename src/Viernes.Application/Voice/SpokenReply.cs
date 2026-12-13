using System.Threading.Channels;
using Viernes.Core.Abstractions;

namespace Viernes.Application.Voice;

/// <summary>
/// Speaks one reply while it is still being generated: text pieces become sentences, sentences become audio, audio is played.
/// Disposing it stops everything at once, which is how a reply is interrupted.
/// </summary>
public sealed class SpokenReply : IAsyncDisposable
{
    private readonly SentenceChunker chunker = new();
    private readonly Channel<string> sentences = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
    private readonly CancellationTokenSource stop;
    private readonly ISynthesisSession session;
    private readonly Task feedTask;
    private readonly Task playTask;

    internal SpokenReply(ISynthesisSession session, IAudioPlayback playback, string? outputDeviceId, CancellationToken cancellationToken)
    {
        this.session = session;
        stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        playTask = PlayAsync(playback, outputDeviceId, stop.Token);
        feedTask = FeedSynthesizerAsync(stop.Token);
    }

    /// <summary>Adds generated text. Calls must not overlap.</summary>
    public void Append(string delta)
    {
        foreach (var sentence in chunker.Append(delta))
        {
            sentences.Writer.TryWrite(sentence);
        }
    }

    /// <summary>Waits until the whole reply has been heard.</summary>
    /// <exception cref="Core.Voice.VoiceException">Synthesis or playback failed.</exception>
    public async Task CompleteAsync()
    {
        var rest = chunker.Flush();

        if (rest.Length > 0)
        {
            sentences.Writer.TryWrite(rest);
        }

        sentences.Writer.TryComplete();
        // The speaker is awaited first so its failure is reported instead of the cancellation it caused.
        await Task.WhenAll(playTask, feedTask).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        sentences.Writer.TryComplete();
        await stop.CancelAsync().ConfigureAwait(false);
        await session.DisposeAsync().ConfigureAwait(false);
        await IgnoreFailureAsync(feedTask).ConfigureAwait(false);
        await IgnoreFailureAsync(playTask).ConfigureAwait(false);
        stop.Dispose();
    }

    // If the speaker fails, synthesis is stopped too; otherwise it could wait forever for someone to read its audio.
    private async Task PlayAsync(IAudioPlayback playback, string? outputDeviceId, CancellationToken cancellationToken)
    {
        try
        {
            await playback.PlayAsync(session.ReadAudioAsync(cancellationToken), session.SampleRate, outputDeviceId, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await stop.CancelAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task FeedSynthesizerAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var sentence in sentences.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                await session.SpeakAsync(sentence, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            session.Complete();
        }
    }

    // After an interruption the tasks end with cancellation or a broken pipe; neither matters any more.
    private static async Task IgnoreFailureAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is OperationCanceledException or Core.Voice.VoiceException or IOException)
        {
        }
    }
}
