namespace Viernes.Core.Automation;

/// <summary>Modifier keys held while a shortcut's key is pressed.</summary>
[Flags]
public enum KeyModifiers
{
    None = 0,
    Control = 1,
    Shift = 2,
    Alt = 4,
}

/// <summary>
/// A keyboard shortcut such as Ctrl+S: modifiers plus one Windows virtual-key code. <paramref name="Display"/> is how
/// it is shown to the user.
/// </summary>
public sealed record KeyChord(KeyModifiers Modifiers, ushort VirtualKey, string Display);
