using Viernes.Application.Voice;
using Viernes.Core.Voice;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Voice;

public sealed class UtteranceSegmenterTests
{
    private static readonly VoiceOptions Options = new() { EndSilenceMilliseconds = 600, MinSpeechMilliseconds = 250, MaxUtteranceSeconds = 3 };

    [Fact]
    public void Feed_SpeechFollowedBySilence_ReturnsOneUtteranceWithPreRoll()
    {
        var segmenter = new UtteranceSegmenter(Options);

        Assert.Empty(segmenter.Feed(FakeAudioCapture.Tone(1_000, 0f)));
        Assert.Empty(segmenter.Feed(FakeAudioCapture.Tone(900, 0.2f)));
        var utterances = segmenter.Feed(FakeAudioCapture.Tone(700, 0f));

        var utterance = Assert.Single(utterances);
        var seconds = (double)utterance.Length / AudioFormat.CaptureSampleRate;
        // 300 ms pre-roll + 900 ms speech + 600 ms closing silence.
        Assert.InRange(seconds, 1.7, 1.9);
        Assert.False(segmenter.IsInUtterance);
    }

    [Fact]
    public void Feed_ShortClick_IsDiscarded()
    {
        var segmenter = new UtteranceSegmenter(Options);

        segmenter.Feed(FakeAudioCapture.Tone(90, 0.3f));
        var utterances = segmenter.Feed(FakeAudioCapture.Tone(800, 0f));

        Assert.Empty(utterances);
    }

    [Fact]
    public void Feed_EndlessSpeech_IsCutAtMaximumLength()
    {
        var segmenter = new UtteranceSegmenter(Options);
        segmenter.Feed(FakeAudioCapture.Tone(1_000, 0f));
        var utterances = new List<float[]>();

        // Speech has short pauses (shorter than the end silence), which keep the noise floor at the room's level.
        for (var word = 0; word < 12; word++)
        {
            utterances.AddRange(segmenter.Feed(FakeAudioCapture.Tone(240, 0.2f)));
            utterances.AddRange(segmenter.Feed(FakeAudioCapture.Tone(60, 0f)));
        }

        var utterance = utterances[0];
        Assert.Equal(3 * AudioFormat.CaptureSampleRate, utterance.Length);
    }

    [Fact]
    public void Feed_SteadyBackgroundNoise_RaisesTheThreshold()
    {
        var detector = new EnergyVoiceActivityDetector(minSpeechLevel: 0.01, noiseFactor: 3);
        var hum = FakeAudioCapture.Tone(30, 0.009f);

        for (var frame = 0; frame < 200; frame++)
        {
            detector.IsSpeech(hum);
        }

        Assert.True(detector.Threshold > 0.02);
        Assert.False(detector.IsSpeech(FakeAudioCapture.Tone(30, 0.02f)));
        Assert.True(detector.IsSpeech(FakeAudioCapture.Tone(30, 0.2f)));
    }

    [Fact]
    public void Feed_LoudSteadyNoiseFromTheStart_StillCutsTheUtterance()
    {
        // Noise louder than MinSpeechLevel used to be taken for endless speech, so no phrase was ever completed.
        var segmenter = new UtteranceSegmenter(new VoiceOptions());
        var random = new Random(7);
        float[] Noisy(float[] samples) => [.. samples.Select(sample => sample + 0.02f * MathF.Sqrt(3f) * ((float)random.NextDouble() * 2f - 1f))];

        var utterances = new List<float[]>();
        utterances.AddRange(segmenter.Feed(Noisy(FakeAudioCapture.Tone(3000, 0f))));
        utterances.AddRange(segmenter.Feed(Noisy(FakeAudioCapture.Tone(1000, 0.2f))));
        utterances.AddRange(segmenter.Feed(Noisy(FakeAudioCapture.Tone(1500, 0f))));

        var utterance = Assert.Single(utterances);
        Assert.InRange(utterance.Length, AudioFormat.CaptureSampleRate, 3 * AudioFormat.CaptureSampleRate);
        Assert.False(segmenter.IsInUtterance);
    }

    [Fact]
    public void Reset_DropsPartialUtterance()
    {
        var segmenter = new UtteranceSegmenter(Options);
        segmenter.Feed(FakeAudioCapture.Tone(500, 0.2f));

        segmenter.Reset();

        Assert.False(segmenter.IsInUtterance);
        Assert.Empty(segmenter.Feed(FakeAudioCapture.Tone(700, 0f)));
    }

    [Fact]
    public void VoiceOptions_OutOfRangeValues_AreReported()
    {
        var options = new VoiceOptions { EndSilenceMilliseconds = 10, NoiseFactor = 0.5 };

        Assert.Equal(2, options.Validate().Count);
        Assert.Empty(new VoiceOptions().Validate());
    }
}
