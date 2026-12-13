using System.Windows.Threading;

namespace Viernes.App.Presentation;

/// <summary>
/// <see cref="IUiDispatcher"/> backed by the WPF dispatcher of the application.
/// </summary>
internal sealed class WpfUiDispatcher : IUiDispatcher
{
    private readonly Dispatcher dispatcher = System.Windows.Application.Current.Dispatcher;

    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        dispatcher.BeginInvoke(action);
    }
}
