using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Simulated Wi-Fi radio whose switch can be allowed or denied.</summary>
internal sealed class FakeNetworkStatus : INetworkStatusService
{
    public WifiStatus Status { get; set; } = new(true, true, "Casa", true, 4);

    public WifiChangeOutcome ChangeResult { get; set; } = WifiChangeOutcome.Changed;

    public List<bool> Changes { get; } = [];

    public int SettingsOpened { get; private set; }

    public Task<WifiStatus> GetWifiStatusAsync(CancellationToken cancellationToken) => Task.FromResult(Status);

    public Task<WifiChangeOutcome> SetWifiEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        Changes.Add(enabled);
        return Task.FromResult(ChangeResult);
    }

    public void OpenWifiSettings() => SettingsOpened++;
}
