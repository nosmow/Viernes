using Viernes.Application.Automation;
using Viernes.Application.Conversation;
using Viernes.Application.Tools;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Conversation;

public sealed class ConversationToolTurnTests
{
    private readonly ToolTestKit kit = new();

    [Fact]
    public async Task ActionTool_AnswersDirectlyWithoutSecondModelCall()
    {
        var model = new ScriptedLanguageModel().AnswerWithTools(ToolTestKit.Call("open_app", new { app_name = "calculadora" }));
        var conversation = Create(model);
        var streamed = new List<string>();

        var reply = await conversation.SendStreamingAsync("Abre la calculadora", streamed.Add, TestContext.Current.CancellationToken);

        Assert.Equal(ToolMessages.AppOpened("Calculadora"), reply.Content);
        Assert.Equal([reply.Content], streamed);
        Assert.Single(model.Requests);
        Assert.Equal(kit.Executor.Definitions, model.Requests[0].Tools);
        Assert.Equal(
            [ChatRole.User, ChatRole.Assistant, ChatRole.Tool, ChatRole.Assistant],
            conversation.History.Select(message => message.Role));
        Assert.Equal("open_app", conversation.History[2].ToolName);
    }

    [Fact]
    public async Task QueryTool_IsWordedByTheModel()
    {
        var model = new ScriptedLanguageModel()
            .AnswerWithTools(ToolTestKit.Call("get_system_info"))
            .Answer("Tienes 6 GB de memoria libre.");
        var conversation = Create(model);

        var reply = await conversation.SendAsync("¿Cuánta RAM libre tengo?", TestContext.Current.CancellationToken);

        Assert.Equal("Tienes 6 GB de memoria libre.", reply.Content);
        var toolMessage = model.Requests[1].Messages.Single(message => message.Role == ChatRole.Tool);
        Assert.Contains("Memoria: 6,0 GB libres", toolMessage.Content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ToolRounds_AreLimited()
    {
        var call = ToolTestKit.Call("get_wifi_status");
        var model = new ScriptedLanguageModel().AnswerWithTools(call).AnswerWithTools(call).AnswerWithTools(call);
        var conversation = Create(model, new AutomationOptions { MaxToolRounds = 2 });

        await conversation.SendAsync("¿Hay wifi?", TestContext.Current.CancellationToken);

        Assert.Equal(3, model.Requests.Count);
        Assert.Empty(model.Requests[2].Tools);
    }

    [Fact]
    public async Task ModelFailureAfterTool_LeavesHistoryClean()
    {
        var model = new ScriptedLanguageModel()
            .AnswerWithTools(ToolTestKit.Call("get_wifi_status"))
            .Fail(LanguageModelFailure.Timeout);
        var conversation = Create(model);

        await Assert.ThrowsAsync<LanguageModelException>(
            () => conversation.SendAsync("¿Hay wifi?", TestContext.Current.CancellationToken));

        Assert.Empty(conversation.History);
    }

    [Fact]
    public async Task WithoutTools_NothingIsOffered()
    {
        var model = new ScriptedLanguageModel().Answer("Hola");
        var conversation = new ConversationService(model, new ConversationSettings());

        await conversation.SendAsync("Hola", TestContext.Current.CancellationToken);

        Assert.Empty(model.Requests[0].Tools);
    }

    private ConversationService Create(ScriptedLanguageModel model, AutomationOptions? options = null)
    {
        var executor = options is null
            ? kit.Executor
            : new ToolCallExecutor(new ToolRegistry(kit.Tools, options), kit.Confirmation, options, TimeProvider.System);
        return new ConversationService(model, new ConversationSettings(), TimeProvider.System, executor);
    }
}
