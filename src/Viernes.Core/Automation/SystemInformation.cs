namespace Viernes.Core.Automation;

/// <summary>
/// Live usage figures of the computer. Battery fields are null on desktops.
/// </summary>
public sealed record SystemInformation(
    string ProcessorName,
    int LogicalProcessors,
    double ProcessorUsagePercent,
    long TotalMemoryBytes,
    long AvailableMemoryBytes,
    IReadOnlyList<DriveUsage> Drives,
    int? BatteryPercent,
    bool? IsCharging,
    TimeSpan Uptime,
    string OperatingSystem);

/// <summary>Size and free space of a fixed drive.</summary>
public sealed record DriveUsage(string Name, long TotalBytes, long FreeBytes);
