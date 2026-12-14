using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Types into an application's window, as the keyboard would.
/// </summary>
public interface ITextTyper
{
    /// <summary>Brings the application's window to the front, waiting for it to appear, then types <paramref name="text"/>.
    /// Only characters are typed: never Enter or shortcuts.</summary>
    Task<TypingOutcome> TypeAsync(AllowedApplication application, string text, CancellationToken cancellationToken);

    /// <summary>Brings the application's window to the front, waiting for it to appear, then presses <paramref name="chord"/> once.</summary>
    Task<TypingOutcome> PressAsync(AllowedApplication application, KeyChord chord, CancellationToken cancellationToken);
}
