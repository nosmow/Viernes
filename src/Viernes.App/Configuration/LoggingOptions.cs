using Serilog.Events;

namespace Viernes.App.Configuration;

/// <summary>
/// Log detail, bound from the "Logging" section. Debug adds timings of each step; it never adds conversation text.
/// </summary>
public sealed class LoggingOptions
{
    public const string SectionName = "Logging";

    private static readonly LogEventLevel[] AllowedLevels =
        [LogEventLevel.Debug, LogEventLevel.Information, LogEventLevel.Warning, LogEventLevel.Error];

    public string MinimumLevel { get; set; } = nameof(LogEventLevel.Information);

    public LogEventLevel Level =>
        Enum.TryParse<LogEventLevel>(MinimumLevel, ignoreCase: true, out var level) && AllowedLevels.Contains(level)
            ? level
            : LogEventLevel.Information;

    public IReadOnlyList<string> Validate() =>
        Enum.TryParse<LogEventLevel>(MinimumLevel, ignoreCase: true, out var level) && AllowedLevels.Contains(level)
            ? []
            : ["MinimumLevel must be Debug, Information, Warning or Error."];
}
