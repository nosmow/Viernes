using Viernes.Application.Conversation;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Conversation;

public sealed class ConversationServiceTests
{
    private static readonly ConversationSettings Settings = new() { SystemPrompt = "Be VIERNES." };

    [Fact]
    public async Task SendAsync_SendsSystemPromptAndHistoryAndStoresReply()
    {
        var model = new ScriptedLanguageModel().Answer("Hola").Answer("Bien");
        var conversation = new ConversationService(model, Settings);

        await conversation.SendAsync("Hola", TestContext.Current.CancellationToken);
        var reply = await conversation.SendAsync("  ¿Cómo estás?  ", TestContext.Current.CancellationToken);

        Assert.Equal("Bien", reply.Content);
        var sent = model.Requests[^1].Messages;
        Assert.Equal(ChatMessage.FromSystem("Be VIERNES."), sent[0]);
        Assert.Equal(["Hola", "Hola", "¿Cómo estás?"], sent.Skip(1).Select(message => message.Content));
        Assert.Equal(4, conversation.History.Count);
    }

    [Fact]
    public async Task SendAsync_WhenModelFails_LeavesHistoryUnchanged()
    {
        var model = new ScriptedLanguageModel().Fail(LanguageModelFailure.ServiceUnavailable);
        var conversation = new ConversationService(model, Settings);

        await Assert.ThrowsAsync<LanguageModelException>(
            () => conversation.SendAsync("Hola", TestContext.Current.CancellationToken));

        Assert.Empty(conversation.History);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SendAsync_RejectsBlankText(string text)
    {
        var conversation = new ConversationService(new ScriptedLanguageModel(), Settings);

        await Assert.ThrowsAsync<ArgumentException>(() => conversation.SendAsync(text, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Reset_ClearsHistory()
    {
        var conversation = new ConversationService(new ScriptedLanguageModel().Answer("Hola"), Settings);
        await conversation.SendAsync("Hola", TestContext.Current.CancellationToken);

        conversation.Reset();

        Assert.Empty(conversation.History);
    }
}
