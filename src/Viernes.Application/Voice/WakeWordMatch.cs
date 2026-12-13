namespace Viernes.Application.Voice;

/// <summary>
/// Result of looking for the wake word. <see cref="Command"/> is what was said after it, possibly empty.
/// </summary>
public sealed record WakeWordMatch(bool Detected, string Command)
{
    public static readonly WakeWordMatch None = new(false, string.Empty);

    public bool HasCommand => Detected && Command.Length > 0;
}
