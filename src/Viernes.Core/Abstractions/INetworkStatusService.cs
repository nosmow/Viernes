using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Reads the Wi-Fi state and switches the Wi-Fi radio, without administrator rights.
/// </summary>
public interface INetworkStatusService
{
    Task<WifiStatus> GetWifiStatusAsync(CancellationToken cancellationToken);

    Task<WifiChangeOutcome> SetWifiEnabledAsync(bool enabled, CancellationToken cancellationToken);

    /// <summary>Opens the Wi-Fi page of Windows Settings, for when apps may not control the radio.</summary>
    void OpenWifiSettings();
}
