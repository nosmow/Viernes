using Viernes.Core.Voice;

namespace Viernes.Application.Voice;

/// <summary>
/// Cuts the continuous microphone stream into utterances: speech surrounded by silence.
/// A short pre-roll keeps the first syllable that preceded the detection.
/// </summary>
public sealed class UtteranceSegmenter
{
    public const int FrameMilliseconds = 30;
    private const int PreRollMilliseconds = 300;
    private const int FrameSize = AudioFormat.CaptureSampleRate * FrameMilliseconds / 1000;

    private readonly EnergyVoiceActivityDetector detector;
    private readonly int minSpeechFrames;
    private readonly int endSilenceFrames;
    private readonly int maxFrames;
    private readonly Queue<float[]> preRoll = new();
    private readonly List<float[]> utterance = [];
    private readonly float[] pending = new float[FrameSize];
    private int pendingCount;
    private int speechFrames;
    private int silenceFrames;

    public UtteranceSegmenter(VoiceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        detector = new EnergyVoiceActivityDetector(options.MinSpeechLevel, options.NoiseFactor);
        minSpeechFrames = ToFrames(options.MinSpeechMilliseconds);
        endSilenceFrames = ToFrames(options.EndSilenceMilliseconds);
        maxFrames = ToFrames(options.MaxUtteranceSeconds * 1000);
    }

    public bool IsInUtterance => utterance.Count > 0;

    /// <summary>Adds microphone samples and returns the utterances completed by them, usually none.</summary>
    public IReadOnlyList<float[]> Feed(ReadOnlySpan<float> samples)
    {
        List<float[]>? completed = null;

        while (!samples.IsEmpty)
        {
            var take = Math.Min(FrameSize - pendingCount, samples.Length);
            samples[..take].CopyTo(pending.AsSpan(pendingCount));
            pendingCount += take;
            samples = samples[take..];

            if (pendingCount == FrameSize)
            {
                pendingCount = 0;

                if (ProcessFrame(pending.ToArray()) is { } finished)
                {
                    (completed ??= []).Add(finished);
                }
            }
        }

        return completed ?? (IReadOnlyList<float[]>)[];
    }

    /// <summary>Drops any partial utterance, e.g. while the assistant is speaking.</summary>
    public void Reset()
    {
        preRoll.Clear();
        utterance.Clear();
        pendingCount = 0;
        speechFrames = 0;
        silenceFrames = 0;
    }

    private float[]? ProcessFrame(float[] frame)
    {
        var isSpeech = detector.IsSpeech(frame);

        if (!IsInUtterance)
        {
            if (isSpeech)
            {
                utterance.AddRange(preRoll);
                preRoll.Clear();
                utterance.Add(frame);
                speechFrames = 1;
                silenceFrames = 0;
            }
            else
            {
                RememberForPreRoll(frame);
            }

            return null;
        }

        utterance.Add(frame);
        speechFrames += isSpeech ? 1 : 0;
        silenceFrames = isSpeech ? 0 : silenceFrames + 1;

        if (silenceFrames < endSilenceFrames && utterance.Count < maxFrames)
        {
            return null;
        }

        var result = speechFrames >= minSpeechFrames ? Concatenate(utterance) : null;
        Reset();
        return result;
    }

    private void RememberForPreRoll(float[] frame)
    {
        preRoll.Enqueue(frame);

        if (preRoll.Count > ToFrames(PreRollMilliseconds))
        {
            preRoll.Dequeue();
        }
    }

    private static float[] Concatenate(List<float[]> frames)
    {
        var result = new float[frames.Count * FrameSize];

        for (var index = 0; index < frames.Count; index++)
        {
            frames[index].CopyTo(result, index * FrameSize);
        }

        return result;
    }

    private static int ToFrames(int milliseconds) => Math.Max(1, milliseconds / FrameMilliseconds);
}
