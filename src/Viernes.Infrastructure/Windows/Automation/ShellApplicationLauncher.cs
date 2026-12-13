using System.ComponentModel;
using System.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Starts allowed applications through the Windows shell and closes them by asking their windows to close
/// (packaged apps through their frame window, see <see cref="PackagedAppWindows"/>).
/// Only targets from settings are used; nothing the model says is passed to the shell.
/// </summary>
public sealed class ShellApplicationLauncher : IApplicationLauncher
{
    private static readonly TimeSpan CloseWait = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ExitPollInterval = TimeSpan.FromMilliseconds(100);

    public void Launch(AllowedApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);

        try
        {
            using var process = Process.Start(new ProcessStartInfo(application.Target) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Windows could not start '{application.Name}': {exception.Message}", exception);
        }
    }

    public bool IsRunning(AllowedApplication application)
    {
        ArgumentNullException.ThrowIfNull(application);
        var processes = FindProcesses(application);
        DisposeAll(processes);
        return processes.Count > 0;
    }

    public async Task<CloseOutcome> CloseAsync(AllowedApplication application, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);
        var processes = FindProcesses(application);

        try
        {
            if (processes.Count == 0)
            {
                return CloseOutcome.NotRunning;
            }

            var windowed = processes.Where(HasMainWindow).ToList();
            windowed.ForEach(process => process.CloseMainWindow());
            var others = processes.Except(windowed).Where(process => !HasExited(process)).Select(process => process.Id).ToHashSet();
            var frames = others.Count > 0 ? PackagedAppWindows.RequestClose(others) : [];

            if (windowed.Count == 0 && frames.Count == 0)
            {
                return CloseOutcome.NoWindow;
            }

            return await WaitForCloseAsync(windowed, frames, cancellationToken).ConfigureAwait(false)
                ? CloseOutcome.Closed
                : CloseOutcome.StillOpen;
        }
        finally
        {
            DisposeAll(processes);
        }
    }

    // Packaged apps may stay suspended for a moment after their window closes, so for them the window is what counts.
    private static async Task<bool> WaitForCloseAsync(List<Process> windowed, IReadOnlyList<nint> frames, CancellationToken cancellationToken)
    {
        var deadline = Stopwatch.StartNew();
        bool IsClosed() => windowed.TrueForAll(HasExited) && !frames.Any(PackagedAppWindows.Exists);

        while (deadline.Elapsed < CloseWait)
        {
            if (IsClosed())
            {
                return true;
            }

            await Task.Delay(ExitPollInterval, cancellationToken).ConfigureAwait(false);
        }

        return IsClosed();
    }

    private static List<Process> FindProcesses(AllowedApplication application) =>
        application.ProcessNames.SelectMany(Process.GetProcessesByName).ToList();

    private static bool HasMainWindow(Process process)
    {
        try
        {
            return !process.HasExited && process.MainWindowHandle != IntPtr.Zero;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static bool HasExited(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    private static void DisposeAll(List<Process> processes) => processes.ForEach(process => process.Dispose());
}
