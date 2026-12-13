using System.Text.Json;
using System.Text.RegularExpressions;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.UnitTests.Configuration;

/// <summary>
/// Ensures the published example configuration stays valid and free of machine-specific data.
/// </summary>
public sealed partial class ExampleSettingsTests
{
    private static readonly string ExampleSettingsPath =
        Path.Combine(AppContext.BaseDirectory, "TestData", "appsettings.example.json");

    [Fact]
    public void ExampleSettings_IsValidJson()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ExampleSettingsPath));

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
    }

    [Fact]
    public void ExampleSettings_ContainsNoAbsoluteWindowsPaths() =>
        Assert.DoesNotMatch(AbsoluteWindowsPathPattern(), File.ReadAllText(ExampleSettingsPath));

    [Fact]
    public void ExampleSettings_UsesLoopbackOllamaEndpoint()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ExampleSettingsPath));
        var baseUrl = new Uri(document.RootElement.GetProperty("Ollama").GetProperty("BaseUrl").GetString()!);

        Assert.True(baseUrl.IsLoopback);
    }

    [Fact]
    public void ExampleSettings_OllamaSectionIsValid()
    {
        var options = ReadSection<OllamaOptions>(OllamaOptions.SectionName);

        Assert.Empty(options.Validate());
    }

    [Fact]
    public void ExampleSettings_ConversationSectionBindsAndKeepsDefaultPrompt()
    {
        var settings = ReadSection<ConversationSettings>(ConversationSettings.SectionName);

        Assert.Equal(ConversationSettings.DefaultSystemPrompt, settings.SystemPrompt);
        Assert.True(settings.MaxHistoryMessages > 0);
    }

    [Fact]
    public void ExampleSettings_VoiceSectionsAreValid()
    {
        Assert.Empty(ReadSection<VoiceOptions>(VoiceOptions.SectionName).Validate());
        Assert.Empty(ReadSection<WhisperOptions>(WhisperOptions.SectionName).Validate());
        Assert.Empty(ReadSection<PiperOptions>(PiperOptions.SectionName).Validate());
    }

    private static T ReadSection<T>(string sectionName)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ExampleSettingsPath));

        return document.RootElement.GetProperty(sectionName).Deserialize<T>(JsonSerializerOptions.Web)!;
    }

    [GeneratedRegex(@"[A-Za-z]:\\\\")]
    private static partial Regex AbsoluteWindowsPathPattern();
}
