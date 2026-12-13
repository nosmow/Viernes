using Viernes.Application.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Core.Diagnostics;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Returns a fixed snapshot; defaults to a computer that meets every recommendation.
/// </summary>
internal sealed class FakeSystemInfoProvider : ISystemInfoProvider
{
    public SystemSnapshot Snapshot { get; set; } = new(
        "Microsoft Windows 10.0.26100",
        new Version(10, 0, 26100),
        Is64BitOperatingSystem: true,
        LogicalProcessors: 16,
        TotalMemoryBytes: 32 * HardwareRequirements.BytesPerGigabyte);

    public SystemSnapshot GetSnapshot() => Snapshot;
}
