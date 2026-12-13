using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Viernes.App.Configuration;
using Viernes.App.Presentation;
using Viernes.App.ViewModels;
using Viernes.App.Views;
using Viernes.Application.Conversation;
using Viernes.Application.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.AI;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Configuration;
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

        builder.Services.AddSerilog(LoggingSetup.CreateLogger(paths.LogsDirectory), dispose: true);
        AddSettings(builder.Services, paths, settings);
        AddLanguageModel(builder.Services, settings.Ollama);
        AddPresentation(builder.Services);
        return builder.Build();
    }

    private static void AddSettings(IServiceCollection services, UserDataPaths paths, LoadedSettings settings)
    {
        services.AddSingleton(paths);
        services.AddSingleton(settings);
        services.AddSingleton(settings.Conversation);
        services.AddSingleton(settings.Assistant);
        services.AddSingleton(new UserSettingsStore(paths.SettingsFile));
    }

    private static void AddLanguageModel(IServiceCollection services, OllamaOptions ollama)
    {
        // OllamaLanguageModelService enforces its own timeout; HttpClient's default 100 s limit would cut in first.
        services.AddSingleton(_ => new HttpClient { Timeout = Timeout.InfiniteTimeSpan });
        services.AddSingleton(provider => new ReconfigurableLanguageModel(
            new OllamaLanguageModelService(provider.GetRequiredService<HttpClient>(), ollama)));
        services.AddSingleton<ILanguageModelService>(provider => provider.GetRequiredService<ReconfigurableLanguageModel>());
        services.AddSingleton<IModelSettingsManager>(provider => new OllamaModelSettingsManager(
            ollama,
            provider.GetRequiredService<HttpClient>(),
            provider.GetRequiredService<ReconfigurableLanguageModel>(),
            provider.GetRequiredService<UserSettingsStore>()));
        services.AddSingleton<ConversationService>();
        services.AddSingleton<ISystemInfoProvider, SystemInfoProvider>();
        services.AddSingleton<RequirementsChecker>();
    }

    private static void AddPresentation(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IUiDispatcher, WpfUiDispatcher>();
        services.AddSingleton<AssistantStatusViewModel>();
        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<SystemStatusViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
