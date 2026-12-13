using System.Runtime.InteropServices;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Audio;

/// <summary>
/// Turns audio in the microphone's native format (any rate, channel count and sample type) into mono 16 kHz floats.
/// </summary>
internal sealed class CaptureConverter
{
    private const int FramesPerRead = 1_024;
    private static readonly TimeSpan BufferDuration = TimeSpan.FromSeconds(5);

    private readonly BufferedWaveProvider input;
    private readonly ISampleProvider inputSamples;
    private readonly BufferedWaveProvider mono;
    private readonly ISampleProvider resampled;
    private readonly int channels;
    private readonly float[] interleaved;
    private readonly float[] monoFrames = new float[FramesPerRead];
    private readonly float[] output = new float[FramesPerRead];

    public CaptureConverter(WaveFormat sourceFormat)
    {
        ArgumentNullException.ThrowIfNull(sourceFormat);
        channels = sourceFormat.Channels;
        interleaved = new float[FramesPerRead * channels];
        input = CreateBuffer(sourceFormat);
        inputSamples = input.ToSampleProvider();
        mono = CreateBuffer(WaveFormat.CreateIeeeFloatWaveFormat(sourceFormat.SampleRate, 1));
        resampled = new WdlResamplingSampleProvider(mono.ToSampleProvider(), AudioFormat.CaptureSampleRate);
    }

    public float[] Convert(ReadOnlySpan<byte> data)
    {
        input.AddSamples(data);
        int read;

        while ((read = inputSamples.Read(interleaved)) > 0)
        {
            var frames = read / channels;
            DownmixToMono(frames);
            mono.AddSamples(MemoryMarshal.AsBytes(monoFrames.AsSpan(0, frames)));
        }

        var samples = new List<float>();

        while ((read = resampled.Read(output)) > 0)
        {
            samples.AddRange(output.AsSpan(0, read));
        }

        return samples.ToArray();
    }

    private void DownmixToMono(int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            float sum = 0;

            for (var channel = 0; channel < channels; channel++)
            {
                sum += interleaved[(frame * channels) + channel];
            }

            monoFrames[frame] = sum / channels;
        }
    }

    // Reads return only what has arrived, so the pipeline never invents silence.
    private static BufferedWaveProvider CreateBuffer(WaveFormat format) =>
        new(format, BufferDuration) { ReadFully = false, DiscardOnBufferOverflow = true };
}
