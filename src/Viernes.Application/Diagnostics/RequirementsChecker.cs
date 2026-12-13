using System.Globalization;
using Viernes.Core.Abstractions;
using Viernes.Core.Diagnostics;
using Viernes.Core.LanguageModel;

namespace Viernes.Application.Diagnostics;

/// <summary>
/// Compares this computer and the local language model against the requirements of the assistant.
/// </summary>
public sealed class RequirementsChecker
{
    // Windows reports slightly less than the installed RAM (memory reserved by hardware), so 8 GB shows as ~7.8 GB.
    private const double ReportedMemoryTolerance = 0.9;

    private readonly ISystemInfoProvider systemInfo;
    private readonly ILanguageModelService languageModel;

    public RequirementsChecker(ISystemInfoProvider systemInfo, ILanguageModelService languageModel)
    {
        ArgumentNullException.ThrowIfNull(systemInfo);
        ArgumentNullException.ThrowIfNull(languageModel);
        this.systemInfo = systemInfo;
        this.languageModel = languageModel;
    }

    public async Task<RequirementsReport> CheckAsync(CancellationToken cancellationToken)
    {
        var snapshot = systemInfo.GetSnapshot();
        var modelName = languageModel.ModelName;
        var availability = await languageModel.CheckAvailabilityAsync(cancellationToken).ConfigureAwait(false);

        RequirementCheck[] checks =
        [
            CheckOperatingSystem(snapshot),
            CheckProcessor(snapshot),
            CheckMemory(snapshot),
            CheckLanguageModel(availability, modelName),
        ];

        return new RequirementsReport(checks, availability, modelName);
    }

    public static RequirementCheck CheckOperatingSystem(SystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var supported = snapshot.Is64BitOperatingSystem
            && snapshot.OperatingSystemVersion >= HardwareRequirements.MinimumWindowsVersion;

        return new RequirementCheck(
            RequirementKind.OperatingSystem,
            supported ? CheckStatus.Passed : CheckStatus.Failed,
            snapshot.OperatingSystem);
    }

    public static RequirementCheck CheckProcessor(SystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var status = Classify(
            snapshot.LogicalProcessors,
            HardwareRequirements.MinimumLogicalProcessors,
            HardwareRequirements.RecommendedLogicalProcessors);

        return new RequirementCheck(
            RequirementKind.Processor,
            status,
            snapshot.LogicalProcessors.ToString(CultureInfo.InvariantCulture));
    }

    public static RequirementCheck CheckMemory(SystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var status = Classify(
            snapshot.TotalMemoryBytes,
            (long)(HardwareRequirements.MinimumMemoryBytes * ReportedMemoryTolerance),
            (long)(HardwareRequirements.RecommendedMemoryBytes * ReportedMemoryTolerance));
        var gigabytes = (double)snapshot.TotalMemoryBytes / HardwareRequirements.BytesPerGigabyte;

        return new RequirementCheck(RequirementKind.Memory, status, gigabytes.ToString("0.#", CultureInfo.InvariantCulture));
    }

    public static RequirementCheck CheckLanguageModel(ModelAvailability availability, string modelName)
    {
        var status = availability == ModelAvailability.Ready ? CheckStatus.Passed : CheckStatus.Failed;
        return new RequirementCheck(RequirementKind.LanguageModel, status, modelName);
    }

    private static CheckStatus Classify(long value, long minimum, long recommended) =>
        value < minimum ? CheckStatus.Failed
        : value < recommended ? CheckStatus.Warning
        : CheckStatus.Passed;
}
