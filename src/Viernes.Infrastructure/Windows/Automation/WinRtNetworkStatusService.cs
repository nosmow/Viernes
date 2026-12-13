using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Wi-Fi state and radio switch through the Windows Runtime (Windows.Devices.Radios), without netsh or administrator rights.
/// Windows may refuse radio control through the privacy setting "Let apps control device radios".
/// </summary>
public sealed class WinRtNetworkStatusService : INetworkStatusService
{
    private const string WifiSettingsUri = "ms-settings:network-wifi";

    public async Task<WifiStatus> GetWifiStatusAsync(CancellationToken cancellationToken)
    {
        var radio = await FindWifiRadioAsync(cancellationToken).ConfigureAwait(false);

        if (radio is null)
        {
            return new WifiStatus(HasAdapter: false, IsOn: false, NetworkName: null, HasInternet: false, SignalBars: null);
        }

        if (radio.State != RadioState.On)
        {
            return new WifiStatus(HasAdapter: true, IsOn: false, NetworkName: null, HasInternet: false, SignalBars: null);
        }

        return Guard(() =>
        {
            var profile = NetworkInformation.GetConnectionProfiles()
                .FirstOrDefault(candidate => candidate.IsWlanConnectionProfile
                    && candidate.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None);

            if (profile is null)
            {
                return new WifiStatus(HasAdapter: true, IsOn: true, NetworkName: null, HasInternet: false, SignalBars: null);
            }

            // Windows 11 hides the network name from apps without location access; it is then reported as unknown.
            var name = profile.WlanConnectionProfileDetails.GetConnectedSsid();
            var internet = profile.GetNetworkConnectivityLevel() == NetworkConnectivityLevel.InternetAccess;
            return new WifiStatus(true, true, string.IsNullOrWhiteSpace(name) ? null : name, internet, profile.GetSignalBars());
        });
    }

    public async Task<WifiChangeOutcome> SetWifiEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        var access = await Radio.RequestAccessAsync().AsTask(cancellationToken).ConfigureAwait(false);

        if (access != RadioAccessStatus.Allowed)
        {
            return WifiChangeOutcome.AccessDenied;
        }

        var radio = await FindWifiRadioAsync(cancellationToken).ConfigureAwait(false);

        if (radio is null)
        {
            return WifiChangeOutcome.NoAdapter;
        }

        if (radio.State == RadioState.Disabled)
        {
            return WifiChangeOutcome.Unavailable;
        }

        var result = await radio.SetStateAsync(enabled ? RadioState.On : RadioState.Off).AsTask(cancellationToken).ConfigureAwait(false);

        return result switch
        {
            RadioAccessStatus.Allowed => WifiChangeOutcome.Changed,
            RadioAccessStatus.DeniedByUser or RadioAccessStatus.DeniedBySystem => WifiChangeOutcome.AccessDenied,
            _ => WifiChangeOutcome.Unavailable,
        };
    }

    public void OpenWifiSettings()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(WifiSettingsUri) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Windows could not open the Wi-Fi settings: {exception.Message}", exception);
        }
    }

    private static async Task<Radio?> FindWifiRadioAsync(CancellationToken cancellationToken)
    {
        try
        {
            var radios = await Radio.GetRadiosAsync().AsTask(cancellationToken).ConfigureAwait(false);
            return radios.FirstOrDefault(radio => radio.Kind == RadioKind.WiFi);
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException("Windows could not list the radios.", exception);
        }
    }

    private static T Guard<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (COMException exception)
        {
            throw new InvalidOperationException("Windows could not read the network state.", exception);
        }
    }
}
