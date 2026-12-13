using Viernes.App.ViewModels;
using Viernes.Core.Assistant;

namespace Viernes.UnitTests.ViewModels;

public sealed class AssistantStatusViewModelTests
{
    [Fact]
    public void ShowError_ForFailedOperation_TurnsStateToError()
    {
        var status = new AssistantStatusViewModel();

        status.ShowError("Falló", operationFailed: true);

        Assert.Equal((AssistantState.Error, "Algo salió mal", true), (status.State, status.StateLabel, status.HasError));
    }

    [Fact]
    public void DismissError_ClearsBannerAndReturnsToIdle()
    {
        var status = new AssistantStatusViewModel();
        status.ShowError("Falló", operationFailed: true);

        status.DismissErrorCommand.Execute(null);

        Assert.Equal((AssistantState.Idle, false), (status.State, status.HasError));
        Assert.False(status.DismissErrorCommand.CanExecute(null));
    }

    [Fact]
    public void ShowError_ForWarning_KeepsCurrentState()
    {
        var status = new AssistantStatusViewModel { State = AssistantState.Responding };

        status.ShowError("Aviso", operationFailed: false);

        Assert.Equal(AssistantState.Responding, status.State);
    }
}
