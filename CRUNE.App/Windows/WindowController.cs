using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CRUNE.App.Windows;

internal sealed class WindowController : IDisposable
{
    private const uint WmClose = 0x0010;
    private const uint WmShowWindow = 0x0018;
    private const uint WmHotkey = 0x0312;
    private const uint WmContextMenu = 0x007B;
    private const uint WmApp = 0x8000;
    private const uint WmNull = 0;
    private const uint ScClose = 0xF060;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkF8 = 0x77;
    private const uint VkF9 = 0x78;
    private const uint ToggleHotkeyId = 0x8101;
    private const uint ShowHotkeyId = 0x8102;
    private const uint TrayIconId = 1;
    private const uint NotifyMessage = WmApp + 37;
    private const uint NotifyAdd = 0;
    private const uint NotifyModify = 1;
    private const uint NotifyDelete = 2;
    private const uint NotifySetVersion = 4;
    private const uint NotifyMessageFlag = 1;
    private const uint NotifyIconFlag = 2;
    private const uint NotifyTipFlag = 4;
    private const uint NotifyInfoFlag = 0x10;
    private const uint IconImage = 1;
    private const uint LoadFromFile = 0x10;
    private const uint PopupString = 0;
    private const uint PopupSeparator = 0x800;
    private const uint PopupRightButton = 0x2;
    private const uint PopupReturnCommand = 0x100;
    private const uint PopupNoNotify = 0x80;
    private const int MenuOpen = 1;
    private const int MenuToggle = 2;
    private const int MenuExit = 3;

    private readonly SubclassProc _subclassProc;
    private readonly nint _window;
    private readonly nuint _subclassId;
    private nint _icon;
    private bool _subclassInstalled;
    private bool _trayAdded;
    private bool _f8Registered;
    private bool _f9Registered;
    private bool _visible = true;
    private bool _disposed;
    private bool _enabled;
    private string _tooltip = "CRUNE V9";

    public WindowController(nint window)
    {
        _window = window;
        _subclassId = unchecked((nuint)Guid.NewGuid().GetHashCode());
        _subclassProc = SubclassWindow;
    }

    public event Action? ToggleRequested;
    public event Action? RestoreRequested;
    public event Action? ExitRequested;
    public event Action? HideRequested;
    public event Action<string>? ErrorReported;
    public bool AllowClose { get; set; }

    public void Initialize(string iconPath)
    {
        if (!SetWindowSubclass(_window, _subclassProc, _subclassId, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not attach CRUNE window controls.");
        _subclassInstalled = true;

        _icon = LoadImage(0, iconPath, IconImage, 0, 0, LoadFromFile);
        if (_icon == 0)
            _icon = LoadImage(0, (nint)32512, IconImage, 0, 0, 0);

        var data = CreateNotifyData();
        data.Flags = NotifyMessageFlag | NotifyIconFlag | NotifyTipFlag;
        data.CallbackMessage = NotifyMessage;
        data.Icon = _icon;
        data.Tip = _tooltip;
        if (!Shell_NotifyIcon(NotifyAdd, ref data))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the CRUNE notification-area icon.");
        _trayAdded = true;
        data.Version = 0;
        Shell_NotifyIcon(NotifySetVersion, ref data);

        _f8Registered = RegisterHotKey(_window, ToggleHotkeyId, ModNoRepeat, VkF8);
        if (!_f8Registered)
            ErrorReported?.Invoke($"Could not register F8 (Win32 error {Marshal.GetLastWin32Error()}).");
        _f9Registered = RegisterHotKey(_window, ShowHotkeyId, ModNoRepeat, VkF9);
        if (!_f9Registered)
            ErrorReported?.Invoke($"Could not register F9 (Win32 error {Marshal.GetLastWin32Error()}).");
    }

    public void SetEnabledStatus(bool enabled)
    {
        _enabled = enabled;
        _tooltip = enabled
            ? "CRUNE V9 - ACTIVE | F8 pauses | F9 opens"
            : "CRUNE V9 - PAUSED | F8 resumes | F9 opens";
        ModifyTray(NotifyTipFlag, null, null);
    }

    public void ShowCloseNotice(bool enabled)
    {
        ModifyTray(NotifyInfoFlag, "CRUNE running in tray",
            enabled
                ? "Remapping remains active. Reopen CRUNE from the notification area, or choose Exit to stop it."
                : "CRUNE is in the notification area, but remapping is paused.");
    }

    public void Show()
    {
        _visible = true;
        ShowWindow(_window, 5);
        SetForegroundWindow(_window);
    }

    public void Hide()
    {
        _visible = false;
        ShowWindow(_window, 0);
        HideRequested?.Invoke();
    }

    public void ToggleVisibility()
    {
        if (_visible)
            Hide();
        else
        {
            _visible = true;
            ShowWindow(_window, 9);
            SetForegroundWindow(_window);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        var errors = new List<Exception>();
        if (_f8Registered && !UnregisterHotKey(_window, ToggleHotkeyId))
            errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not unregister F8."));
        if (_f9Registered && !UnregisterHotKey(_window, ShowHotkeyId))
            errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not unregister F9."));
        if (_trayAdded)
        {
            var data = CreateNotifyData();
            if (!Shell_NotifyIcon(NotifyDelete, ref data))
                errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not remove the notification-area icon."));
        }
        if (_subclassInstalled && !RemoveWindowSubclass(_window, _subclassProc, _subclassId))
            errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not detach CRUNE window controls."));
        if (_icon != 0 && !DestroyIcon(_icon))
            errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not release the CRUNE notification-area icon."));
        if (errors.Count > 0)
            throw new AggregateException("CRUNE window cleanup reported errors.", errors);
        GC.SuppressFinalize(this);
    }

    private nint SubclassWindow(nint window, uint message, nuint wParam, nint lParam, nuint subclassId, nuint reference)
    {
        if (message == WmHotkey)
        {
            if ((uint)wParam == ToggleHotkeyId)
                ToggleRequested?.Invoke();
            else if ((uint)wParam == ShowHotkeyId)
                ToggleVisibility();
            return 0;
        }

        if (message == WmShowWindow)
        {
            // Keep visibility in sync when the window is shown or hidden outside
            // this class (for example, a second launch restoring the hidden window).
            _visible = wParam != 0;
            return DefSubclassProc(window, message, wParam, lParam);
        }

        if (message == WmClose && !AllowClose)
        {
            ShowCloseNotice(_enabled);
            Hide();
            return 0;
        }

        if (message == WmContextMenu && window == _window)
        {
            ShowContextMenu();
            return 0;
        }

        if (message == NotifyMessage && window == _window)
        {
            var notification = unchecked((uint)lParam.ToInt64());
            if (notification is 0x0202 or 0x0203)
                RestoreRequested?.Invoke();
            else if (notification is 0x0205 or 0x007B)
                ShowContextMenu();
            return 0;
        }

        if (message == 0x0112 && ((uint)wParam & 0xFFF0) == ScClose && !AllowClose)
        {
            ShowCloseNotice(_enabled);
            Hide();
            return 0;
        }

        return DefSubclassProc(window, message, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        if (menu == 0)
        {
            ErrorReported?.Invoke($"Could not create the CRUNE tray menu (Win32 error {Marshal.GetLastWin32Error()}).");
            return;
        }

        try
        {
            EnsureMenuItem(AppendMenu(menu, PopupString, MenuOpen, "Open CRUNE V9"), "open");
            EnsureMenuItem(AppendMenu(menu, PopupString, MenuToggle,
                _enabled ? "Pause remapping (F8)" : "Resume remapping (F8)"), "toggle");
            EnsureMenuItem(AppendMenu(menu, PopupSeparator, 0, null), "separator");
            EnsureMenuItem(AppendMenu(menu, PopupString, MenuExit, "Exit CRUNE"), "exit");
            GetCursorPos(out var point);
            SetForegroundWindow(_window);
            var selected = TrackPopupMenu(menu, PopupReturnCommand | PopupNoNotify | PopupRightButton,
                point.X, point.Y, 0, _window, 0);
            PostMessage(_window, WmNull, 0, 0);
            switch (selected)
            {
                case MenuOpen: RestoreRequested?.Invoke(); break;
                case MenuToggle: ToggleRequested?.Invoke(); break;
                case MenuExit: ExitRequested?.Invoke(); break;
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private static void EnsureMenuItem(bool succeeded, string item)
    {
        if (!succeeded)
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not add the {item} command to the CRUNE tray menu.");
    }

    private void ModifyTray(uint flags, string? title, string? message)
    {
        if (!_trayAdded) return;
        var data = CreateNotifyData();
        data.Flags = flags;
        data.Tip = _tooltip;
        if (title is not null)
        {
            data.InfoTitle = title;
            data.Info = message ?? "";
            data.InfoFlags = 1;
        }
        if (!Shell_NotifyIcon(NotifyModify, ref data))
            ErrorReported?.Invoke($"Could not update the CRUNE notification-area icon (Win32 error {Marshal.GetLastWin32Error()}).");
    }

    private NotifyIconData CreateNotifyData() => new()
    {
        Size = (uint)Marshal.SizeOf<NotifyIconData>(),
        Window = _window,
        Id = TrayIconId,
        Tip = "",
        Info = "",
        InfoTitle = ""
    };

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        internal uint Size;
        internal nint Window;
        internal uint Id;
        internal uint Flags;
        internal uint CallbackMessage;
        internal nint Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] internal string Tip;
        internal uint State;
        internal uint StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] internal string Info;
        internal uint Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] internal string InfoTitle;
        internal uint InfoFlags;
        internal Guid Item;
        internal nint BalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { internal int X; internal int Y; }

    private delegate nint SubclassProc(nint window, uint message, nuint wParam, nint lParam,
        nuint subclassId, nuint reference);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(nint window, SubclassProc callback, nuint subclassId, nuint reference);

    [DllImport("comctl32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(nint window, SubclassProc callback, nuint subclassId);

    [DllImport("comctl32.dll")]
    private static extern nint DefSubclassProc(nint window, uint message, nuint wParam, nint lParam);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadImage(nint instance, string name, uint type, int width, int height, uint flags);

    [DllImport("user32.dll", EntryPoint = "LoadImageW", SetLastError = true)]
    private static extern nint LoadImage(nint instance, nint name, uint type, int width, int height, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint icon);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "AppendMenuW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AppendMenu(nint menu, uint flags, int id, string? text);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint TrackPopupMenu(nint menu, uint flags, int x, int y, int reserved, nint window, nint rect);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyMenu(nint menu);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, uint id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, uint id);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostMessage(nint window, uint message, nuint wParam, nint lParam);
}
