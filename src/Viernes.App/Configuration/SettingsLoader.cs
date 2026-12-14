using Microsoft.Extensions.Configuration;
using Viernes.Application.Assistant;
using Viernes.Application.Automation;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Updates;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.App.Configuration;

/// <summary>
/// Reads settings.json and VIERNES_* environment variables. It never throws for bad user input:
/// an unreadable file or an invalid section falls back to defaults and is reported, so the app can still start.
/// </summary>
public static class SettingsLoader
{
    /// <summary>Environment variable prefix, e.g. VIERNES_Ollama__Model=qwen3:1.7b.</summary>
    public const string EnvironmentPrefix = "VIERNES_";

    public static LoadedSettings Load(string settingsFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsFile);
        var problems = new List<string>();
        var configuration = BuildConfiguration(settingsFile, problems);

        var ollama = BindSection(configuration, OllamaOptions.SectionName, () => new OllamaOptions(), o => o.Validate(), problems);
        var conversation = BindSection(
            configuration,
            ConversationSettings.SectionName,
            () => new ConversationSettings(),
            c => c.Validate(),
            problems);
        var assistant = BindSection(configuration, AssistantOptions.SectionName, () => new AssistantOptions(), a => a.Validate(), problems);

        var voice = BindSection(configuration, VoiceOptions.SectionName, () => new VoiceOptions(), v => v.Validate(), problems);
        var whisper = BindSection(configuration, WhisperOptions.SectionName, () => new WhisperOptions(), w => w.Validate(), problems);
        var piper = BindSection(configuration, PiperOptions.SectionName, () => new PiperOptions(), p => p.Validate(), problems);

        var automation = BindSection(
            configuration,
            AutomationOptions.SectionName,
            () => new AutomationOptions(),
            a => a.Validate(),
            problems);

        var logging = BindSection(configuration, LoggingOptions.SectionName, () => new LoggingOptions(), l => l.Validate(), problems);
        var updates = BindSection(configuration, UpdateOptions.SectionName, () => new UpdateOptions(), u => u.Validate(), problems);
        var setup = BindSection(configuration, SetupOptions.SectionName, () => new SetupOptions(), _ => SetupOptions.Validate(), problems);
        var appearance = BindSection(
            configuration,
            AppearanceOptions.SectionName,
            () => new AppearanceOptions(),
            a => a.Validate(),
            problems);

        return new LoadedSettings(ollama, conversation, assistant, voice, whisper, piper, automation, problems)
        {
            Logging = logging,
            Updates = updates,
            Setup = setup,
            Appearance = appearance,
        };
    }

    private static IConfiguration BuildConfiguration(string settingsFile, List<string> problems)
    {
        try
        {
            return new ConfigurationBuilder()
                .AddJsonFile(settingsFile, optional: true, reloadOnChange: false)
                .AddEnvironmentVariables(EnvironmentPrefix)
                .Build();
        }
        catch (Exception exception) when (exception is InvalidDataException or FormatException or IOException)
        {
            // The inner exception says what is wrong (e.g. the JSON line); the outer one only repeats the path.
            problems.Add($"settings.json: {(exception.InnerException ?? exception).Message}");
            return new ConfigurationBuilder().AddEnvironmentVariables(EnvironmentPrefix).Build();
        }
    }

    private static T BindSection<T>(
        IConfiguration configuration,
        string sectionName,
        Func<T> createDefault,
        Func<T, IReadOnlyList<string>> validate,
        List<string> problems)
        where T : class
    {
        try
        {
            var value = configuration.GetSection(sectionName).Get<T>() ?? createDefault();
            var errors = validate(value);

            if (errors.Count == 0)
            {
                return value;
            }

            problems.Add($"{sectionName}: {string.Join(" ", errors)}");
        }
        catch (InvalidOperationException exception)
        {
            problems.Add($"{sectionName}: {exception.Message}");
        }

        return createDefault();
    }
}
