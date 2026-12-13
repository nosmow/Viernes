using System.Globalization;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Voice.Audio;
using Viernes.Infrastructure.Voice.Piper;

namespace Viernes.VoiceBenchmark;

/// <summary>
/// Synthesizes every phrase with Piper at two speaking paces and mixes in background noise at several levels.
/// Generated speech is cleaner than a real voice, so results are an upper bound; see docs/VOICE.md.
/// </summary>
internal static class ClipFactory
{
    private static readonly double[] Paces = [0.85, 1.15];
    private static readonly float[] NoiseLevels = [0f, 0.01f, 0.02f];
    private const int LeadingSilenceMilliseconds = 600;
    private const int TrailingSilenceMilliseconds = 1_200;
    private const int NoiseSeed = 20_261_213;

    public static async Task<List<Clip>> CreateAsync(PhraseSet phrases, UserDataPaths paths, CancellationToken cancellationToken)
    {
        var clips = new List<Clip>();

        foreach (var pace in Paces)
        {
            var options = new PiperOptions { LengthScale = pace };
            await using var synthesizer = new PiperSpeechSynthesizer(options, paths.PiperDirectory, paths.VoicesDirectory);

            foreach (var phrase in phrases.Wake)
            {
                var speech = await SynthesizeAsync(synthesizer, phrase.Text, cancellationToken);
                AddVariants(clips, phrase.Text, phrase.Command, pace, speech);
            }

            foreach (var text in phrases.Other)
            {
                AddVariants(clips, text, null, pace, await SynthesizeAsync(synthesizer, text, cancellationToken));
            }
        }

        return clips;
    }

    private static void AddVariants(List<Clip> clips, string text, string? command, double pace, float[] speech)
    {
        foreach (var noise in NoiseLevels)
        {
            var condition = string.Create(CultureInfo.InvariantCulture, $"ritmo {pace:0.00}, ruido {noise:0.00}");
            clips.Add(new Clip(text, command, condition, Pad(speech, noise, StableSeed(text))));
        }
    }

    private static float[] Pad(float[] speech, float noiseLevel, int phraseSeed)
    {
        var leading = AudioFormat.CaptureSampleRate * LeadingSilenceMilliseconds / 1000;
        var trailing = AudioFormat.CaptureSampleRate * TrailingSilenceMilliseconds / 1000;
        var samples = new float[leading + speech.Length + trailing];
        speech.CopyTo(samples, leading);
        var random = new Random(NoiseSeed ^ phraseSeed);

        for (var index = 0; index < samples.Length; index++)
        {
            // Uniform noise in [-a, a] has an RMS of a / sqrt(3); scale so the RMS equals the level.
            samples[index] += noiseLevel * MathF.Sqrt(3f) * ((float)random.NextDouble() * 2f - 1f);
        }

        return samples;
    }

    // string.GetHashCode changes between runs; the noise must be identical every time.
    private static int StableSeed(string text) => text.Aggregate(17, (hash, character) => unchecked((hash * 31) + character));

    private static async Task<float[]> SynthesizeAsync(ISpeechSynthesizer synthesizer, string text, CancellationToken cancellationToken)
    {
        await using var session = synthesizer.StartSession();
        await session.SpeakAsync(text, cancellationToken);
        session.Complete();
        using var pcm = new MemoryStream();

        await foreach (var chunk in session.ReadAudioAsync(cancellationToken))
        {
            pcm.Write(chunk.Span);
        }

        return SpeechAudio.ToCaptureSamples(pcm.ToArray(), session.SampleRate);
    }
}
