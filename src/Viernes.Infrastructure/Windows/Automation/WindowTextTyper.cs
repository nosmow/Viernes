using System.Diagnostics;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Types into an application's main window with simulated Unicode key presses, or presses one shortcut in it. Before
/// every few characters it checks that the window is still in front, so keys never land in another window if the user
/// switches.
/// </summary>
public sealed class WindowTextTyper : ITextTyper
{
    private const int CharactersPerBatch = 16;
    private static readonly TimeSpan WindowWait = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan NewWindowSettle = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan FocusSettle = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan BatchPause = TimeSpan.FromMilliseconds(15);

    public async Task<TypingOutcome> TypeAsync(AllowedApplication application, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(text);

        var (window, failure) = await FocusAsync(application, cancellationToken).ConfigureAwait(false);

        if (failure is { } outcome)
        {
            return outcome;
        }

        for (var start = 0; start < text.Length; start += CharactersPerBatch)
        {
            if (!KeyboardInput.IsInFront(window))
            {
                return TypingOutcome.Interrupted;
            }

            KeyboardInput.TypeUnicode(text.AsSpan(start, Math.Min(CharactersPerBatch, text.Length - start)));
            await Task.Delay(BatchPause, cancellationToken).ConfigureAwait(false);
        }

        return TypingOutcome.Typed;
    }

    public async Task<TypingOutcome> PressAsync(AllowedApplication application, KeyChord chord, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(chord);

        var (window, failure) = await FocusAsync(application, cancellationToken).ConfigureAwait(false);

        if (failure is { } outcome)
        {
            return outcome;
        }

        if (!KeyboardInput.IsInFront(window))
        {
            return TypingOutcome.Interrupted;
        }

        KeyboardInput.PressChord(chord.Modifiers, chord.VirtualKey);
        return TypingOutcome.Typed;
    }

    // Waits for the window, brings it to the front and lets it settle; on failure returns why.
    private static async Task<(nint Window, TypingOutcome? Failure)> FocusAsync(AllowedApplication application, CancellationToken cancellationToken)
    {
        var (window, waited) = await WaitForWindowAsync(application, cancellationToken).ConfigureAwait(false);

        if (window == 0)
        {
            return (0, TypingOutcome.NoWindow);
        }

        if (waited)
        {
            await Task.Delay(NewWindowSettle, cancellationToken).ConfigureAwait(false);
        }

        if (!KeyboardInput.BringToFront(window))
        {
            return (window, TypingOutcome.NotFocused);
        }

        await Task.Delay(FocusSettle, cancellationToken).ConfigureAwait(false);
        return (window, null);
    }

    private static async Task<(nint Window, bool Waited)> WaitForWindowAsync(AllowedApplication application, CancellationToken cancellationToken)
    {
        var clock = Stopwatch.StartNew();

        while (true)
        {
            var window = FindMainWindow(application);

            if (window != 0 || clock.Elapsed >= WindowWait)
            {
                return (window, clock.Elapsed > PollInterval);
            }

            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
        }
    }

    private static nint FindMainWindow(AllowedApplication application)
    {
        foreach (var name in application.ProcessNames)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    var window = MainWindowOf(process);

                    if (window != 0 && KeyboardInput.IsVisible(window))
                    {
                        return window;
                    }
                }
            }
        }

        return 0;
    }

    private static nint MainWindowOf(Process process)
    {
        try
        {
            return process.HasExited ? 0 : process.MainWindowHandle;
        }
        catch (InvalidOperationException)
        {
            return 0;
        }
    }
}
