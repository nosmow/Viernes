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
        Assert.Equal(ChatRole.System, sent[0].Role);
        Assert.StartsWith("Be VIERNES. Current local date and time: ", sent[0].Content, StringComparison.Ordinal);
        Assert.Equal(["Hola", "Hola", "¿Cómo estás?"], sent.Skip(1).Select(message => message.Content));
        Assert.Equal(4, conversation.History.Count);
    }

    [Fact]
    public async Task SendAsync_TellsTheModelTheCurrentLocalTime()
    {
        var model = new ScriptedLanguageModel().Answer("Son las 9:05");
        var clock = new FixedLocalClock(new DateTimeOffset(2026, 12, 13, 9, 5, 0, TimeSpan.Zero));
        var conversation = new ConversationService(model, Settings, clock);

        await conversation.SendAsync("¿Qué hora es?", TestContext.Current.CancellationToken);

        Assert.EndsWith("domingo 13 de diciembre de 2026, 09:05.", model.Requests[0].Messages[0].Content, StringComparison.Ordinal);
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

    private sealed class FixedLocalClock(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
