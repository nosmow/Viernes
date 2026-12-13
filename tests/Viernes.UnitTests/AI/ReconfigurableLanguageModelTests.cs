using Viernes.Core.Conversation;
using Viernes.Core.LanguageModel;
using Viernes.Infrastructure.AI;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.AI;

public sealed class ReconfigurableLanguageModelTests
{
    [Fact]
    public async Task Replace_RoutesNextCallsToTheNewModel()
    {
        var first = new ScriptedLanguageModel("first").Answer("uno");
        var second = new ScriptedLanguageModel("second").Answer("dos");
        var model = new ReconfigurableLanguageModel(first);
        var request = new ChatRequest([ChatMessage.FromUser("hola")]);

        var before = await model.CompleteAsync(request, TestContext.Current.CancellationToken);
        model.Replace(second);
        var after = await model.CompleteAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(("uno", "dos", "second"), (before.Content, after.Content, model.ModelName));
    }
}
