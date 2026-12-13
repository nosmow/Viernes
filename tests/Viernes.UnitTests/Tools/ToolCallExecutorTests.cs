using Viernes.Application.Automation;
using Viernes.Application.Tools;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Tools;

public sealed class ToolCallExecutorTests
{
    [Fact]
    public async Task UnknownTool_IsRefusedWithoutRunningAnything()
    {
        var kit = new ToolTestKit();
        var activities = Record(kit);

        var outcome = await kit.RunAsync("run_powershell", new { script = "Remove-Item C:\\ -Recurse" });

        Assert.False(outcome.Result.Succeeded);
        Assert.Equal(ToolMessages.UnknownTool, outcome.Result.Message);
        Assert.Equal(ToolActivityStatus.UnknownTool, activities.Single().Status);
    }

    [Fact]
    public async Task DisabledTool_IsNotOfferedNorRun()
    {
        var kit = new ToolTestKit(new AutomationOptions { DisabledTools = ["set_wifi"] });

        var outcome = await kit.RunAsync("set_wifi", new { enabled = false });

        Assert.DoesNotContain(kit.Executor.Definitions, definition => definition.Name == "set_wifi");
        Assert.Equal(ToolMessages.UnknownTool, outcome.Result.Message);
        Assert.Empty(kit.Network.Changes);
    }

    [Fact]
    public async Task InvalidArguments_AreRejectedBeforeTheTool()
    {
        var kit = new ToolTestKit();

        var outcome = await kit.RunAsync("set_volume", new { level = 150 });

        Assert.Equal(ToolMessages.OutOfRange(0, 100), outcome.Result.Message);
        Assert.Equal(50, kit.Volume.Percent);
    }

    [Fact]
    public async Task SensitiveAction_RunsOnlyAfterYes()
    {
        var kit = new ToolTestKit();
        kit.Launcher.Running.Add("Bloc de notas");

        var outcome = await kit.RunAsync("close_app", new { app_name = "bloc de notas" });

        Assert.Equal(ToolMessages.CloseQuestion("Bloc de notas"), kit.Confirmation.Requests.Single().Question);
        Assert.Equal(["Bloc de notas"], kit.Launcher.Closed);
        Assert.True(outcome.Result.Succeeded);
    }

    [Fact]
    public async Task SensitiveAction_IsSkippedAfterNo()
    {
        var kit = new ToolTestKit();
        kit.Launcher.Running.Add("Bloc de notas");
        kit.Confirmation.Answer = false;
        var activities = Record(kit);

        var outcome = await kit.RunAsync("close_app", new { app_name = "notepad" });

        Assert.Empty(kit.Launcher.Closed);
        Assert.Equal(ToolMessages.Declined, outcome.Result.Message);
        Assert.Equal(ToolActivityStatus.Declined, activities.Single().Status);
    }

    [Fact]
    public async Task SensitiveAction_WithoutAnswer_TimesOutAsNo()
    {
        var kit = new ToolTestKit(new AutomationOptions { ConfirmationTimeoutSeconds = 3 });
        kit.Network.Status = kit.Network.Status with { IsOn = true };
        kit.Confirmation.Answer = null;

        var outcome = await kit.RunAsync("set_wifi", new { enabled = false });

        Assert.Equal(ToolMessages.Declined, outcome.Result.Message);
        Assert.Empty(kit.Network.Changes);
    }

    [Fact]
    public async Task SafeAction_NeverAsks()
    {
        var kit = new ToolTestKit();

        await kit.RunAsync("open_app", new { app_name = "calculadora" });

        Assert.Empty(kit.Confirmation.Requests);
        Assert.Equal(["calc.exe"], kit.Launcher.Launched);
    }

    [Fact]
    public async Task WindowsFailure_BecomesSpanishMessage()
    {
        var kit = new ToolTestKit();
        kit.Volume.HasSpeaker = false;

        var outcome = await kit.RunAsync("set_volume", new { level = 20 });

        Assert.Equal(ToolMessages.NoSpeaker, outcome.Result.Message);
        Assert.Equal(ToolReplyMode.Direct, outcome.ReplyMode);
    }

    [Fact]
    public async Task Activity_LogsNoArguments()
    {
        var kit = new ToolTestKit();
        var activities = Record(kit);

        await kit.RunAsync("search_web", new { query = "mi secreto personal" });

        var activity = activities.Single();
        Assert.Equal(ToolActivityStatus.Succeeded, activity.Status);
        Assert.DoesNotContain("secreto", activity.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancellation_IsPropagated()
    {
        var kit = new ToolTestKit();
        kit.Launcher.Running.Add("Paint");
        kit.Confirmation.Answer = null;
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => kit.Executor.ExecuteAsync(ToolTestKit.Call("close_app", new { app_name = "paint" }), cancellation.Token));
    }

    private static List<ToolActivity> Record(ToolTestKit kit)
    {
        var activities = new List<ToolActivity>();
        kit.Executor.ToolExecuted += (_, activity) => activities.Add(activity);
        return activities;
    }
}
