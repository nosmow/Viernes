using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Viernes.App.Interop;

/// <summary>
/// Asks Windows to draw a dark or light title bar so the native frame matches the current VIERNES theme.
/// </summary>
internal static partial class ThemedTitleBar
{
    // DWMWA_USE_IMMERSIVE_DARK_MODE, documented for Windows 10 20H1 (build 19041) and later.
    private const int UseImmersiveDarkModeAttribute = 20;

    /// <summary>Applies the theme of the palette in use ("IsDarkTheme" resource). Does nothing before the window has a handle.</summary>
    public static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;

        if (handle == IntPtr.Zero)
        {
            return;
        }

        var enabled = window.TryFindResource("IsDarkTheme") is true ? 1 : 0;
        // Purely cosmetic: a failure (HRESULT) leaves the default title bar, so the result is ignored.
        _ = DwmSetWindowAttribute(handle, UseImmersiveDarkModeAttribute, ref enabled, sizeof(int));
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
}
