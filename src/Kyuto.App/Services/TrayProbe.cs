using System.ComponentModel;
using System.Diagnostics;
using Kyuto.Core;

namespace Kyuto.App.Services;

/// <summary>
/// Whether a StatusNotifier host (the tray of the shell or the bar) is running. Qt.labs.platform's SystemTrayIcon
/// falls back to a QWidget when there is none, and a Qt Bridge app has no QApplication: the process dies with
/// "QWidget: Cannot create a QWidget without QApplication". Main.qml only creates the tray when this is true.
/// It reads the same property Qt reads (IsStatusNotifierHostRegistered), with busctl or, in a Flatpak, gdbus.
/// </summary>
internal static class TrayProbe
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(1500);

    private static readonly (string Tool, string[] Args)[] Attempts =
    [
        ("busctl", ["--user", "get-property", "org.kde.StatusNotifierWatcher", "/StatusNotifierWatcher",
            "org.kde.StatusNotifierWatcher", "IsStatusNotifierHostRegistered"]),
        ("gdbus", ["call", "--session", "--dest", "org.kde.StatusNotifierWatcher",
            "--object-path", "/StatusNotifierWatcher", "--method", "org.freedesktop.DBus.Properties.Get",
            "org.kde.StatusNotifierWatcher", "IsStatusNotifierHostRegistered"])
    ];

    public static bool HostRegistered()
    {
        foreach (var (tool, args) in Attempts)
        {
            try
            {
                var result = Process.RunAndCaptureText(tool, args, Timeout); // killed when it takes longer
                if (result.ExitStatus.Canceled)
                    continue;

                // busctl prints "b true", gdbus "(<true>,)". A failure (no watcher on the bus) means no tray.
                var found = result.ExitStatus.ExitCode == 0
                    && result.StandardOutput.Contains("true", StringComparison.OrdinalIgnoreCase);

                if (!found)
                    Log.Warn("tray", "no StatusNotifier host on the session bus: the tray icon stays off");

                return found;
            }
            catch (Exception ex) when (ex is Win32Exception or IOException or TimeoutException)
            {
                // The tool is not installed: try the next one.
            }
        }

        Log.Warn("tray", "neither busctl nor gdbus answered: the tray icon stays off");
        return false;
    }
}
