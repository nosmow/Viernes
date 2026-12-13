using Viernes.Application.Conversation;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Conversation;

public sealed class ConversationStreamingTests
{
    private static readonly ConversationSettings Settings = new() { SystemPrompt = "Be VIERNES." };

    [Fact]
    public async Task SendStreamingAsync_ForwardsDeltasAndStoresFullReply()
    {
        var conversation = new ConversationService(new ScriptedLanguageModel().Answer("Hola, soy VIERNES"), Settings);
        var deltas = new List<string>();

        var reply = await conversation.SendStreamingAsync("Hola", deltas.Add, TestContext.Current.CancellationToken);

        Assert.Equal(["Hola,", " soy", " VIERNES"], deltas);
        Assert.Equal("Hola, soy VIERNES", reply.Content);
        Assert.Equal("Hola, soy VIERNES", conversation.History[^1].Content);
    }

    [Fact]
    public async Task SendStreamingAsync_WhenCancelled_LeavesHistoryUnchanged()
    {
        var conversation = new ConversationService(new ScriptedLanguageModel().Hang(), Settings);
        using var cancellation = new CancellationTokenSource();

        var turn = conversation.SendStreamingAsync("Hola", _ => { }, cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => turn);
        Assert.Empty(conversation.History);
    }
}
