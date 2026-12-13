using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Audio;

/// <summary>
/// Plays synthesized speech through WASAPI, converted to the speaker's own format. Cancelling stops the sound at once.
/// </summary>
public sealed class NAudioPlayback : IAudioPlayback
{
    private const int LatencyMilliseconds = 60;
    private static readonly TimeSpan DrainPollInterval = TimeSpan.FromMilliseconds(20);
    private static readonly TimeSpan MaxBufferedSpeech = TimeSpan.FromMinutes(10);

    public IReadOnlyList<AudioDeviceInfo> ListDevices() => AudioDevices.List(DataFlow.Render);

    public async Task PlayAsync(
        IAsyncEnumerable<ReadOnlyMemory<byte>> pcm,
        int sampleRate,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pcm);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        using var enumerator = new MMDeviceEnumerator();
        using var device = AudioDevices.Resolve(enumerator, DataFlow.Render, deviceId)
            ?? throw new VoiceException(VoiceFailure.OutputUnavailable, "No speaker or headphones are connected.");
        var buffer = new BufferedWaveProvider(new WaveFormat(sampleRate, 16, 1), MaxBufferedSpeech) { ReadFully = true };
        await using var player = Open(device, buffer);

        try
        {
            await foreach (var chunk in pcm.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                buffer.AddSamples(chunk.Span);
            }

            while (buffer.BufferedBytes > 0)
            {
                await Task.Delay(DrainPollInterval, cancellationToken).ConfigureAwait(false);
            }

            // Let the last samples already handed to the device be heard.
            await Task.Delay(LatencyMilliseconds, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            buffer.ClearBuffer();
            player.Stop();
        }
    }

    private static WasapiPlayer Open(MMDevice device, BufferedWaveProvider buffer)
    {
        WasapiPlayer? player = null;

        try
        {
            player = new WasapiPlayerBuilder().WithDevice(device).WithSharedMode().WithLatency(LatencyMilliseconds).Build();
            player.Init(ToDeviceFormat(buffer, player.DeviceMixFormat).ToWaveProvider());
            player.Play();
            return player;
        }
        catch (COMException exception)
        {
            player?.Dispose();
            throw new VoiceException(VoiceFailure.OutputUnavailable, "The speaker could not be opened.", exception);
        }
    }

    // Shared mode mixes at the device rate; mono speech is resampled once and copied to every channel.
    private static ISampleProvider ToDeviceFormat(BufferedWaveProvider buffer, WaveFormat mixFormat)
    {
        ISampleProvider speech = buffer.ToSampleProvider();

        if (speech.WaveFormat.SampleRate != mixFormat.SampleRate)
        {
            speech = new WdlResamplingSampleProvider(speech, mixFormat.SampleRate);
        }

        return mixFormat.Channels == 1 ? speech : new MultiplexingSampleProvider([speech], mixFormat.Channels);
    }
}
