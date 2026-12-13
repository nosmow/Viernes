using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Packaged (Store) apps such as Calculator draw inside a frame window owned by ApplicationFrameHost, so their own
/// process has no main window. This finds those frames by the process that owns their content and asks them to close,
/// exactly as clicking X would (WM_CLOSE). Nothing is killed.
/// </summary>
internal static unsafe partial class PackagedAppWindows
{
    private const string FrameWindowClass = "ApplicationFrameWindow";
    private const uint CloseMessage = 0x0010;
    private const int ClassNameCapacity = 64;
    private const int ContinueEnumeration = 1;
    private const int StopEnumeration = 0;

    /// <summary>Sends WM_CLOSE to every visible frame showing one of <paramref name="processIds"/>; returns those frames.</summary>
    public static IReadOnlyList<nint> RequestClose(IReadOnlySet<int> processIds)
    {
        var search = new FrameSearch(processIds);
        var handle = GCHandle.Alloc(search);

        try
        {
            EnumWindows(&OnTopLevelWindow, GCHandle.ToIntPtr(handle));
        }
        finally
        {
            handle.Free();
        }

        foreach (var frame in search.Frames)
        {
            PostMessageW(frame, CloseMessage, 0, 0);
        }

        return search.Frames;
    }

    public static bool Exists(nint window) => IsWindow(window);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnTopLevelWindow(nint window, nint state)
    {
        var search = (FrameSearch)GCHandle.FromIntPtr(state).Target!;

        if (IsWindowVisible(window) && HasClass(window, FrameWindowClass))
        {
            search.ContentFound = false;
            EnumChildWindows(window, &OnChildWindow, state);

            if (search.ContentFound)
            {
                search.Frames.Add(window);
            }
        }

        return ContinueEnumeration;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnChildWindow(nint window, nint state)
    {
        var search = (FrameSearch)GCHandle.FromIntPtr(state).Target!;
        _ = GetWindowThreadProcessId(window, out var processId);

        if (search.ProcessIds.Contains((int)processId))
        {
            search.ContentFound = true;
            return StopEnumeration;
        }

        return ContinueEnumeration;
    }

    private static bool HasClass(nint window, string className)
    {
        var buffer = stackalloc char[ClassNameCapacity];
        var length = GetClassNameW(window, buffer, ClassNameCapacity);
        return new ReadOnlySpan<char>(buffer, Math.Max(length, 0)).SequenceEqual(className);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(delegate* unmanaged[Stdcall]<nint, nint, int> callback, nint state);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumChildWindows(nint parent, delegate* unmanaged[Stdcall]<nint, nint, int> callback, nint state);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out uint processId);

    [LibraryImport("user32.dll")]
    private static partial int GetClassNameW(nint window, char* buffer, int capacity);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostMessageW(nint window, uint message, nint wParam, nint lParam);

    private sealed class FrameSearch(IReadOnlySet<int> processIds)
    {
        public IReadOnlySet<int> ProcessIds { get; } = processIds;

        public List<nint> Frames { get; } = [];

        public bool ContentFound { get; set; }
    }
}
