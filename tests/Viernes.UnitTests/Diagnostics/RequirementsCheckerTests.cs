using Viernes.Application.Diagnostics;
using Viernes.Core.Diagnostics;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Diagnostics;

public sealed class RequirementsCheckerTests
{
    private const long Gigabyte = HardwareRequirements.BytesPerGigabyte;

    [Theory]
    [InlineData(2, CheckStatus.Failed)]
    [InlineData(4, CheckStatus.Warning)]
    [InlineData(8, CheckStatus.Passed)]
    public void CheckProcessor_ClassifiesThreadCount(int threads, CheckStatus expected) =>
        Assert.Equal(expected, RequirementsChecker.CheckProcessor(Snapshot() with { LogicalProcessors = threads }).Status);

    [Theory]
    [InlineData(4.0, CheckStatus.Failed)]
    [InlineData(7.8, CheckStatus.Warning)] // An 8 GB computer reports a little less than 8 GB.
    [InlineData(15.7, CheckStatus.Passed)]
    public void CheckMemory_ToleratesMemoryReservedByHardware(double gigabytes, CheckStatus expected)
    {
        var check = RequirementsChecker.CheckMemory(Snapshot() with { TotalMemoryBytes = (long)(gigabytes * Gigabyte) });

        Assert.Equal(expected, check.Status);
    }

    [Fact]
    public void CheckOperatingSystem_RejectsVersionsOlderThanWindows10_22H2()
    {
        var check = RequirementsChecker.CheckOperatingSystem(Snapshot() with { OperatingSystemVersion = new Version(10, 0, 17763) });

        Assert.Equal(CheckStatus.Failed, check.Status);
    }

    [Fact]
    public async Task CheckAsync_ReportsModelAvailabilityAndName()
    {
        var model = new ScriptedLanguageModel("qwen3:4b-instruct") { Availability = ModelAvailability.ModelMissing };
        var checker = new RequirementsChecker(new FakeSystemInfoProvider(), model);

        var report = await checker.CheckAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModelAvailability.ModelMissing, report.ModelAvailability);
        Assert.Equal("qwen3:4b-instruct", report.ModelName);
        var modelCheck = Assert.Single(report.Checks, check => check.Kind == RequirementKind.LanguageModel);
        Assert.Equal(CheckStatus.Failed, modelCheck.Status);
        Assert.All(report.Checks.Where(check => check.Kind != RequirementKind.LanguageModel), check => Assert.Equal(CheckStatus.Passed, check.Status));
    }

    private static SystemSnapshot Snapshot() => new FakeSystemInfoProvider().Snapshot;
}
