using Viernes.Application.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Automation;

public sealed class VolumeToolsTests
{
    private readonly ToolTestKit kit = new();

    [Fact]
    public async Task SetVolume_SetsLevelAndUnmutes()
    {
        kit.Volume.IsMuted = true;

        var outcome = await kit.RunAsync("set_volume", new { level = 30 });

        Assert.Equal(30, kit.Volume.Percent);
        Assert.False(kit.Volume.IsMuted);
        Assert.Equal(ToolMessages.VolumeSet(30), outcome.Result.Message);
    }

    [Theory]
    [InlineData(50, 10, 60)]
    [InlineData(50, -20, 30)]
    [InlineData(95, 10, 100)]
    [InlineData(5, -10, 0)]
    public async Task ChangeVolume_MovesWithinLimits(int start, int step, int expected)
    {
        kit.Volume.Percent = start;

        await kit.RunAsync("change_volume", new { step });

        Assert.Equal(expected, kit.Volume.Percent);
    }

    [Fact]
    public async Task ChangeVolume_RejectsZeroStep()
    {
        var outcome = await kit.RunAsync("change_volume", new { step = 0 });

        Assert.False(outcome.Result.Succeeded);
        Assert.Equal(50, kit.Volume.Percent);
    }

    [Fact]
    public async Task GetVolume_MentionsMute()
    {
        kit.Volume.Percent = 35;
        kit.Volume.IsMuted = true;

        var outcome = await kit.RunAsync("get_volume");

        Assert.Equal(ToolMessages.VolumeIs(35, muted: true), outcome.Result.Message);
    }

    [Theory]
    [InlineData(true, ToolMessages.Muted)]
    [InlineData(false, ToolMessages.Unmuted)]
    public async Task MuteVolume_SwitchesMute(bool muted, string message)
    {
        var outcome = await kit.RunAsync("mute_volume", new { muted });

        Assert.Equal(muted, kit.Volume.IsMuted);
        Assert.Equal(message, outcome.Result.Message);
    }
}
