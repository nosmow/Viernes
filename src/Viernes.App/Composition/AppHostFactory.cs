using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Viernes.App.Configuration;
using Viernes.App.Presentation;
using Viernes.App.ViewModels;
using Viernes.App.Views;
using Viernes.Application.Conversation;
using Viernes.Application.Diagnostics;
using Viernes.Application.LanguageModel;
using Viernes.Application.Setup;
using Viernes.Application.Voice;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.AI;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Setup;
using Viernes.Infrastructure.Updates;
using Viernes.Infrastructure.Voice.Audio;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;
using Viernes.Infrastructure.Windows;

namespace Viernes.App.Composition;

/// <summary>
/// Composition root: wires every layer into one generic host.
/// </summary>
internal static class AppHostFactory
{
    public static IHost Create(UserDataPaths paths, LoadedSettings settings)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "Viernes",
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSerilog(LoggingSetup.CreateLogger(paths.LogsDirectory, settings.Logging.Level), dispose: true);
        AddSettings(builder.Services, paths, settings);
        AddLanguageModel(builder.Services, settings.Ollama);
        AddVoice(builder.Services, paths, settings);
        AutomationSetup.AddAutomation(builder.Services, settings.Automation);
        AddSetup(builder.Services, settings);
        AddPresentation(builder.Services);
        return builder.Build();
    }

    private static void AddSettings(IServiceCollection services, UserDataPaths paths, LoadedSettings settings)
    {
        services.AddSingleton(paths);
        services.AddSingleton(settings);
        services.AddSingleton(settings.Conversation);
        services.AddSingleton(settings.Assistant);
        services.AddSingleton(settings.Voice);
        services.AddSingleton(new UserSettingsStore(paths.SettingsFile));
        services.AddSingleton(settings.Appearance);
        services.AddSingleton<ThemeManager>();
        services.AddSingleton<AppearanceViewModel>();
    }

    private static void AddLanguageModel(IServiceCollection services, OllamaOptions ollama)
    {
        // OllamaLanguageModelService enforces its own timeout; HttpClient's default 100 s limit would cut in first.
        services.AddSingleton(_ => new HttpClient { Timeout = Timeout.InfiniteTimeSpan });
        services.AddSingleton(provider => new ReconfigurableLanguageModel(
            new OllamaLanguageModelService(provider.GetRequiredService<HttpClient>(), ollama)));
        services.AddSingleton<ILanguageModelService>(provider => provider.GetRequiredService<ReconfigurableLanguageModel>());
        services.AddSingleton(provider => new OllamaModelSettingsManager(
            ollama,
            provider.GetRequiredService<HttpClient>(),
            provider.GetRequiredService<ReconfigurableLanguageModel>(),
            provider.GetRequiredService<UserSettingsStore>()));
        services.AddSingleton<IModelSettingsManager>(provider => provider.GetRequiredService<OllamaModelSettingsManager>());
        services.AddSingleton<IModelResidency>(provider => new OllamaModelResidency(
            provider.GetRequiredService<HttpClient>(),
            () => provider.GetRequiredService<OllamaModelSettingsManager>().Options));
        services.AddSingleton(provider => new ModelLifetime(
            provider.GetRequiredService<IModelResidency>(),
            ollama,
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ModelLifetime>>()));
        services.AddSingleton<IModelServerLauncher, OllamaServerLauncher>();
        services.AddSingleton(provider => new ModelServerStarter(
            provider.GetRequiredService<ILanguageModelService>(),
            provider.GetRequiredService<IModelServerLauncher>(),
            ollama.StartAutomatically,
            TimeProvider.System));
        services.AddSingleton<ConversationService>();
        services.AddSingleton<ISystemInfoProvider, SystemInfoProvider>();
        services.AddSingleton<RequirementsChecker>();
    }

    private static void AddVoice(IServiceCollection services, UserDataPaths paths, LoadedSettings settings)
    {
        services.AddSingleton<IAudioCapture, NAudioCapture>();
        services.AddSingleton<IAudioPlayback, NAudioPlayback>();
        services.AddSingleton<ISpeechRecognizer>(_ => new WhisperSpeechRecognizer(settings.Whisper, paths.WhisperModelsDirectory));
        services.AddSingleton<ISpeechSynthesizer>(_ => new PiperSpeechSynthesizer(settings.Piper, paths.PiperDirectory, paths.VoicesDirectory));
        services.AddSingleton<VoiceListener>();
        services.AddSingleton<SpeechResponder>();
        services.AddSingleton<VoiceRequirementsChecker>();
    }

    private static void AddSetup(IServiceCollection services, LoadedSettings settings)
    {
        // A separate client: downloads must not follow redirects on their own (each hop is checked).
        services.AddSingleton(_ => new HttpAssetDownloader(HttpAssetDownloader.CreateClient()));
        services.AddSingleton<IAssetInstaller, AssetInstaller>();
        services.AddSingleton<VoiceSetup>();
        services.AddSingleton<ILanguageModelInstaller>(provider => new OllamaModelInstaller(
            provider.GetRequiredService<HttpClient>(),
            () => provider.GetRequiredService<OllamaModelSettingsManager>().Options.BaseUrl));
        services.AddSingleton(settings.Updates);
        services.AddSingleton<IApplicationUpdater, VelopackApplicationUpdater>();
        services.AddSingleton<DataWipeRequest>();
        services.AddSingleton<IConfirmDialog, MessageBoxConfirmDialog>();
        services.AddTransient<ModelSetupViewModel>();
        services.AddTransient<VoiceSetupViewModel>();
        services.AddTransient<SetupViewModel>();
        services.AddTransient<SetupWindow>();
        services.AddSingleton<Func<SetupWindow>>(provider => provider.GetRequiredService<SetupWindow>);
        services.AddSingleton<AboutViewModel>();
    }

    private static void AddPresentation(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IUiDispatcher, WpfUiDispatcher>();
        services.AddSingleton<AssistantStatusViewModel>();
        services.AddSingleton<ReplySpeaker>();
        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<VoiceViewModel>();
        services.AddSingleton<VoiceSettingsViewModel>();
        services.AddSingleton<VoiceAnswerRouter>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<SystemStatusViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
