using System.Runtime.InteropServices;
using Viernes.Core.Abstractions;
using Viernes.Core.Diagnostics;

namespace Viernes.Infrastructure.Windows;

/// <summary>
/// Reads hardware facts through .NET runtime APIs only (no WMI, no administrator rights).
/// </summary>
public sealed class SystemInfoProvider : ISystemInfoProvider
{
    public SystemSnapshot GetSnapshot() =>
        new(
            RuntimeInformation.OSDescription,
            Environment.OSVersion.Version,
            Environment.Is64BitOperatingSystem,
            Environment.ProcessorCount,
            GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);
}
