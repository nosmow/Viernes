using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Master volume of the default speaker through the Windows Core Audio API (no administrator rights).
/// </summary>
public sealed class CoreAudioVolumeControl : IVolumeControl
{
    private const float PercentScale = 100f;

    public VolumeState GetVolume() =>
        Use(volume => new VolumeState((int)Math.Round(volume.MasterVolumeLevelScalar * PercentScale), volume.Mute));

    public void SetVolume(int percent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(percent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, 100);
        Use(volume =>
        {
            volume.MasterVolumeLevelScalar = percent / PercentScale;
            return true;
        });
    }

    public void SetMuted(bool muted) => Use(volume =>
    {
        volume.Mute = muted;
        return true;
    });

    private static T Use<T>(Func<AudioEndpointVolume, T> action)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();

            if (!enumerator.TryGetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia, out var device))
            {
                throw new InvalidOperationException("There is no default speaker.");
            }

            using (device)
            {
                return action(device.AudioEndpointVolume);
            }
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException("The default speaker exposes no volume control.", exception);
        }
    }
}
