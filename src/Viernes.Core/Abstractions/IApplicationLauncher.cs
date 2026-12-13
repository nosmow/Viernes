using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Opens and closes applications from the allow list only.
/// </summary>
public interface IApplicationLauncher
{
    /// <exception cref="InvalidOperationException">Windows could not start the application.</exception>
    void Launch(AllowedApplication application);

    bool IsRunning(AllowedApplication application);

    /// <summary>Asks the application's windows to close, as clicking X would; never kills processes.</summary>
    Task<CloseOutcome> CloseAsync(AllowedApplication application, CancellationToken cancellationToken);
}
