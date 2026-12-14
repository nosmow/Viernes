using Viernes.Core.Automation;

namespace Viernes.Application.Automation;

/// <summary>
/// Reads a shortcut written by the model, such as "ctrl+s", "alt+f4" or "enter", into a <see cref="KeyChord"/>. Only
/// Ctrl, Shift and Alt are accepted as modifiers (never the Windows key) and only ordinary keys: letters, digits,
/// F1-F12, Enter, Tab, Esc, Space, Backspace, Delete, Home, End, Page Up/Down and the arrows.
/// </summary>
public static class KeyChordParser
{
    private const ushort Enter = 0x0D;
    private const ushort Delete = 0x2E;
    private const ushort F4 = 0x73;
    private const ushort W = 0x57;

    private static readonly Dictionary<string, KeyModifiers> Modifiers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ctrl"] = KeyModifiers.Control, ["control"] = KeyModifiers.Control, ["ctl"] = KeyModifiers.Control,
        ["shift"] = KeyModifiers.Shift, ["mayus"] = KeyModifiers.Shift, ["mayús"] = KeyModifiers.Shift,
        ["alt"] = KeyModifiers.Alt,
    };

    private static readonly Dictionary<string, (ushort Key, string Display)> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["enter"] = (Enter, "Intro"), ["intro"] = (Enter, "Intro"), ["return"] = (Enter, "Intro"),
        ["tab"] = (0x09, "Tab"), ["esc"] = (0x1B, "Esc"), ["escape"] = (0x1B, "Esc"),
        ["space"] = (0x20, "Espacio"), ["espacio"] = (0x20, "Espacio"),
        ["backspace"] = (0x08, "Retroceso"), ["retroceso"] = (0x08, "Retroceso"),
        ["delete"] = (Delete, "Supr"), ["del"] = (Delete, "Supr"), ["supr"] = (Delete, "Supr"),
        ["home"] = (0x24, "Inicio"), ["inicio"] = (0x24, "Inicio"), ["end"] = (0x23, "Fin"), ["fin"] = (0x23, "Fin"),
        ["pageup"] = (0x21, "RePág"), ["repag"] = (0x21, "RePág"), ["pagedown"] = (0x22, "AvPág"), ["avpag"] = (0x22, "AvPág"),
        ["left"] = (0x25, "Izquierda"), ["izquierda"] = (0x25, "Izquierda"), ["up"] = (0x26, "Arriba"), ["arriba"] = (0x26, "Arriba"),
        ["right"] = (0x27, "Derecha"), ["derecha"] = (0x27, "Derecha"), ["down"] = (0x28, "Abajo"), ["abajo"] = (0x28, "Abajo"),
    };

    /// <summary>The shortcut, or null when it is empty, has an unknown or repeated part, or has no key besides modifiers.</summary>
    public static KeyChord? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var parts = text.Replace(" ", string.Empty, StringComparison.Ordinal).Split('+');
        var modifiers = KeyModifiers.None;

        foreach (var part in parts[..^1])
        {
            if (!Modifiers.TryGetValue(part, out var modifier) || modifiers.HasFlag(modifier))
            {
                return null;
            }

            modifiers |= modifier;
        }

        if (ParseKey(parts[^1]) is not { } key)
        {
            return null;
        }

        var display = string.Concat(
            modifiers.HasFlag(KeyModifiers.Control) ? "Ctrl+" : string.Empty,
            modifiers.HasFlag(KeyModifiers.Shift) ? "Mayús+" : string.Empty,
            modifiers.HasFlag(KeyModifiers.Alt) ? "Alt+" : string.Empty,
            key.Display);
        return new KeyChord(modifiers, key.Key, display);
    }

    /// <summary>Shortcuts that send, delete or close (Enter, Delete, Alt+F4, Ctrl+W), so they are confirmed first.</summary>
    public static bool IsRisky(KeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(chord);
        return chord.VirtualKey is Enter or Delete
            || (chord.VirtualKey == F4 && chord.Modifiers.HasFlag(KeyModifiers.Alt))
            || (chord.VirtualKey == W && chord.Modifiers.HasFlag(KeyModifiers.Control));
    }

    private static (ushort Key, string Display)? ParseKey(string part)
    {
        if (Named.TryGetValue(part, out var named))
        {
            return named;
        }

        if (part.Length == 1 && char.IsAsciiLetterOrDigit(part[0]))
        {
            var upper = char.ToUpperInvariant(part[0]);
            return (upper, upper.ToString());
        }

        if (part.Length is 2 or 3 && part[0] is 'f' or 'F' && int.TryParse(part[1..], out var number) && number is >= 1 and <= 12)
        {
            return ((ushort)(0x6F + number), "F" + number.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return null;
    }
}
