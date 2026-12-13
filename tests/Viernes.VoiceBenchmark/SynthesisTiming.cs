using System.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.Voice.Piper;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Time from sending a sentence to Piper until its first audio arrives, with a cold process and with the warm standby.
/// </summary>
internal static class SynthesisTiming
{
    private const string Sentence = "Claro, ahora mismo te ayudo con eso.";
    private static readonly TimeSpan StandbyWarmUp = TimeSpan.FromSeconds(2);

    public static async Task<(TimeSpan Cold, TimeSpan Warm)> MeasureAsync(PiperSpeechSynthesizer synthesizer, CancellationToken cancellationToken)
    {
        var cold = await TimeFirstAudioAsync(synthesizer, cancellationToken);
        synthesizer.Prepare();
        await Task.Delay(StandbyWarmUp, cancellationToken);
        var warm = await TimeFirstAudioAsync(synthesizer, cancellationToken);
        return (cold, warm);
    }

    private static async Task<TimeSpan> TimeFirstAudioAsync(ISpeechSynthesizer synthesizer, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        await using var session = synthesizer.StartSession();
        await session.SpeakAsync(Sentence, cancellationToken);
        await using var audio = session.ReadAudioAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        await audio.MoveNextAsync();
        return stopwatch.Elapsed;
    }
}
