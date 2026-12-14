using Viernes.Application.Tools;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Security;

/// <summary>
/// Every tool call is written to the log as a <see cref="ToolActivity"/>. Whatever the user said, or the model invented
/// from it, must not reach that record.
/// </summary>
public sealed class ActionLogPrivacyTests
{
    private const string Secret = "mi_clave_secreta_1234";

    public static TheoryData<string, string> Calls => new()
    {
        { "search_web", $$"""{"query":"{{Secret}}"}""" },
        { "search_youtube", $$"""{"query":"{{Secret}}"}""" },
        { "play_on_spotify", $$"""{"query":"{{Secret}}"}""" },
        { "type_text", $$"""{"app_name":"bloc de notas","text":"{{Secret}}"}""" },
        { "press_keys", $$"""{"app_name":"bloc de notas","keys":"{{Secret}}"}""" },
        { "media_control", $$"""{"action":"{{Secret}}"}""" },
        { "save_routine", $$"""{"name":"{{Secret}}"}""" },
        { "run_routine", $$"""{"name":"{{Secret}}"}""" },
        { "delete_routine", $$"""{"name":"{{Secret}}"}""" },
        { "open_url", $$"""{"url":"https://example.com/?q={{Secret}}"}""" },
        { "open_url", $$"""{"url":"javascript:{{Secret}}"}""" },
        { "open_app", $$"""{"app_name":"{{Secret}}"}""" },
        { "close_app", $$"""{"app_name":"{{Secret}}"}""" },
        { "open_app", $$"""{"app_name":"calculadora","{{Secret}}":"x"}""" },
        { "set_volume", $$"""{"level":"{{Secret}}"}""" },
        { Secret, "{}" },
        { "busca_" + Secret, $$"""{"query":"{{Secret}}"}""" },
    };

    [Theory]
    [MemberData(nameof(Calls))]
    public async Task ActivityRecord_NeverContainsArgumentsOrInventedNames(string name, string arguments)
    {
        var kit = new ToolTestKit();
        var activities = new List<ToolActivity>();
        kit.Executor.ToolExecuted += (_, activity) => activities.Add(activity);

        await kit.Executor.ExecuteAsync(
            new ToolCall(name, System.Text.Json.JsonDocument.Parse(arguments).RootElement),
            TestContext.Current.CancellationToken);

        var activity = Assert.Single(activities);
        Assert.DoesNotContain(Secret, activity.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SkippedCall_IsRecordedWithoutItsArguments()
    {
        var kit = new ToolTestKit();
        var activities = new List<ToolActivity>();
        kit.Executor.ToolExecuted += (_, activity) => activities.Add(activity);

        kit.Executor.Skip(ToolTestKit.Call("search_web", new { query = Secret }));

        var activity = Assert.Single(activities);
        Assert.Equal(("search_web", ToolActivityStatus.Skipped), (activity.ToolName, activity.Status));
        Assert.DoesNotContain(Secret, activity.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
