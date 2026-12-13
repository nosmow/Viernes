using Viernes.Application.Tools;
using Viernes.Core.Automation;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class WifiAndSystemToolsTests
{
    private readonly ToolTestKit kit = new();

    [Fact]
    public async Task GetWifiStatus_GivesFactsToTheModel()
    {
        var outcome = await kit.RunAsync("get_wifi_status");

        Assert.Equal(ToolReplyMode.ModelSummarizes, outcome.ReplyMode);
        Assert.Equal("Wi-Fi: activado, conectado a la red «Casa», con acceso a Internet. Señal: 4 de 5.", outcome.Result.Message);
    }

    [Fact]
    public async Task SetWifiOff_AsksFirst()
    {
        await kit.RunAsync("set_wifi", new { enabled = false });

        Assert.Equal(ToolMessages.WifiOffQuestion, kit.Confirmation.Requests.Single().Question);
        Assert.Equal([false], kit.Network.Changes);
    }

    [Fact]
    public async Task SetWifiOn_DoesNotAsk()
    {
        kit.Network.Status = kit.Network.Status with { IsOn = false };

        var outcome = await kit.RunAsync("set_wifi", new { enabled = true });

        Assert.Empty(kit.Confirmation.Requests);
        Assert.Equal(ToolMessages.WifiChanged(true), outcome.Result.Message);
    }

    [Fact]
    public async Task SetWifi_AlreadyInState_DoesNothing()
    {
        var outcome = await kit.RunAsync("set_wifi", new { enabled = true });

        Assert.Equal(ToolMessages.WifiAlready(true), outcome.Result.Message);
        Assert.Empty(kit.Network.Changes);
    }

    [Fact]
    public async Task SetWifi_WhenWindowsDenies_OpensSettings()
    {
        kit.Network.ChangeResult = WifiChangeOutcome.AccessDenied;

        var outcome = await kit.RunAsync("set_wifi", new { enabled = false });

        Assert.Equal(ToolMessages.WifiAccessDenied, outcome.Result.Message);
        Assert.Equal(1, kit.Network.SettingsOpened);
    }

    [Fact]
    public async Task SetWifi_WithoutAdapter_SaysSo()
    {
        kit.Network.Status = new WifiStatus(false, false, null, false, null);

        var outcome = await kit.RunAsync("set_wifi", new { enabled = true });

        Assert.Equal(ToolMessages.WifiNoAdapter, outcome.Result.Message);
    }

    [Fact]
    public async Task GetSystemInfo_DescribesFiguresInSpanish()
    {
        var outcome = await kit.RunAsync("get_system_info");

        Assert.Equal(ToolReplyMode.ModelSummarizes, outcome.ReplyMode);
        Assert.Contains("uso actual 12 %", outcome.Result.Message, StringComparison.Ordinal);
        Assert.Contains("6,0 GB libres de 16,0 GB", outcome.Result.Message, StringComparison.Ordinal);
        Assert.Contains("Batería: 80 %, cargando", outcome.Result.Message, StringComparison.Ordinal);
        Assert.Contains("hace 2 h 5 min", outcome.Result.Message, StringComparison.Ordinal);
    }
}
