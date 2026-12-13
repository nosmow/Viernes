using Viernes.Application.Conversation;
using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;

namespace Viernes.IntegrationTests.LanguageModel;

public sealed class OllamaConversationTests
{
    [Fact]
    public async Task Conversation_AnswersInSpanishAndKeepsContext()
    {
        var conversation = new ConversationService(await OllamaFixture.CreateOrSkipAsync(), new ConversationSettings());

        await conversation.SendAsync("Me llamo Ana. Responde solo 'entendido'.", TestContext.Current.CancellationToken);
        var reply = await conversation.SendAsync("¿Cómo me llamo?", TestContext.Current.CancellationToken);

        Assert.Contains("Ana", reply.Content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Stream_YieldsTextAndFinalMetrics()
    {
        var service = await OllamaFixture.CreateOrSkipAsync();
        var request = new ChatRequest([ChatMessage.FromUser("Di hola en una palabra.")]);
        var updates = new List<ChatStreamUpdate>();

        await foreach (var update in service.StreamAsync(request, TestContext.Current.CancellationToken))
        {
            updates.Add(update);
        }

        Assert.False(string.IsNullOrWhiteSpace(string.Concat(updates.Select(update => update.ContentDelta))));
        Assert.True(updates[^1].FinalMetrics!.GeneratedTokens > 0);
    }
}
