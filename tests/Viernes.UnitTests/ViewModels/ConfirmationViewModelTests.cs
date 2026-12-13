using Viernes.App.ViewModels;
using Viernes.Core.Tools;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class ConfirmationViewModelTests
{
    private static readonly ConfirmationRequest Request = new("close_app", "¿Cierro Paint?");
    private readonly ConfirmationViewModel confirmation = new(new InlineUiDispatcher());

    [Fact]
    public async Task Buttons_AnswerAndHideTheQuestion()
    {
        var answer = confirmation.ConfirmAsync(Request, TestContext.Current.CancellationToken);

        Assert.True(confirmation.IsPending);
        Assert.Equal("¿Cierro Paint?", confirmation.Question);
        confirmation.AcceptCommand.Execute(null);

        Assert.True(await answer);
        Assert.False(confirmation.IsPending);
        Assert.Null(confirmation.Question);
    }

    [Fact]
    public async Task Reject_AnswersNo()
    {
        var answer = confirmation.ConfirmAsync(Request, TestContext.Current.CancellationToken);

        confirmation.RejectCommand.Execute(null);

        Assert.False(await answer);
    }

    [Fact]
    public async Task VoiceTurn_SpeaksQuestionThenListensForAnswer()
    {
        var spoken = new List<string>();
        var expected = 0;
        confirmation.SpeakQuestionAsync = question =>
        {
            spoken.Add(question);
            return Task.CompletedTask;
        };
        confirmation.VoiceAnswerExpected += (_, _) => expected++;

        var answer = confirmation.ConfirmAsync(Request, TestContext.Current.CancellationToken);

        Assert.Equal(["¿Cierro Paint?"], spoken);
        Assert.Equal(1, expected);
        Assert.True(confirmation.IsAwaitingVoiceAnswer);
        confirmation.AnswerByVoice("Sí, ciérralo.");
        Assert.True(await answer);
        Assert.False(confirmation.IsAwaitingVoiceAnswer);
    }

    [Fact]
    public async Task VoiceAnswer_OtherThanYes_IsNo()
    {
        var answer = confirmation.ConfirmAsync(Request, TestContext.Current.CancellationToken);

        confirmation.AnswerByVoice("¿qué hora es?");

        Assert.False(await answer);
    }

    [Fact]
    public async Task Cancellation_HidesTheQuestion()
    {
        using var cancellation = new CancellationTokenSource();
        var answer = confirmation.ConfirmAsync(Request, cancellation.Token);

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => answer);
        Assert.False(confirmation.IsPending);
    }
}
