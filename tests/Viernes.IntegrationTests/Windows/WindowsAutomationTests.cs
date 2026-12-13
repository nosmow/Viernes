using Viernes.Infrastructure.Windows.Automation;

namespace Viernes.IntegrationTests.Windows;

/// <summary>
/// Real Windows APIs, read-only or restoring what they change. Wi-Fi is never switched: it could cut this machine off.
/// </summary>
public sealed class WindowsAutomationTests
{
    [Fact]
    public void Volume_CanBeReadAndRestored()
    {
        var volume = new CoreAudioVolumeControl();
        VolumeOrSkip(volume, out var original);

        try
        {
            var other = original.Percent >= 50 ? original.Percent - 1 : original.Percent + 1;
            volume.SetVolume(other);
            Assert.Equal(other, volume.GetVolume().Percent);
        }
        finally
        {
            volume.SetVolume(original.Percent);
            volume.SetMuted(original.IsMuted);
        }

        Assert.Equal(original, volume.GetVolume());
    }

    [Fact]
    public async Task SystemInformation_ReportsPlausibleFigures()
    {
        var info = await new SystemInformationService().GetAsync(TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrWhiteSpace(info.ProcessorName));
        Assert.InRange(info.ProcessorUsagePercent, 0, 100);
        Assert.InRange(info.AvailableMemoryBytes, 1, info.TotalMemoryBytes);
        Assert.NotEmpty(info.Drives);
        Assert.StartsWith("Windows 1", info.OperatingSystem, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WifiStatus_CanBeRead()
    {
        var status = await new WinRtNetworkStatusService().GetWifiStatusAsync(TestContext.Current.CancellationToken);

        Assert.SkipUnless(status.HasAdapter, "This computer has no Wi-Fi adapter.");
        Assert.True(status.SignalBars is null or >= 0 and <= 5);
    }

    private static void VolumeOrSkip(CoreAudioVolumeControl volume, out Viernes.Core.Automation.VolumeState state)
    {
        try
        {
            state = volume.GetVolume();
        }
        catch (InvalidOperationException)
        {
            Assert.Skip("No speaker with volume control.");
            throw;
        }
    }
}
