using Viernes.Application.Routines;
using Viernes.Application.Tools;
using Viernes.Core.Routines;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Routines;

public sealed class RoutineToolsTests
{
    [Fact]
    public async Task SaveRoutine_AsksWithTheStepsAndStoresRecentActions()
    {
        var kit = new ToolTestKit();
        await kit.RunAsync("open_app", new { app_name = "bloc de notas" });
        await kit.RunAsync("media_control", new { action = "pause" });

        var outcome = await kit.RunAsync("save_routine", new { name = "modo trabajo" });

        Assert.True(outcome.Result.Succeeded);
        var question = Assert.Single(kit.Confirmation.Requests).Question;
        Assert.Contains("abrir bloc de notas, pausar la música", question, StringComparison.Ordinal);
        var routine = Assert.Single(kit.RoutineStore.Routines);
        Assert.Equal(["open_app", "media_control"], routine.Steps.Select(step => step.ToolName));
        Assert.Empty(kit.Recent.Snapshot());
    }

    [Fact]
    public async Task SaveRoutine_IgnoresQueriesFailuresAndOldActions()
    {
        var kit = new ToolTestKit();
        await kit.RunAsync("open_app", new { app_name = "bloc de notas" });
        kit.Clock.Advance(RecentActions.Window + TimeSpan.FromMinutes(1));
        await kit.RunAsync("get_volume");
        await kit.RunAsync("open_app", new { app_name = "programa inexistente" });

        var outcome = await kit.RunAsync("save_routine", new { name = "modo trabajo" });

        Assert.Equal(RoutineMessages.NothingToSave, outcome.Result.Message);
        Assert.Empty(kit.RoutineStore.Routines);
    }

    [Fact]
    public async Task SaveRoutine_Declined_StoresNothing()
    {
        var kit = new ToolTestKit();
        await kit.RunAsync("media_control", new { action = "next" });
        kit.Confirmation.Answer = false;

        await kit.RunAsync("save_routine", new { name = "siguiente" });

        Assert.Equal(0, kit.RoutineStore.Saves);
        Assert.Single(kit.Recent.Snapshot());
    }

    [Fact]
    public async Task RunRoutine_RepeatsEveryStepThroughTheExecutor()
    {
        var kit = new ToolTestKit();
        await kit.RunAsync("open_app", new { app_name = "bloc de notas" });
        await kit.RunAsync("press_keys", new { app_name = "bloc de notas", keys = "ctrl+n" });
        await kit.RunAsync("save_routine", new { name = "Modo trabajo" });
        kit.Launcher.Launched.Clear();
        kit.Typer.Pressed.Clear();

        var outcome = await kit.RunAsync("run_routine", new { name = "la rutina modo trabajo" });

        Assert.True(outcome.Result.Succeeded);
        Assert.Equal(ToolReplyMode.Direct, outcome.ReplyMode);
        Assert.StartsWith(RoutineMessages.Running("Modo trabajo"), outcome.Result.Message, StringComparison.Ordinal);
        Assert.NotEmpty(kit.Launcher.Launched);
        Assert.Equal("Ctrl+N", Assert.Single(kit.Typer.Pressed).Chord.Display);
    }

    [Fact]
    public async Task RunRoutine_KeepsConfirmationsAndStopsAtTheFirstFailure()
    {
        var kit = new ToolTestKit();
        kit.RoutineStore.Routines.Add(Routine("salir", ("press_keys", new { app_name = "bloc de notas", keys = "alt+f4" }), ("media_control", new { action = "pause" })));
        kit.Confirmation.Answer = false;

        var outcome = await kit.RunAsync("run_routine", new { name = "salir" });

        Assert.False(outcome.Result.Succeeded);
        Assert.EndsWith(ToolMessages.Declined, outcome.Result.Message, StringComparison.Ordinal);
        Assert.Empty(kit.Typer.Pressed);
        Assert.Empty(kit.Media.Sent);
    }

    [Theory]
    [InlineData("run_routine")]
    [InlineData("save_routine")]
    [InlineData("get_volume")]
    public async Task RunRoutine_RefusesStepsARoutineCouldNotRecord(string tool)
    {
        var kit = new ToolTestKit();
        kit.RoutineStore.Routines.Add(Routine("rara", (tool, new { name = "rara" })));

        var outcome = await kit.RunAsync("run_routine", new { name = "rara" });

        Assert.Equal(RoutineMessages.Damaged, outcome.Result.Message);
    }

    [Fact]
    public async Task UnknownRoutine_ListsTheKnownOnes()
    {
        var kit = new ToolTestKit();
        kit.RoutineStore.Routines.Add(Routine("modo cine", ("media_control", new { action = "pause" })));

        var run = await kit.RunAsync("run_routine", new { name = "modo fiesta" });
        var list = await kit.RunAsync("list_routines");

        Assert.Contains("modo cine", run.Result.Message, StringComparison.Ordinal);
        Assert.Equal("Sé estas rutinas: modo cine (1 paso).", list.Result.Message);
    }

    [Fact]
    public async Task DeleteRoutine_AsksThenForgets()
    {
        var kit = new ToolTestKit();
        kit.RoutineStore.Routines.Add(Routine("modo trabajo", ("media_control", new { action = "pause" })));

        var outcome = await kit.RunAsync("delete_routine", new { name = "modo trabago" });

        Assert.True(outcome.Result.Succeeded);
        Assert.Single(kit.Confirmation.Requests);
        Assert.Empty(kit.RoutineStore.Routines);
    }

    private static Routine Routine(string name, params (string Tool, object Arguments)[] steps) =>
        new(name, steps.Select(step => new RoutineStep(step.Tool, ToolTestKit.Call(step.Tool, step.Arguments).Arguments)).ToArray());
}
