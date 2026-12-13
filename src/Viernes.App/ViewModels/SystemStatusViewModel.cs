using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Viernes.App.Presentation;
using Viernes.Application.Diagnostics;
using Viernes.Core.LanguageModel;

namespace Viernes.App.ViewModels;

/// <summary>
/// System status panel: hardware requirements and whether the configured model is ready to answer.
/// </summary>
public sealed partial class SystemStatusViewModel : ObservableObject
{
    private readonly RequirementsChecker checker;
    private readonly VoiceRequirementsChecker voiceChecker;
    private readonly AssistantStatusViewModel status;
    private readonly TimeProvider timeProvider;
    private string? lastModelProblem;

    public SystemStatusViewModel(
        RequirementsChecker checker,
        VoiceRequirementsChecker voiceChecker,
        AssistantStatusViewModel status,
        TimeProvider timeProvider)
    {
        this.checker = checker;
        this.voiceChecker = voiceChecker;
        this.status = status;
        this.timeProvider = timeProvider;
    }

    public ObservableCollection<RequirementItemViewModel> Checks { get; } = [];

    [ObservableProperty]
    public partial string ModelName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsModelReady { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? LastChecked { get; set; }

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var report = await checker.CheckAsync(cancellationToken);
        Checks.Clear();

        foreach (var check in report.Checks.Concat(voiceChecker.Check()))
        {
            Checks.Add(new RequirementItemViewModel(
                UserMessages.RequirementLabel(check.Kind),
                UserMessages.RequirementDetail(check),
                check.Status,
                UserMessages.StatusLabel(check.Status)));
        }

        ModelName = report.ModelName;
        IsModelReady = report.ModelAvailability == ModelAvailability.Ready;
        LastChecked = timeProvider.GetLocalNow();
        ReportModelProblem(report);
    }

    private void ReportModelProblem(RequirementsReport report)
    {
        if (lastModelProblem is not null)
        {
            status.ClearError(lastModelProblem);
            lastModelProblem = null;
        }

        if (report.ModelAvailability != ModelAvailability.Ready)
        {
            lastModelProblem = UserMessages.Unavailable(report.ModelAvailability, report.ModelName);
            status.ShowError(lastModelProblem, operationFailed: false);
        }
    }
}
