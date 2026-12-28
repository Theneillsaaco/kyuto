using System.Runtime.InteropServices;
using Kyuto.Core;

namespace Kyuto.App.Services;

/// <summary>
/// Qt Bridge does not expose QGuiApplication::setQuitOnLastWindowClosed, so it is called straight from libQt6Gui
/// (a static member function: no object needed). While the tray keeps the player alive, hiding the window must not
/// end the app, and this replaces the 1x1 helper window that tiling Wayland compositors show as an empty window.
/// If the symbol is not found (another Qt build) it returns false and Main.qml falls back to that helper window.
/// </summary>
internal static partial class QtApp
{
    /// <summary>True: the app keeps running when its last window is hidden. False: Qt's default (it quits).</summary>
    public static bool HoldWithoutWindows(bool hold)
    {
        try
        {
            SetQuitOnLastWindowClosed(!hold);
            return true;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Log.Warn("app", "cannot change quitOnLastWindowClosed, the helper window is used instead", ex);
            return false;
        }
    }

    [LibraryImport("libQt6Gui.so.6", EntryPoint = "_ZN15QGuiApplication25setQuitOnLastWindowClosedEb")]
    private static partial void SetQuitOnLastWindowClosed([MarshalAs(UnmanagedType.U1)] bool quit);
}
