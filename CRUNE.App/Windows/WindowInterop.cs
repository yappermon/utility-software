using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace CRUNE.App.Windows;

internal static class WindowInterop
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint FindWindow(string? className, string? windowName);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(nint owner, string text, string caption, uint type);

    internal static nint GetHandle(Window window) => WindowNative.GetWindowHandle(window);

    internal static bool TryRestoreExisting(string title)
    {
        var window = FindWindow(null, title);
        if (window == 0)
            return false;
        ShowWindow(window, 9);
        SetForegroundWindow(window);
        return true;
    }

    internal static void ShowMessage(string message, string caption, bool warning = false) =>
        MessageBox(0, message, caption, warning ? 0x30u : 0x40u);
}
