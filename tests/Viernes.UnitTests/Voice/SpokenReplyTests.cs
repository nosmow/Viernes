using System.Diagnostics;
using Viernes.Application.Voice;
using Viernes.Core.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Voice;

public sealed class SpokenReplyTests
{
    [Fact]
    public async Task CompleteAsync_SpeaksEverySentenceInOrder()
    {
        var synthesizer = new FakeSynthesizer();
        var playback = new FakePlayback();
        var responder = new SpeechResponder(synthesizer, playback, new VoiceOptions());

        await using (var reply = responder.Start(TestContext.Current.CancellationToken))
        {
            foreach (var delta in new[] { "Claro, con gusto te ayudo. ", "Son las tres ", "de la tarde" })
            {
                reply.Append(delta);
            }

            await reply.CompleteAsync();
        }

        Assert.Equal(["Claro, con gusto te ayudo.", "Son las tres de la tarde"], playback.Played);
        Assert.True(synthesizer.Sessions[0].IsDisposed);
    }

    [Fact]
    public async Task DisposeAsync_InterruptsLongReplyQuickly()
    {
        var playback = new FakePlayback { ChunkDuration = TimeSpan.FromSeconds(30) };
        var responder = new SpeechResponder(new FakeSynthesizer(), playback, new VoiceOptions());
        var reply = responder.Start(TestContext.Current.CancellationToken);
        reply.Append("Esta es una respuesta muy larga que nunca termina. ");
        var completion = reply.CompleteAsync();
        await Task.Delay(50, TestContext.Current.CancellationToken);

        var stopwatch = Stopwatch.StartNew();
        await reply.DisposeAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => completion);

        Assert.True(stopwatch.ElapsedMilliseconds < 300, $"Interruption took {stopwatch.ElapsedMilliseconds} ms.");
    }

    [Fact]
    public async Task CompleteAsync_WhenSpeakerFails_ReportsTheFailure()
    {
        var playback = new FakePlayback { Failure = new VoiceException(VoiceFailure.OutputUnavailable, "no speaker") };
        var responder = new SpeechResponder(new FakeSynthesizer(), playback, new VoiceOptions());
        await using var reply = responder.Start(TestContext.Current.CancellationToken);
        reply.Append("Hola, ¿qué tal estás hoy? ");

        var exception = await Assert.ThrowsAsync<VoiceException>(reply.CompleteAsync);

        Assert.Equal(VoiceFailure.OutputUnavailable, exception.Failure);
    }

    [Fact]
    public void Start_WhenVoiceIsMissing_Throws()
    {
        var synthesizer = new FakeSynthesizer { Failure = VoiceFailure.VoiceModelMissing };
        var responder = new SpeechResponder(synthesizer, new FakePlayback(), new VoiceOptions());

        Assert.Equal(VoiceFailure.VoiceModelMissing, responder.CheckAvailability());
        Assert.Throws<VoiceException>(() => responder.Start(TestContext.Current.CancellationToken));
    }
}
