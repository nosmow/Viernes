namespace Viernes.Application.Diagnostics;

/// <summary>
/// Provisional minimum and recommended hardware (see the project plan; to be confirmed by measurements).
/// </summary>
public static class HardwareRequirements
{
    public const long BytesPerGigabyte = 1L << 30;

    public const int MinimumLogicalProcessors = 4;

    public const int RecommendedLogicalProcessors = 8;

    public const long MinimumMemoryBytes = 8 * BytesPerGigabyte;

    public const long RecommendedMemoryBytes = 16 * BytesPerGigabyte;

    /// <summary>Windows 10 version 22H2.</summary>
    public static Version MinimumWindowsVersion { get; } = new(10, 0, 19045);
}
