using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Reads processor, memory, fixed drives, battery and uptime through Win32 and .NET APIs (no WMI, no administrator rights).
/// </summary>
public sealed class SystemInformationService : ISystemInformationService
{
    private const string ProcessorKey = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";
    private const string ProcessorNameValue = "ProcessorNameString";
    private const int FirstWindows11Build = 22000;
    private static readonly TimeSpan CpuSampleInterval = TimeSpan.FromMilliseconds(250);

    public async Task<SystemInformation> GetAsync(CancellationToken cancellationToken)
    {
        var processorUsage = await SampleProcessorUsageAsync(cancellationToken).ConfigureAwait(false);
        var memory = ReadMemory();
        var (batteryPercent, isCharging) = ReadBattery();

        return new SystemInformation(
            ReadProcessorName(),
            Environment.ProcessorCount,
            processorUsage,
            (long)memory.TotalPhysical,
            (long)memory.AvailablePhysical,
            ReadDrives(),
            batteryPercent,
            isCharging,
            TimeSpan.FromMilliseconds(Environment.TickCount64),
            DescribeWindows());
    }

    private static async Task<double> SampleProcessorUsageAsync(CancellationToken cancellationToken)
    {
        var (idleBefore, busyBefore) = ReadProcessorTimes();
        await Task.Delay(CpuSampleInterval, cancellationToken).ConfigureAwait(false);
        var (idleAfter, busyAfter) = ReadProcessorTimes();
        var total = busyAfter - busyBefore;
        return total <= 0 ? 0 : Math.Clamp(100.0 * (total - (idleAfter - idleBefore)) / total, 0, 100);
    }

    // Kernel time already includes idle time, so kernel + user is the total.
    private static (long Idle, long Total) ReadProcessorTimes() =>
        NativeMethods.GetSystemTimes(out var idle, out var kernel, out var user)
            ? (idle, kernel + user)
            : throw new InvalidOperationException("GetSystemTimes failed.", new Win32Exception(Marshal.GetLastPInvokeError()));

    private static NativeMethods.MemoryStatus ReadMemory()
    {
        var status = new NativeMethods.MemoryStatus { Length = (uint)Marshal.SizeOf<NativeMethods.MemoryStatus>() };
        return NativeMethods.GlobalMemoryStatusEx(ref status)
            ? status
            : throw new InvalidOperationException("GlobalMemoryStatusEx failed.", new Win32Exception(Marshal.GetLastPInvokeError()));
    }

    private static (int? Percent, bool? IsCharging) ReadBattery()
    {
        if (!NativeMethods.GetSystemPowerStatus(out var power)
            || (power.BatteryFlag & NativeMethods.NoSystemBattery) != 0
            || power.BatteryFlag == NativeMethods.UnknownBatteryStatus
            || power.BatteryLifePercent == NativeMethods.UnknownBatteryPercent)
        {
            return (null, null);
        }

        return (power.BatteryLifePercent, (power.BatteryFlag & NativeMethods.BatteryCharging) != 0);
    }

    private static DriveUsage[] ReadDrives() =>
        DriveInfo.GetDrives()
            .Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady)
            .Select(drive => new DriveUsage(drive.Name.TrimEnd('\\'), drive.TotalSize, drive.AvailableFreeSpace))
            .ToArray();

    private static string ReadProcessorName()
    {
        using var key = Registry.LocalMachine.OpenSubKey(ProcessorKey);
        return (key?.GetValue(ProcessorNameValue) as string)?.Trim()
            ?? Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")
            ?? "?";
    }

    private static string DescribeWindows()
    {
        var build = Environment.OSVersion.Version.Build;
        var edition = build >= FirstWindows11Build ? 11 : 10;
        return $"Windows {edition} (compilación {build})";
    }
}
