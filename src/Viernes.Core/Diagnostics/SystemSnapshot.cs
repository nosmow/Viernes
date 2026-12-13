namespace Viernes.Core.Diagnostics;

/// <summary>
/// Hardware and operating system facts used to check the requirements of the assistant.
/// </summary>
public sealed record SystemSnapshot(
    string OperatingSystem,
    Version OperatingSystemVersion,
    bool Is64BitOperatingSystem,
    int LogicalProcessors,
    long TotalMemoryBytes);
