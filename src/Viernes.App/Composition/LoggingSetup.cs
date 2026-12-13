using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Viernes.App.Composition;

/// <summary>
/// Structured JSON logs in the user's data folder, rotated daily and limited in size.
/// Conversation text is never logged; only events, timings and error kinds.
/// </summary>
internal static class LoggingSetup
{
    private const string LogFileName = "viernes-.log";
    private const int RetainedFileCount = 7;
    private const long FileSizeLimitBytes = 10L * 1024 * 1024;

    public static ILogger CreateLogger(string logsDirectory, LogEventLevel minimumLevel = LogEventLevel.Information) =>
        new LoggerConfiguration()
            .MinimumLevel.Is(minimumLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                new CompactJsonFormatter(),
                Path.Combine(logsDirectory, LogFileName),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: RetainedFileCount,
                fileSizeLimitBytes: FileSizeLimitBytes,
                rollOnFileSizeLimit: true)
            .CreateLogger();
}
