using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Viernes.App.ViewModels;
using Viernes.Application.Automation;
using Viernes.Application.Routines;
using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.Configuration;
using Viernes.Infrastructure.Windows.Automation;

namespace Viernes.App.Composition;

/// <summary>
/// Registers the Windows automation tools, the routine tools, the services they use and the confirmation prompt.
/// </summary>
internal static class AutomationSetup
{
    public static void AddAutomation(IServiceCollection services, AutomationOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton<IApplicationLauncher, ShellApplicationLauncher>();
        services.AddSingleton<IWebBrowser, DefaultWebBrowser>();
        services.AddSingleton<IVideoFinder>(provider => new YouTubeVideoFinder(provider.GetRequiredService<HttpClient>()));
        services.AddSingleton<IVolumeControl, CoreAudioVolumeControl>();
        services.AddSingleton<INetworkStatusService, WinRtNetworkStatusService>();
        services.AddSingleton<ISystemInformationService, SystemInformationService>();
        services.AddSingleton<IStartMenuReader, StartMenuReader>();
        services.AddSingleton<ISpotifyClient, SpotifyDesktopClient>();
        services.AddSingleton<ITextTyper, WindowTextTyper>();
        services.AddSingleton<IMediaController, GlobalMediaController>();
        services.AddSingleton(provider => new ApplicationCatalog(
            options, provider.GetRequiredService<IStartMenuReader>(), provider.GetRequiredService<TimeProvider>()));

        services.AddSingleton<IAssistantTool, OpenApplicationTool>();
        services.AddSingleton<IAssistantTool, CloseApplicationTool>();
        services.AddSingleton<IAssistantTool, SearchWebTool>();
        services.AddSingleton<IAssistantTool, SearchYouTubeTool>();
        services.AddSingleton<IAssistantTool, PlayOnSpotifyTool>();
        services.AddSingleton<IAssistantTool, TypeTextTool>();
        services.AddSingleton<IAssistantTool, PressKeysTool>();
        services.AddSingleton<IAssistantTool, MediaControlTool>();
        services.AddSingleton<IAssistantTool, OpenUrlTool>();
        services.AddSingleton<IAssistantTool, SetVolumeTool>();
        services.AddSingleton<IAssistantTool, ChangeVolumeTool>();
        services.AddSingleton<IAssistantTool, GetVolumeTool>();
        services.AddSingleton<IAssistantTool, MuteVolumeTool>();
        services.AddSingleton<IAssistantTool, GetWifiStatusTool>();
        services.AddSingleton<IAssistantTool, SetWifiTool>();
        services.AddSingleton<IAssistantTool, GetSystemInfoTool>();
        AddRoutines(services);
        services.AddSingleton<ToolRegistry>();

        services.AddSingleton<ConfirmationViewModel>();
        services.AddSingleton<IConfirmationPrompt>(provider => provider.GetRequiredService<ConfirmationViewModel>());
        services.AddSingleton(provider => CreateExecutor(provider, options));
        services.AddSingleton<AutomationViewModel>();
    }

    private static void AddRoutines(IServiceCollection services)
    {
        services.AddSingleton<IRoutineStore>(provider => new JsonRoutineStore(provider.GetRequiredService<UserDataPaths>().RoutinesFile));
        services.AddSingleton<RoutineBook>();
        services.AddSingleton(provider => new RecentActions(provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IAssistantTool, SaveRoutineTool>();
        services.AddSingleton<IAssistantTool, RunRoutineTool>();
        services.AddSingleton<IAssistantTool, ListRoutinesTool>();
        services.AddSingleton<IAssistantTool, DeleteRoutineTool>();
    }

    private static ToolCallExecutor CreateExecutor(IServiceProvider provider, AutomationOptions options)
    {
        var executor = new ToolCallExecutor(
            provider.GetRequiredService<ToolRegistry>(),
            provider.GetRequiredService<IConfirmationPrompt>(),
            options,
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<RecentActions>());
        var logger = provider.GetRequiredService<ILogger<ToolCallExecutor>>();

        // Only the tool, outcome and timing are logged; arguments may contain what the user said.
        executor.ToolExecuted += (_, activity) => logger.LogInformation(
            "Tool {Tool} finished as {Status} in {DurationMs} ms {Detail}",
            activity.ToolName,
            activity.Status,
            (int)activity.Duration.TotalMilliseconds,
            activity.Detail);
        return executor;
    }
}
