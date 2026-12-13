using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.ViewModels;
using Viernes.Application.Assistant;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.ViewModels;

public sealed class SettingsViewModelTests
{
    private readonly FakeModelSettingsManager manager = new();
    private readonly ScriptedLanguageModel model = new() { InstalledModels = ["qwen3:1.7b", "qwen3:4b-instruct"] };

    [Fact]
    public void Constructor_LoadsCurrentPreferencesAndWakeWords()
    {
        var settings = CreateSettings();

        Assert.Equal(("qwen3:4b-instruct", 0.3), (settings.ModelName, settings.Temperature));
        Assert.Equal("viernes, hola viernes", settings.WakeWords);
    }

    [Fact]
    public async Task Save_WithValidPreferences_AppliesAndRaisesEvent()
    {
        var settings = CreateSettings();
        var applied = false;
        settings.PreferencesApplied += (_, _) => applied = true;
        settings.ModelName = "qwen3:1.7b";

        await settings.SaveCommand.ExecuteAsync(null);

        Assert.True(applied);
        Assert.Equal("qwen3:1.7b", manager.Current.Model);
        Assert.Contains("qwen3:1.7b", settings.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_WithInvalidPreferences_ExplainsAndDoesNotApply()
    {
        var settings = CreateSettings();
        settings.ModelName = " ";

        await settings.SaveCommand.ExecuteAsync(null);

        Assert.Equal(0, manager.ApplyCount);
        Assert.StartsWith("Ajustes no válidos", settings.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Save_WhenFileIsNotWritable_ShowsMessageInsteadOfCrashing()
    {
        manager.ApplyFailure = new UnauthorizedAccessException("denied");
        var settings = CreateSettings();

        await settings.SaveCommand.ExecuteAsync(null);

        Assert.StartsWith("No se pudieron guardar", settings.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefreshModels_ListsInstalledModelsOrExplainsFailure()
    {
        var settings = CreateSettings();
        await settings.RefreshModelsCommand.ExecuteAsync(null);
        Assert.Equal(["qwen3:1.7b", "qwen3:4b-instruct"], settings.InstalledModels);

        model.Availability = ModelAvailability.ServiceUnavailable;
        await settings.RefreshModelsCommand.ExecuteAsync(null);
        Assert.Contains("Ollama", settings.StatusMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Revert_RestoresSavedPreferences()
    {
        var settings = CreateSettings();
        settings.ModelName = "otro";
        settings.Temperature = 1.5;

        settings.RevertCommand.Execute(null);

        Assert.Equal(("qwen3:4b-instruct", 0.3), (settings.ModelName, settings.Temperature));
    }

    [Fact]
    public async Task KeepAlive_IsOfferedAndSaved()
    {
        var settings = CreateSettings();
        Assert.Equal("10m", settings.KeepAlive?.Value);

        settings.KeepAlive = settings.KeepAliveChoices.Single(choice => choice.Value == "0");
        await settings.SaveCommand.ExecuteAsync(null);

        Assert.Equal("0", manager.Current.KeepAlive);
    }

    [Fact]
    public void KeepAlive_SetByHand_IsKeptAsAChoice()
    {
        manager.Current = manager.Current with { KeepAlive = "45m" };

        var settings = CreateSettings();

        Assert.Equal("45m", settings.KeepAlive?.Value);
    }

    private SettingsViewModel CreateSettings() =>
        new(manager, model, new AssistantOptions(), NullLogger<SettingsViewModel>.Instance);
}
