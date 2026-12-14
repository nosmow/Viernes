using System.Text.Json;
using Viernes.Application.Automation;
using Viernes.Application.Routines;
using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Every automation tool wired to fakes, plus helpers to build tool calls.
/// </summary>
internal sealed class ToolTestKit
{
    public ToolTestKit(AutomationOptions? options = null)
    {
        Options = options ?? new AutomationOptions();
        Catalog = new ApplicationCatalog(Options);
        Recent = new RecentActions(Clock);
        var book = new RoutineBook(RoutineStore);
        Tools =
        [
            new OpenApplicationTool(Catalog, Launcher),
            new CloseApplicationTool(Catalog, Launcher),
            new SearchWebTool(Browser),
            new SearchYouTubeTool(Browser, VideoFinder),
            new PlayOnSpotifyTool(Catalog, Spotify, Browser),
            new TypeTextTool(Catalog, Launcher, Typer),
            new PressKeysTool(Catalog, Launcher, Typer),
            new MediaControlTool(Media),
            new OpenUrlTool(Browser),
            new SetVolumeTool(Volume),
            new ChangeVolumeTool(Volume),
            new GetVolumeTool(Volume),
            new MuteVolumeTool(Volume),
            new GetWifiStatusTool(Network),
            new SetWifiTool(Network),
            new GetSystemInfoTool(SystemInformation),
            new SaveRoutineTool(book, Recent),
            new RunRoutineTool(book),
            new ListRoutinesTool(book),
            new DeleteRoutineTool(book),
        ];
        Executor = new ToolCallExecutor(new ToolRegistry(Tools, Options), Confirmation, Options, TimeProvider.System, Recent);
    }

    public AutomationOptions Options { get; }

    public ApplicationCatalog Catalog { get; }

    public FakeApplicationLauncher Launcher { get; } = new();

    public FakeWebBrowser Browser { get; } = new();

    public FakeVideoFinder VideoFinder { get; } = new();

    public FakeSpotifyClient Spotify { get; } = new();

    public FakeTextTyper Typer { get; } = new();

    public FakeMediaController Media { get; } = new();

    public FakeVolumeControl Volume { get; } = new();

    public FakeNetworkStatus Network { get; } = new();

    public FakeSystemInformation SystemInformation { get; } = new();

    public FakeRoutineStore RoutineStore { get; } = new();

    public ManualTimeProvider Clock { get; } = new();

    public RecentActions Recent { get; }

    public ScriptedConfirmationPrompt Confirmation { get; } = new();

    public IReadOnlyList<IAssistantTool> Tools { get; }

    public ToolCallExecutor Executor { get; }

    public static ToolCall Call(string name, object? arguments = null) =>
        new(name, JsonSerializer.SerializeToElement(arguments ?? new { }));

    public Task<ToolOutcome> RunAsync(string name, object? arguments = null) =>
        Executor.ExecuteAsync(Call(name, arguments), TestContext.Current.CancellationToken);
}
