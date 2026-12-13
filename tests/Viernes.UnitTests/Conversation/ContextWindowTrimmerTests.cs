using Viernes.Application.Conversation;
using Viernes.Core.Conversation;

namespace Viernes.UnitTests.Conversation;

public sealed class ContextWindowTrimmerTests
{
    private static readonly ChatMessage System = ChatMessage.FromSystem("sys");

    [Fact]
    public void Trim_KeepsSystemPromptFirstAndWholeShortHistory()
    {
        var history = new[] { ChatMessage.FromUser("a"), ChatMessage.FromAssistant("b") };

        var window = new ContextWindowTrimmer(10, 1000).Trim(System, history);

        Assert.Equal([System, .. history], window);
    }

    [Fact]
    public void Trim_DropsOldestMessagesBeyondMessageLimit()
    {
        var history = Enumerable.Range(0, 6)
            .Select(index => index % 2 == 0 ? ChatMessage.FromUser($"u{index}") : ChatMessage.FromAssistant($"a{index}"))
            .ToArray();

        var window = new ContextWindowTrimmer(4, 1000).Trim(System, history);

        Assert.Equal([System, .. history[2..]], window);
    }

    [Fact]
    public void Trim_DropsOldestMessagesBeyondCharacterBudget()
    {
        var history = new[]
        {
            ChatMessage.FromUser(new string('x', 50)),
            ChatMessage.FromAssistant(new string('y', 50)),
            ChatMessage.FromUser("latest"),
        };

        var window = new ContextWindowTrimmer(10, 70).Trim(System, history);

        Assert.Equal([System, history[2]], window);
    }

    [Fact]
    public void Trim_AlwaysKeepsLatestMessageEvenIfOverBudget()
    {
        var latest = ChatMessage.FromUser(new string('z', 500));

        var window = new ContextWindowTrimmer(10, 100).Trim(System, [latest]);

        Assert.Equal([System, latest], window);
    }

    [Fact]
    public void Trim_NeverStartsWindowWithAssistantReply()
    {
        var history = new[] { ChatMessage.FromUser("u1"), ChatMessage.FromAssistant("a1"), ChatMessage.FromUser("u2") };

        var window = new ContextWindowTrimmer(2, 1000).Trim(System, history);

        Assert.Equal([System, history[2]], window);
    }
}
