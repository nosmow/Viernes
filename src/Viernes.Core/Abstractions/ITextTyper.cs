using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Types text into an application's window, as the keyboard would. Never presses Enter.
/// </summary>
public interface ITextTyper
{
    /// <summary>Brings the application's window to the front, waiting for it to appear, then types <paramref name="text"/>.</summary>
    Task<TypingOutcome> TypeAsync(AllowedApplication application, string text, CancellationToken cancellationToken);
}
