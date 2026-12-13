using Viernes.App.ViewModels;
using Viernes.Application.Diagnostics;
using Viernes.Core.Assistant;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class SystemStatusViewModelTests
{
    private readonly AssistantStatusViewModel status = new();
    private readonly ScriptedLanguageModel model = new("qwen3:4b-instruct");

    [Fact]
    public async Task Refresh_ListsAllChecksWithSpanishLabels()
    {
        var viewModel = CreateViewModel();

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(7, viewModel.Checks.Count);
        Assert.Contains(viewModel.Checks, item => item.Label == "Memoria RAM" && item.Detail == "32 GB");
        Assert.Contains(viewModel.Checks, item => item.Label == "Reconocimiento de voz" && item.Detail == "Listo");
        Assert.Contains(viewModel.Checks, item => item.Label == "Micrófonos" && item.Detail == "1 conectados");
        Assert.True(viewModel.IsModelReady);
        Assert.NotNull(viewModel.LastChecked);
        Assert.False(status.HasError);
    }

    [Fact]
    public async Task Refresh_WhenOllamaIsDown_ShowsBannerUntilItRecovers()
    {
        var viewModel = CreateViewModel();
        model.Availability = ModelAvailability.ServiceUnavailable;

        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.Contains("Ollama", status.ErrorMessage, StringComparison.Ordinal);
        Assert.NotEqual(AssistantState.Error, status.State);

        model.Availability = ModelAvailability.Ready;
        await viewModel.RefreshCommand.ExecuteAsync(null);
        Assert.False(status.HasError);
    }

    [Fact]
    public async Task Refresh_DoesNotHideUnrelatedErrors()
    {
        var viewModel = CreateViewModel();
        status.ShowError("Otro problema", operationFailed: true);

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.Equal("Otro problema", status.ErrorMessage);
    }

    private SystemStatusViewModel CreateViewModel() =>
        new(
            new RequirementsChecker(new FakeSystemInfoProvider(), model),
            new VoiceRequirementsChecker(new FakeAudioCapture(), new ScriptedSpeechRecognizer(), new FakeSynthesizer()),
            status,
            TimeProvider.System);
}
