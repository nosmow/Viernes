using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Core.Assistant;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class ChatViewModelTests
{
    private readonly AssistantStatusViewModel status = new();

    [Fact]
    public async Task Send_AddsUserAndStreamedAssistantMessages()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Hola, ¿en qué te ayudo?"));
        chat.InputText = "  Hola  ";

        await chat.SendCommand.ExecuteAsync(null);

        Assert.Equal(["Hola", "Hola, ¿en qué te ayudo?"], chat.Messages.Select(message => message.Text));
        Assert.True(chat.Messages[0].IsUser);
        Assert.False(chat.Messages[1].IsStreaming);
        Assert.Equal(string.Empty, chat.InputText);
        Assert.Equal(AssistantState.Idle, status.State);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Send_IsDisabledForBlankInput(string input)
    {
        var chat = CreateChat(new ScriptedLanguageModel());
        chat.InputText = input;

        Assert.False(chat.SendCommand.CanExecute(null));
    }

    [Fact]
    public async Task Send_WhenModelIsMissing_ShowsSpecificErrorAndKeepsUiUsable()
    {
        var chat = CreateChat(new ScriptedLanguageModel("qwen3:4b-instruct").Fail(LanguageModelFailure.ModelMissing));
        chat.InputText = "Hola";

        await chat.SendCommand.ExecuteAsync(null);

        Assert.Equal(AssistantState.Error, status.State);
        Assert.Contains("ollama pull qwen3:4b-instruct", status.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(status.ErrorMessage, chat.Messages[1].Note);
        Assert.False(chat.SendCommand.IsRunning);
    }

    [Fact]
    public async Task Cancel_StopsTheAnswerAndReturnsToIdle()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Hang());
        chat.InputText = "Cuéntame una historia larga";

        var sending = chat.SendCommand.ExecuteAsync(null);
        Assert.Equal(AssistantState.Thinking, status.State);
        chat.SendCancelCommand.Execute(null);
        await sending;

        Assert.Equal(AssistantState.Idle, status.State);
        Assert.NotNull(chat.Messages[1].Note);
        Assert.False(chat.Messages[1].IsStreaming);
    }

    [Fact]
    public async Task Clear_IsEnabledOnlyWithMessagesAndEmptiesHistory()
    {
        var chat = CreateChat(new ScriptedLanguageModel().Answer("Hola"));
        Assert.False(chat.ClearCommand.CanExecute(null));
        chat.InputText = "Hola";
        await chat.SendCommand.ExecuteAsync(null);

        Assert.True(chat.ClearCommand.CanExecute(null));
        chat.ClearCommand.Execute(null);

        Assert.Empty(chat.Messages);
    }

    private ChatViewModel CreateChat(ScriptedLanguageModel model, FakeSynthesizer? synthesizer = null, FakePlayback? playback = null) =>
        new(
            new ConversationService(model, new ConversationSettings()),
            status,
            new InlineUiDispatcher(),
            TimeProvider.System,
            new ReplySpeaker(
                new SpeechResponder(synthesizer ?? new FakeSynthesizer(), playback ?? new FakePlayback(), new VoiceOptions()),
                status,
                NullLogger<ReplySpeaker>.Instance),
            new ConfirmationViewModel(new InlineUiDispatcher()),
            NullLogger<ChatViewModel>.Instance);
}
