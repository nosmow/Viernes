using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Viernes.App.Interop;

/// <summary>
/// Asks Windows to draw a dark title bar so the native frame matches the dark theme.
/// </summary>
internal static partial class DarkTitleBar
{
    // DWMWA_USE_IMMERSIVE_DARK_MODE, documented for Windows 10 20H1 (build 19041) and later.
    private const int UseImmersiveDarkModeAttribute = 20;

    public static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;

        if (handle == IntPtr.Zero)
        {
            return;
        }

        var enabled = 1;
        // Purely cosmetic: a failure (HRESULT) leaves the default title bar, so the result is ignored.
        _ = DwmSetWindowAttribute(handle, UseImmersiveDarkModeAttribute, ref enabled, sizeof(int));
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
}
