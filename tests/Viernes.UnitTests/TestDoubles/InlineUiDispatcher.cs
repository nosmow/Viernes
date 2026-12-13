using Viernes.App.Presentation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Runs posted work immediately, so ViewModel tests are deterministic without a WPF dispatcher.
/// </summary>
internal sealed class InlineUiDispatcher : IUiDispatcher
{
    public void Post(Action action) => action();
}
