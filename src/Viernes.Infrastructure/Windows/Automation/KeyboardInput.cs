using System.Runtime.InteropServices;
using Viernes.Core.Automation;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Win32 calls to bring a window to the front and send key presses to it: Unicode characters, or one shortcut
/// built from Ctrl, Shift, Alt and a virtual key.
/// </summary>
internal static unsafe partial class KeyboardInput
{
    private const uint KeyboardInputType = 1;
    private const uint UnicodeFlag = 0x0004;
    private const uint KeyUpFlag = 0x0002;
    private const uint ExtendedFlag = 0x0001;
    private const ushort ControlKey = 0x11;
    private const ushort ShiftKey = 0x10;
    private const ushort AltKey = 0x12;
    private const int RestoreCommand = 9;

    public static bool IsVisible(nint window) => IsWindowVisible(window);

    public static bool IsInFront(nint window) => GetForegroundWindow() == window;

    /// <summary>Restores and activates the window. Windows only allows this right after user input, so a lone Alt tap is
    /// sent first if the plain request is refused.</summary>
    public static bool BringToFront(nint window)
    {
        if (IsIconic(window))
        {
            ShowWindow(window, RestoreCommand);
        }

        if (SetForegroundWindow(window) && IsInFront(window))
        {
            return true;
        }

        Span<Input> alt = [Key(AltKey, 0, 0), Key(AltKey, 0, KeyUpFlag)];
        Send(alt);
        return SetForegroundWindow(window) && IsInFront(window);
    }

    public static void TypeUnicode(ReadOnlySpan<char> characters)
    {
        Span<Input> inputs = stackalloc Input[characters.Length * 2];

        for (var index = 0; index < characters.Length; index++)
        {
            inputs[index * 2] = Key(0, characters[index], UnicodeFlag);
            inputs[(index * 2) + 1] = Key(0, characters[index], UnicodeFlag | KeyUpFlag);
        }

        Send(inputs);
    }

    /// <summary>Presses the modifiers, taps <paramref name="virtualKey"/> and releases everything, in one atomic batch.</summary>
    public static void PressChord(KeyModifiers modifiers, ushort virtualKey)
    {
        Span<ushort> held = stackalloc ushort[3];
        var count = 0;

        if (modifiers.HasFlag(KeyModifiers.Control))
        {
            held[count++] = ControlKey;
        }

        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            held[count++] = ShiftKey;
        }

        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            held[count++] = AltKey;
        }

        Span<Input> inputs = stackalloc Input[(count * 2) + 2];
        var extended = IsExtended(virtualKey) ? ExtendedFlag : 0;

        for (var index = 0; index < count; index++)
        {
            inputs[index] = Key(held[index], 0, 0);
            inputs[inputs.Length - 1 - index] = Key(held[index], 0, KeyUpFlag);
        }

        inputs[count] = Key(virtualKey, 0, extended);
        inputs[count + 1] = Key(virtualKey, 0, extended | KeyUpFlag);
        Send(inputs);
    }

    // Navigation keys share scan codes with the numeric keypad; the extended flag picks the dedicated keys.
    private static bool IsExtended(ushort virtualKey) => virtualKey is >= 0x21 and <= 0x28 or 0x2E;

    private static Input Key(ushort virtualKey, ushort scan, uint flags) =>
        new() { Type = KeyboardInputType, Data = new InputData { Keyboard = new KeyboardData { VirtualKey = virtualKey, Scan = scan, Flags = flags } } };

    private static void Send(Span<Input> inputs)
    {
        fixed (Input* pointer = inputs)
        {
            _ = SendInput((uint)inputs.Length, pointer, sizeof(Input));
        }
    }

    [LibraryImport("user32.dll")]
    private static partial uint SendInput(uint count, Input* inputs, int size);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindow(nint window, int command);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputData Data;
    }

    // Sized like the largest member of the native union (MOUSEINPUT), so sizeof(Input) matches the native INPUT.
    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)]
        public MouseData Mouse;

        [FieldOffset(0)]
        public KeyboardData Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseData
    {
        public int X;
        public int Y;
        public uint Wheel;
        public uint Flags;
        public uint Time;
        public nint Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardData
    {
        public ushort VirtualKey;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nint Extra;
    }
}
