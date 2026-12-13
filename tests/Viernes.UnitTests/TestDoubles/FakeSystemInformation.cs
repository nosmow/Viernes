using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Fixed system figures.</summary>
internal sealed class FakeSystemInformation : ISystemInformationService
{
    private const long Gigabyte = 1024L * 1024 * 1024;

    public SystemInformation Information { get; set; } = new(
        "Test CPU",
        8,
        12.4,
        16 * Gigabyte,
        6 * Gigabyte,
        [new DriveUsage("C:", 500 * Gigabyte, 200 * Gigabyte)],
        80,
        true,
        TimeSpan.FromMinutes(125),
        "Windows 11 (compilación 26300)");

    public Task<SystemInformation> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Information);
}
