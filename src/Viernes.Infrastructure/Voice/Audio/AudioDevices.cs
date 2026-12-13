using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Audio;

/// <summary>
/// Lists active Windows audio endpoints and resolves the one chosen in settings, falling back to the default.
/// </summary>
internal static class AudioDevices
{
    public static IReadOnlyList<AudioDeviceInfo> List(DataFlow flow)
    {
        using var enumerator = new MMDeviceEnumerator();
        var defaultId = GetDefaultId(enumerator, flow);
        var devices = new List<AudioDeviceInfo>();

        foreach (var device in enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active))
        {
            using (device)
            {
                devices.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, device.ID == defaultId, IsMuted(device)));
            }
        }

        return devices;
    }

    /// <summary>Returns the requested device when it is still connected, otherwise the default one, or null if there is none.</summary>
    public static MMDevice? Resolve(MMDeviceEnumerator enumerator, DataFlow flow, string? deviceId)
    {
        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            try
            {
                var device = enumerator.GetDevice(deviceId);

                if (device.State == DeviceState.Active)
                {
                    return device;
                }

                device.Dispose();
            }
            catch (COMException)
            {
                // The saved device no longer exists; the default is used instead.
            }
        }

        return enumerator.TryGetDefaultAudioEndpoint(flow, Role.Multimedia, out var fallback) ? fallback : null;
    }

    private static bool IsMuted(MMDevice device)
    {
        try
        {
            return device.AudioEndpointVolume.Mute;
        }
        catch (COMException)
        {
            // Some endpoints expose no volume control; they cannot be muted from Windows either.
            return false;
        }
    }

    private static string? GetDefaultId(MMDeviceEnumerator enumerator, DataFlow flow)
    {
        if (!enumerator.TryGetDefaultAudioEndpoint(flow, Role.Multimedia, out var device))
        {
            return null;
        }

        using (device)
        {
            return device.ID;
        }
    }
}
