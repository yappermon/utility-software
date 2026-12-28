using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MouseBind
{
    public enum BindAction
    {
        Default = 0,
        LeftClick = 1,
        RightClick = 2,
        MiddleClick = 3,
        Backward = 4,
        Forward = 5,
        DoubleClick = 6,
        TripleClick = 7,
        QuadraClick = 8,
        FireHold = 9,
        Disabled = 10,
        Copy = 11,
        Paste = 12,
        Undo = 13,
        SelectAll = 14,
        Search = 15,
        CloseWindow = 16,
        ShowDesktop = 17,
        FileExplorer = 18,
        LockPC = 19,
        PlayPause = 20,
        NextTrack = 21,
        PrevTrack = 22,
        StopMedia = 23,
        VolUp = 24,
        VolDown = 25,
        Mute = 26,
        Calculator = 27,
        Browser = 28,
        CameraFlick = 29,
        CameraFlickLeft = 30,
        CameraFlickRight = 31
    }

    public enum MouseButtonId { Left, Right, Middle, XButton1, XButton2 }

    public class ActionInfo
    {
        public BindAction Action;
        public string Title;
        public string Category;
        public string Tag;
        public string Desc;

        public ActionInfo(BindAction action, string title, string category, string tag, string desc)
        {
            Action = action; Title = title; Category = category; Tag = tag; Desc = desc;
        }
    }

    internal static class ActionCatalog
    {
        public static readonly ActionInfo[] All = new ActionInfo[]
        {
            new ActionInfo(BindAction.Default, "Default", "Mouse", "STD", "Keep native button behavior"),
            new ActionInfo(BindAction.LeftClick, "Left Click", "Mouse", "LMB", "Primary mouse click"),
            new ActionInfo(BindAction.RightClick, "Right Click", "Mouse", "RMB", "Context / secondary click"),
            new ActionInfo(BindAction.MiddleClick, "Middle Click", "Mouse", "MMB", "Scroll wheel click"),
            new ActionInfo(BindAction.Backward, "Backward", "Mouse", "NAV", "Browser / Explorer back"),
            new ActionInfo(BindAction.Forward, "Forward", "Mouse", "NAV", "Browser / Explorer forward"),
            new ActionInfo(BindAction.Disabled, "Disable Button", "Mouse", "OFF", "Ignore button presses"),

            new ActionInfo(BindAction.DoubleClick, "Double Click", "Multi-Click", "2x", "Instant 2 left clicks"),
            new ActionInfo(BindAction.TripleClick, "Triple Click", "Multi-Click", "3x", "Instant 3 left clicks"),
            new ActionInfo(BindAction.QuadraClick, "Quadra Click", "Multi-Click", "4x", "Instant 4 left clicks"),
            new ActionInfo(BindAction.FireHold, "Fire Key (Hold)", "Multi-Click", "AUTO", "Rapid click while held down"),

            new ActionInfo(BindAction.Copy, "Copy", "Shortcuts", "CTRL+C", "Copy selection to clipboard"),
            new ActionInfo(BindAction.Paste, "Paste", "Shortcuts", "CTRL+V", "Paste from clipboard"),
            new ActionInfo(BindAction.Undo, "Undo", "Shortcuts", "CTRL+Z", "Undo last action"),
            new ActionInfo(BindAction.SelectAll, "Select All", "Shortcuts", "CTRL+A", "Select all content"),
            new ActionInfo(BindAction.Search, "Search", "Shortcuts", "CTRL+F", "Find inside active window"),
            new ActionInfo(BindAction.CloseWindow, "Close Window", "Shortcuts", "ALT+F4", "Close current app window"),
            new ActionInfo(BindAction.ShowDesktop, "Show Desktop", "Shortcuts", "WIN+D", "Toggle desktop view"),
            new ActionInfo(BindAction.FileExplorer, "File Explorer", "Shortcuts", "WIN+E", "Open Windows Explorer"),
            new ActionInfo(BindAction.LockPC, "Lock PC", "Shortcuts", "WIN+L", "Lock Windows immediately"),

            new ActionInfo(BindAction.PlayPause, "Play / Pause", "Media", "MEDIA", "Toggle media playback"),
            new ActionInfo(BindAction.NextTrack, "Next Track", "Media", "MEDIA", "Skip to next track"),
            new ActionInfo(BindAction.PrevTrack, "Previous Track", "Media", "MEDIA", "Go back to previous track"),
            new ActionInfo(BindAction.StopMedia, "Stop", "Media", "MEDIA", "Stop media playback"),
            new ActionInfo(BindAction.VolUp, "Volume Up", "Media", "VOL+", "Increase system volume"),
            new ActionInfo(BindAction.VolDown, "Volume Down", "Media", "VOL-", "Decrease system volume"),
            new ActionInfo(BindAction.Mute, "Mute Audio", "Media", "MUTE", "Toggle audio mute"),
            new ActionInfo(BindAction.Calculator, "Calculator", "Media", "APP", "Open Windows Calculator"),
            new ActionInfo(BindAction.Browser, "Web Browser", "Media", "APP", "Open default browser"),
            new ActionInfo(BindAction.CameraFlickLeft, "Camera Flick Left", "Macros", "← FLICK", "Turn left by the configured angle"),
            new ActionInfo(BindAction.CameraFlickRight, "Camera Flick Right", "Macros", "FLICK →", "Turn right by the configured angle")
        };
        private static readonly ActionInfo LegacyCameraFlick = new ActionInfo(BindAction.CameraFlick, "Camera Flick (legacy default)", "Macros", "FLICK", "Uses the saved default direction");

        public static ActionInfo Get(BindAction act)
        {
            if (act == BindAction.CameraFlick) return LegacyCameraFlick;
            for (int i = 0; i < All.Length; i++) if (All[i].Action == act) return All[i];
            return All[0];
        }
    }

    internal static class NativeMethods
    {
        public const int WH_MOUSE_LL = 14;
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int WM_XBUTTONUP = 0x020C;
        public const int WM_MOUSEHWHEEL = 0x020E;
        public const int WM_HOTKEY = 0x0312;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;

        public const uint MOD_NOREPEAT = 0x4000;
        public const int ERROR_INVALID_HOOK_HANDLE = 1404;
        public const int XBUTTON1 = 0x0001;
        public const int XBUTTON2 = 0x0002;
        public const int INPUT_MOUSE = 0;
        public const int INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_XDOWN = 0x0080;
        public const uint MOUSEEVENTF_XUP = 0x0100;

        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint LLKHF_INJECTED = 0x00000010;
        public const ushort VK_CONTROL = 0x11;
        public const ushort VK_MENU = 0x12;
        public const ushort VK_LWIN = 0x5B;
        public const ushort VK_A = 0x41;
        public const ushort VK_C = 0x43;
        public const ushort VK_D = 0x44;
        public const ushort VK_E = 0x45;
        public const ushort VK_F = 0x46;
        public const ushort VK_L = 0x4C;
        public const ushort VK_V = 0x56;
        public const ushort VK_Z = 0x5A;
        public const ushort VK_F4 = 0x73;
        public const uint VK_F8 = 0x77;
        public const uint VK_F9 = 0x78;

        public const ushort VK_VOLUME_MUTE = 0xAD;
        public const ushort VK_VOLUME_DOWN = 0xAE;
        public const ushort VK_VOLUME_UP = 0xAF;
        public const ushort VK_MEDIA_NEXT_TRACK = 0xB0;
        public const ushort VK_MEDIA_PREV_TRACK = 0xB1;
        public const ushort VK_MEDIA_STOP = 0xB2;
        public const ushort VK_MEDIA_PLAY_PAUSE = 0xB3;
        public const ushort VK_LAUNCH_APP2 = 0xB7;
        public const ushort VK_BROWSER_HOME = 0xAC;

        public const uint SPI_GETWHEELSCROLLLINES = 0x0068;
        public const uint SPI_SETWHEELSCROLLLINES = 0x0069;
        public const uint SPI_GETMOUSESPEED = 0x0070;
        public const uint SPI_SETMOUSESPEED = 0x0071;
        public const uint SPI_GETMOUSE = 0x0003;
        public const uint SPI_SETMOUSE = 0x0004;
        public const uint SPIF_UPDATEINIFILE = 0x01;
        public const uint SPIF_SENDCHANGE = 0x02;

        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_BORDER_COLOR = 34;
        public const int DWMWA_CAPTION_COLOR = 35;
        public const int DWMWA_TEXT_COLOR = 36;
        public const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        public static readonly UIntPtr MAGIC_EXTRA_INFO = new UIntPtr(0x4D42494EU);

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x; public int y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KBDLLHOOKSTRUCT { public uint vkCode; public uint scanCode; public uint flags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public int type; public InputUnion U; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }

        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int RegisterWindowMessage(string lpString);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint period);
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true, EntryPoint = "SetWindowsHookEx")] public static extern IntPtr SetWindowsHookExKeyboard(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] public static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void EnableModernFrame(IntPtr handle)
        {
            try
            {
                int dark = 1; DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, Marshal.SizeOf(typeof(int)));
                int round = 2; DwmSetWindowAttribute(handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, Marshal.SizeOf(typeof(int)));
                int caption = ColorTranslator.ToWin32(Color.FromArgb(46, 49, 55));
                int border = ColorTranslator.ToWin32(Color.FromArgb(95, 102, 111));
                int text = ColorTranslator.ToWin32(Color.FromArgb(232, 233, 235));
                int backdrop = 2;
                DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref caption, Marshal.SizeOf(typeof(int)));
                DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref border, Marshal.SizeOf(typeof(int)));
                DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref text, Marshal.SizeOf(typeof(int)));
                DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, Marshal.SizeOf(typeof(int)));
            }
            catch { }
        }

        public static bool SendMouseClick(uint downFlag, uint upFlag, uint mouseData)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE; inputs[0].U.mi.dwFlags = downFlag; inputs[0].U.mi.mouseData = mouseData; inputs[0].U.mi.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_MOUSE; inputs[1].U.mi.dwFlags = upFlag; inputs[1].U.mi.mouseData = mouseData; inputs[1].U.mi.dwExtraInfo = MAGIC_EXTRA_INFO;
            return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
        }

        public static bool SendCameraFlick(bool right, int angleDegrees, int mouseCountsPer360)
        {
            int angle = Math.Max(30, Math.Min(360, ((angleDegrees + 15) / 30) * 30));
            int counts = Math.Max(1, Math.Min(10000, mouseCountsPer360));
            int distance = Math.Max(1, (int)((long)counts * angle / 360));
            INPUT[] inputs = new INPUT[1];
            inputs[0].type = INPUT_MOUSE;
            inputs[0].U.mi.dx = right ? distance : -distance;
            inputs[0].U.mi.dwFlags = MOUSEEVENTF_MOVE;
            inputs[0].U.mi.dwExtraInfo = MAGIC_EXTRA_INFO;
            return SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT))) == 1;
        }

        public static bool SendMultiLeftClick(int count, int delayMs)
        {
            int safe = Math.Max(1, Math.Min(250, delayMs));
            for (int i = 0; i < count; i++)
            {
                if (!SendMouseClick(MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP, 0)) return false;
                if (i < count - 1) Thread.Sleep(safe);
            }
            return true;
        }

        public static bool SendKeyCombo(ushort modifier, ushort keyVk)
        {
            INPUT[] inputs = new INPUT[4];
            inputs[0].type = INPUT_KEYBOARD; inputs[0].U.ki.wVk = modifier; inputs[0].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_KEYBOARD; inputs[1].U.ki.wVk = keyVk; inputs[1].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[2].type = INPUT_KEYBOARD; inputs[2].U.ki.wVk = keyVk; inputs[2].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[2].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[3].type = INPUT_KEYBOARD; inputs[3].U.ki.wVk = modifier; inputs[3].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[3].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            return SendInput(4, inputs, Marshal.SizeOf(typeof(INPUT))) == 4;
        }

        public static bool SendSingleKey(ushort keyVk)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_KEYBOARD; inputs[0].U.ki.wVk = keyVk; inputs[0].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_KEYBOARD; inputs[1].U.ki.wVk = keyVk; inputs[1].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[1].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            return SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT))) == 2;
        }

        public static int GetMouseSpeed() { int s = 10; SystemParametersInfo(SPI_GETMOUSESPEED, 0, ref s, 0); return Math.Max(1, Math.Min(20, s)); }
        public static void SetMouseSpeed(int s) { SystemParametersInfo(SPI_SETMOUSESPEED, 0, new IntPtr(Math.Max(1, Math.Min(20, s))), SPIF_UPDATEINIFILE | SPIF_SENDCHANGE); }
        public static int GetScrollLines() { int l = 3; SystemParametersInfo(SPI_GETWHEELSCROLLLINES, 0, ref l, 0); return Math.Max(1, Math.Min(10, l)); }
        public static void SetScrollLines(int l) { SystemParametersInfo(SPI_SETWHEELSCROLLLINES, (uint)Math.Max(1, Math.Min(10, l)), IntPtr.Zero, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE); }
        public static bool GetEnhancePointerPrecision() { int[] p = new int[3]; SystemParametersInfo(SPI_GETMOUSE, 0, p, 0); return p[2] != 0; }
        public static void SetEnhancePointerPrecision(bool e) { int[] p = new int[3]; SystemParametersInfo(SPI_GETMOUSE, 0, p, 0); p[2] = e ? 1 : 0; SystemParametersInfo(SPI_SETMOUSE, 0, p, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE); }
    }

    public class MouseProfile
    {
        public string Name;
        public Dictionary<MouseButtonId, BindAction> Bindings = new Dictionary<MouseButtonId, BindAction>();
        public Dictionary<int, BindAction> KeyboardBindings = new Dictionary<int, BindAction>();
        public int ClickDelayMs = 15;
        public int FireDelayMs = 16;

        public MouseProfile(string name)
        {
            Name = name;
            Bindings[MouseButtonId.XButton1] = BindAction.DoubleClick;
            Bindings[MouseButtonId.XButton2] = BindAction.Default;
            Bindings[MouseButtonId.Middle] = BindAction.Default;
            Bindings[MouseButtonId.Right] = BindAction.Default;
            Bindings[MouseButtonId.Left] = BindAction.Default;
        }
    }

    public class BindConfig
    {
        public bool Enabled = true;
        public int ActiveProfileIndex = 0;
        public int FlickAngleDegrees = 180;
        public bool FlickRight = true;
        public int FlickMouseCountsPer360 = 1200;
        public MouseProfile[] Profiles = new MouseProfile[4];

        public BindConfig()
        {
            Profiles[0] = new MouseProfile("Profile 1 - Gaming");
            Profiles[1] = new MouseProfile("Profile 2 - Work");
            Profiles[1].Bindings[MouseButtonId.XButton1] = BindAction.Copy;
            Profiles[1].Bindings[MouseButtonId.XButton2] = BindAction.Paste;
            Profiles[2] = new MouseProfile("Profile 3 - Media");
            Profiles[2].Bindings[MouseButtonId.XButton1] = BindAction.PlayPause;
            Profiles[2].Bindings[MouseButtonId.XButton2] = BindAction.NextTrack;
            Profiles[3] = new MouseProfile("Profile 4 - Custom");
            Profiles[3].Bindings[MouseButtonId.XButton1] = BindAction.Default;
        }

        public MouseProfile Current { get { return Profiles[Math.Max(0, Math.Min(3, ActiveProfileIndex))]; } }
        public static string ConfigPath() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CRUNE", "profiles.ini"); }

        public static BindConfig Load()
        {
            BindConfig cfg = new BindConfig();
            string path = ConfigPath();
            if (!File.Exists(path)) return cfg;
            try
            {
                int section = -1;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("[Profile") && line.EndsWith("]"))
                    {
                        int idx;
                        if (int.TryParse(line.Substring(8, line.Length - 9), out idx) && idx >= 0 && idx < 4) section = idx;
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    if (section == -1)
                    {
                        if (key == "Enabled") { bool b; if (bool.TryParse(val, out b)) cfg.Enabled = b; }
                        else if (key == "ActiveProfileIndex") { int i; if (int.TryParse(val, out i)) cfg.ActiveProfileIndex = Math.Max(0, Math.Min(3, i)); }
                        else if (key == "FlickAngleDegrees") { int i; if (int.TryParse(val, out i)) cfg.FlickAngleDegrees = Math.Max(30, Math.Min(360, ((i + 15) / 30) * 30)); }
                        else if (key == "FlickRight") { bool b; if (bool.TryParse(val, out b)) cfg.FlickRight = b; }
                        else if (key == "FlickMouseCountsPer360") { int i; if (int.TryParse(val, out i)) cfg.FlickMouseCountsPer360 = Math.Max(1, Math.Min(10000, i)); }
                    }
                    else
                    {
                        MouseProfile p = cfg.Profiles[section];
                        if (key == "Name") p.Name = val;
                        else if (key == "ClickDelayMs") { int d; if (int.TryParse(val, out d)) p.ClickDelayMs = Math.Max(1, Math.Min(200, d)); }
                        else if (key == "FireDelayMs") { int d; if (int.TryParse(val, out d)) p.FireDelayMs = Math.Max(1, Math.Min(200, d)); }
                        else if (key.StartsWith("Keyboard_", StringComparison.OrdinalIgnoreCase))
                        {
                            int vk;
                            BindAction action;
                            if (int.TryParse(key.Substring(9), out vk) && vk >= 0 && vk <= 255 &&
                                Enum.TryParse<BindAction>(val, true, out action))
                                p.KeyboardBindings[vk] = action;
                        }
                        else
                        {
                            MouseButtonId button;
                            BindAction action;
                            if (Enum.TryParse<MouseButtonId>(key, true, out button) &&
                                Enum.TryParse<BindAction>(val, true, out action))
                                p.Bindings[button] = action;
                        }
                    }
                }
            }
            catch { }
            return cfg;
        }

        public void Save()
        {
            string path = ConfigPath();
            string dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            List<string> lines = new List<string>();
            lines.Add("# CRUNE Profiles");
            lines.Add("Enabled=" + Enabled);
            lines.Add("ActiveProfileIndex=" + ActiveProfileIndex);
            lines.Add("FlickAngleDegrees=" + FlickAngleDegrees);
            lines.Add("FlickRight=" + FlickRight);
            lines.Add("FlickMouseCountsPer360=" + FlickMouseCountsPer360);
            for (int i = 0; i < 4; i++)
            {
                MouseProfile p = Profiles[i];
                lines.Add(""); lines.Add("[Profile" + i + "]");
                lines.Add("Name=" + p.Name);
                lines.Add("ClickDelayMs=" + p.ClickDelayMs);
                lines.Add("FireDelayMs=" + p.FireDelayMs);
                foreach (KeyValuePair<MouseButtonId, BindAction> kv in p.Bindings) lines.Add(kv.Key.ToString() + "=" + kv.Value.ToString());
                foreach (KeyValuePair<int, BindAction> kv in p.KeyboardBindings) lines.Add("Keyboard_" + kv.Key + "=" + kv.Value.ToString());
            }
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }
    }

    internal static class Theme
    {
        public static readonly Color PitchBlack = Color.FromArgb(14, 16, 18);
        public static readonly Color Obsidian = Color.FromArgb(27, 30, 33);
        public static readonly Color CardTop = Color.FromArgb(226, 39, 43, 46);
        public static readonly Color CardBottom = Color.FromArgb(218, 28, 31, 34);
        public static readonly Color CardBorder = Color.FromArgb(88, 134, 146, 143);
        public static readonly Color ControlBg = Color.FromArgb(44, 48, 51);
        public static readonly Color Gold = Color.FromArgb(255, 145, 48);
        public static readonly Color GoldLight = Color.FromArgb(190, 244, 128);
        public static readonly Color GoldDim = Color.FromArgb(76, 62, 45);
        public static readonly Color White = Color.FromArgb(240, 243, 241);
        public static readonly Color Muted = Color.FromArgb(157, 166, 163);
        public static readonly Color Danger = Color.FromArgb(224, 72, 72);

        private static TextureBrush _grainBrush;

        public static TextureBrush GrainBrush
        {
            get
            {
                if (_grainBrush == null)
                {
                    Bitmap bmp = new Bitmap(64, 64);
                    Random rng = new Random(77);
                    for (int y = 0; y < 64; y++)
                    {
                        for (int x = 0; x < 64; x++)
                        {
                            int weave = ((x + y) % 4 == 0) ? 4 : 0;
                            int noise = rng.Next(0, 6);
                            bool mintThread = ((x + y) % 7 == 0);
                            bmp.SetPixel(x, y, mintThread
                                ? Color.FromArgb(weave + noise, 190, 244, 128)
                                : Color.FromArgb(weave + noise, 255, 145, 48));
                        }
                    }
                    _grainBrush = new TextureBrush(bmp);
                }
                return _grainBrush;
            }
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }

    // Pre-cached textured background panel for instant 60 FPS blits
    public class TexturedPanel : Panel
    {
        public Color TopColor = Color.FromArgb(230, 48, 52, 59);
        public Color BottomColor = Color.FromArgb(222, 34, 38, 44);
        public bool AmbientAccentGlow = true;
        private Bitmap _cache;

        public TexturedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        private void EnsureCache()
        {
            if (Width <= 0 || Height <= 0) return;
            if (_cache != null && _cache.Width == Width && _cache.Height == Height) return;
            if (_cache != null) _cache.Dispose();
            _cache = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(_cache))
            {
                g.Clear(Color.Transparent);
                Rectangle r = new Rectangle(0, 0, Width, Height);
                using (LinearGradientBrush bg = new LinearGradientBrush(r, TopColor, BottomColor, 140f))
                    g.FillRectangle(bg, r);
                if (AmbientAccentGlow)
                {
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddEllipse(Width - 360, -160, 560, 420);
                        using (PathGradientBrush pgb = new PathGradientBrush(gp))
                        {
                            pgb.CenterColor = Color.FromArgb(24, Theme.Gold);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.Gold) };
                            g.FillPath(pgb, gp);
                        }
                    }
                    using (GraphicsPath gp = new GraphicsPath())
                    {
                        gp.AddEllipse(-300, Height - 300, 520, 420);
                        using (PathGradientBrush pgb = new PathGradientBrush(gp))
                        {
                            pgb.CenterColor = Color.FromArgb(13, Theme.GoldLight);
                            pgb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.GoldLight) };
                            g.FillPath(pgb, gp);
                        }
                    }
                }
                g.FillRectangle(Theme.GrainBrush, r);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_cache != null) { _cache.Dispose(); _cache = null; }
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            EnsureCache();
            if (_cache != null) e.Graphics.DrawImageUnscaled(_cache, 0, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _cache != null) { _cache.Dispose(); _cache = null; }
            base.Dispose(disposing);
        }
    }

    public class ObsidianCard : Panel
    {
        public int CornerRadius = 18;
        private Bitmap _cache;

        public ObsidianCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        private void EnsureCache()
        {
            if (Width <= 2 || Height <= 2) return;
            if (_cache != null && _cache.Width == Width && _cache.Height == Height) return;
            if (_cache != null) _cache.Dispose();
            _cache = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(_cache))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                using (GraphicsPath path = Theme.RoundedRect(r, CornerRadius))
                using (LinearGradientBrush fill = new LinearGradientBrush(r, Theme.CardTop, Theme.CardBottom, 135f))
                using (Pen border = new Pen(Theme.CardBorder, 1f))
                {
                    g.FillPath(fill, path);
                    g.FillPath(Theme.GrainBrush, path);
                    g.DrawPath(border, path);
                }
                int hw = Math.Max(40, (Width - 60) / 2);
                using (LinearGradientBrush hl = new LinearGradientBrush(new Rectangle(30, 0, hw, 1), Color.FromArgb(0, Theme.Gold), Color.FromArgb(170, Theme.GoldLight), 0f))
                    g.FillRectangle(hl, 30, 0, hw, 1);
                using (LinearGradientBrush hr = new LinearGradientBrush(new Rectangle(30 + hw, 0, hw, 1), Color.FromArgb(170, Theme.GoldLight), Color.FromArgb(0, Theme.Gold), 0f))
                    g.FillRectangle(hr, 30 + hw, 0, hw, 1);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_cache != null) { _cache.Dispose(); _cache = null; }
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            EnsureCache();
            if (_cache != null) e.Graphics.DrawImageUnscaled(_cache, 0, 0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _cache != null) { _cache.Dispose(); _cache = null; }
            base.Dispose(disposing);
        }
    }

    public class AnimatedToggle : Control
    {
        private bool _checked = true;
        public float Pos = 1f;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public AnimatedToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(56, 28);
            Cursor = Cursors.Hand;
        }

        public bool TickAnimation(float dt)
        {
            float target = _checked ? 1f : 0f;
            float diff = target - Pos;
            if (Math.Abs(diff) < 0.005f) { Pos = target; return false; }
            Pos += diff * (1f - (float)Math.Exp(-18f * dt));
            Invalidate();
            return true;
        }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.RoundedRect(track, track.Height / 2))
            {
                using (SolidBrush baseFill = new SolidBrush(Theme.ControlBg)) e.Graphics.FillPath(baseFill, path);
                if (Pos > 0.02f)
                {
                    int alpha = Math.Max(0, Math.Min(255, (int)(255 * Pos)));
                    using (LinearGradientBrush gold = new LinearGradientBrush(track, Color.FromArgb(alpha, Theme.Gold), Color.FromArgb(alpha, Theme.GoldLight), 0f))
                        e.Graphics.FillPath(gold, path);
                }
                using (Pen border = new Pen(Pos > 0.5f ? Theme.Gold : Theme.CardBorder, 1f))
                    e.Graphics.DrawPath(border, path);
            }
            int knob = Height - 8;
            float kx = 4f + Pos * (Width - knob - 9);
            using (SolidBrush b = new SolidBrush(Pos > 0.5f ? Theme.PitchBlack : Theme.White))
                e.Graphics.FillEllipse(b, kx, 4, knob, knob);
        }
    }

    public class GoldSlider : Control
    {
        private int _min = 1;
        private int _max = 200;
        private int _value = 15;
        private bool _dragging = false;
        private bool _hover = false;
        private float _halo = 0f;
        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; Invalidate(); } }
        public int Maximum { get { return _max; } set { _max = value; Invalidate(); } }
        public int Value { get { return _value; } set { int c = Math.Max(_min, Math.Min(_max, value)); if (_value != c) { _value = c; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } } }

        public GoldSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 32;
            Cursor = Cursors.Hand;
        }

        public bool TickAnimation(float dt)
        {
            float target = (_hover || _dragging) ? 1f : 0f;
            float diff = target - _halo;
            if (Math.Abs(diff) < 0.01f) { _halo = target; return false; }
            _halo += diff * (1f - (float)Math.Exp(-16f * dt));
            Invalidate();
            return true;
        }

        private void SetFromX(int x)
        {
            int pad = 12;
            float r = Math.Max(0f, Math.Min(1f, (float)(x - pad) / Math.Max(1, Width - pad * 2)));
            Value = _min + (int)Math.Round(r * (_max - _min));
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; SetFromX(e.X); } base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (_dragging) SetFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _dragging = false; base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int pad = 12, ty = Height / 2 - 3, tw = Width - pad * 2;
            float ratio = (_max == _min) ? 0f : (float)(_value - _min) / (_max - _min);
            int tx = pad + (int)(ratio * tw);

            using (GraphicsPath bg = Theme.RoundedRect(new Rectangle(pad, ty, tw, 6), 3))
            using (SolidBrush bgB = new SolidBrush(Theme.ControlBg))
                e.Graphics.FillPath(bgB, bg);

            Rectangle fgR = new Rectangle(pad, ty, Math.Max(6, tx - pad), 6);
            using (GraphicsPath fg = Theme.RoundedRect(fgR, 3))
            using (LinearGradientBrush fgB = new LinearGradientBrush(fgR, Theme.Gold, Theme.GoldLight, 0f))
                e.Graphics.FillPath(fgB, fg);

            if (_halo > 0.02f)
            {
                using (SolidBrush halo = new SolidBrush(Color.FromArgb((int)(75 * _halo), Theme.GoldLight)))
                    e.Graphics.FillEllipse(halo, tx - 13, Height / 2 - 13, 26, 26);
            }
            using (SolidBrush thumb = new SolidBrush(Theme.White))
                e.Graphics.FillEllipse(thumb, tx - 7, Height / 2 - 7, 14, 14);
            using (Pen ring = new Pen(Theme.Gold, 1.6f))
                e.Graphics.DrawEllipse(ring, tx - 7, Height / 2 - 7, 14, 14);
        }
    }

    public class GoldButton : Control
    {
        public bool IsAccent = false;
        public bool IsActiveNav = false;
        public ContentAlignment TextAlign = ContentAlignment.MiddleCenter;
        private float _hoverAmt = 0f;
        private bool _hover = false;

        public GoldButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = Theme.White;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            Height = 42;
        }

        public bool TickAnimation(float dt)
        {
            float target = _hover ? 1f : 0f;
            float diff = target - _hoverAmt;
            if (Math.Abs(diff) < 0.01f) { _hoverAmt = target; return false; }
            _hoverAmt += diff * (1f - (float)Math.Exp(-18f * dt));
            Invalidate();
            return true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = Theme.RoundedRect(r, 14))
            {
                if (IsAccent)
                {
                    using (LinearGradientBrush fill = new LinearGradientBrush(r, Theme.Gold, Theme.GoldLight, 15f))
                        e.Graphics.FillPath(fill, path);
                    if (_hoverAmt > 0.01f)
                        using (SolidBrush sheen = new SolidBrush(Color.FromArgb((int)(46 * _hoverAmt), Color.White)))
                            e.Graphics.FillPath(sheen, path);
                }
                else if (IsActiveNav)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(30, Theme.Gold)))
                        e.Graphics.FillPath(fill, path);
                    using (Pen border = new Pen(Color.FromArgb(110, Theme.Gold), 1f))
                        e.Graphics.DrawPath(border, path);
                    using (LinearGradientBrush bar = new LinearGradientBrush(new Rectangle(0, 10, 4, Math.Max(8, Height - 20)), Theme.Gold, Theme.GoldLight, 90f))
                        e.Graphics.FillRectangle(bar, 2, 10, 3, Math.Max(8, Height - 20));
                }
                else
                {
                    using (SolidBrush fill = new SolidBrush(Theme.ControlBg))
                        e.Graphics.FillPath(fill, path);
                    if (_hoverAmt > 0.01f)
                        using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(28 * _hoverAmt), Theme.GoldLight)))
                            e.Graphics.FillPath(glow, path);
                    using (Pen border = new Pen(Color.FromArgb(44 + (int)(80 * _hoverAmt), Theme.GoldDim), 1f))
                        e.Graphics.DrawPath(border, path);
                }
            }
            Color fg = IsAccent ? Theme.PitchBlack : (IsActiveNav ? Theme.GoldLight : ForeColor);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
            Rectangle tr = TextAlign == ContentAlignment.MiddleLeft ? new Rectangle(18, 0, Math.Max(10, Width - 24), Height) : r;
            TextRenderer.DrawText(e.Graphics, Text, Font, tr, fg, flags);
        }
    }

    // Sleek selector pill that opens the in-window action picker.
    public class ActionPill : Control
    {
        private static readonly Font TagFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        private static readonly Font TitleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Font ChevronFont = new Font("Segoe UI", 13f, FontStyle.Bold);
        public BindAction SelectedAction = BindAction.Default;
        private bool _hover = false;
        private float _hoverAmt = 0f;

        public ActionPill()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(340, 38);
            Cursor = Cursors.Hand;
        }

        public bool TickAnimation(float dt)
        {
            float target = _hover ? 1f : 0f;
            float diff = target - _hoverAmt;
            if (Math.Abs(diff) < 0.01f) { _hoverAmt = target; return false; }
            _hoverAmt += diff * (1f - (float)Math.Exp(-18f * dt));
            Invalidate();
            return true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            ActionInfo info = ActionCatalog.Get(SelectedAction);
            bool isCustom = (SelectedAction != BindAction.Default);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(r, 14))
            {
                using (SolidBrush bg = new SolidBrush(Theme.ControlBg)) e.Graphics.FillPath(bg, path);
                if (_hoverAmt > 0.01f)
                    using (SolidBrush g = new SolidBrush(Color.FromArgb((int)(24 * _hoverAmt), Theme.GoldLight)))
                        e.Graphics.FillPath(g, path);
                Color bc = isCustom ? Color.FromArgb(120 + (int)(80 * _hoverAmt), Theme.Gold) : Color.FromArgb(55 + (int)(65 * _hoverAmt), Theme.GoldDim);
                using (Pen border = new Pen(bc, 1f)) e.Graphics.DrawPath(border, path);
            }

            // Accent badge tag on the left
            Rectangle badge = new Rectangle(8, 8, 62, Height - 16);
            using (GraphicsPath bp = Theme.RoundedRect(badge, 6))
            using (SolidBrush bb = new SolidBrush(isCustom ? Theme.Gold : Color.FromArgb(42, 42, 48)))
                e.Graphics.FillPath(bb, bp);
            TextRenderer.DrawText(e.Graphics, info.Tag, TagFont, badge,
                isCustom ? Theme.PitchBlack : Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Title text
            Rectangle tr = new Rectangle(80, 0, Width - 110, Height);
            TextRenderer.DrawText(e.Graphics, info.Title, TitleFont, tr,
                isCustom ? Theme.White : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            // Subtle chevron
            Rectangle cr = new Rectangle(Width - 30, 0, 22, Height);
            TextRenderer.DrawText(e.Graphics, "›", ChevronFont, cr,
                Theme.Gold, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class RoundedSearchField : Panel
    {
        public readonly TextBox Input;

        public RoundedSearchField()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = 40;
            Input = new TextBox();
            Input.BorderStyle = BorderStyle.None;
            Input.BackColor = Theme.ControlBg;
            Input.ForeColor = Theme.White;
            Input.Font = new Font("Segoe UI", 10f);
            Input.Location = new Point(40, 11);
            Input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(Input);
            ResizeInput();
        }

        private void ResizeInput()
        {
            if (Input != null) Input.Width = Math.Max(24, Width - 54);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ResizeInput();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(bounds, 12))
            using (SolidBrush fill = new SolidBrush(Theme.ControlBg))
            using (Pen border = new Pen(Color.FromArgb(92, Theme.GoldDim), 1f))
            using (Pen icon = new Pen(Theme.Muted, 1.6f))
            {
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
                e.Graphics.DrawEllipse(icon, 15, 12, 10, 10);
                e.Graphics.DrawLine(icon, 23, 21, 28, 26);
            }
        }
    }

    public class HamburgerButton : Control
    {
        private bool _hover;
        private float _hoverAmount;
        public bool Expanded;

        public HamburgerButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 40);
            Cursor = Cursors.Hand;
            AccessibleName = "Toggle dashboard navigation";
        }

        public bool TickAnimation(float dt)
        {
            float target = _hover ? 1f : 0f;
            float difference = target - _hoverAmount;
            if (Math.Abs(difference) < 0.01f) { _hoverAmount = target; return false; }
            _hoverAmount += difference * (1f - (float)Math.Exp(-18f * dt));
            Invalidate();
            return true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(bounds, 12))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(Expanded ? 48 : 30, Theme.Gold)))
            using (Pen border = new Pen(Color.FromArgb(48 + (int)(70 * _hoverAmount), Theme.GoldDim), 1f))
            using (Pen lines = new Pen(_hoverAmount > 0.45f ? Theme.GoldLight : Theme.White, 2f))
            {
                lines.StartCap = LineCap.Round;
                lines.EndCap = LineCap.Round;
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
                if (Expanded)
                {
                    e.Graphics.DrawLine(lines, 13, 13, 27, 27);
                    e.Graphics.DrawLine(lines, 27, 13, 13, 27);
                }
                else
                {
                    e.Graphics.DrawLine(lines, 12, 13, 28, 13);
                    e.Graphics.DrawLine(lines, 12, 20, 28, 20);
                    e.Graphics.DrawLine(lines, 12, 27, 28, 27);
                }
            }
        }
    }

    public class ActionChoiceCard : Control
    {
        private static readonly Font TagFont = new Font("Segoe UI", 7.2f, FontStyle.Bold);
        private static readonly Font TitleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        private static readonly Font DescriptionFont = new Font("Segoe UI", 7.5f);
        private readonly ActionInfo _info;
        private readonly bool _selected;
        private bool _hover;
        private float _hoverAmount;

        public ActionChoiceCard(ActionInfo info, bool selected)
        {
            _info = info;
            _selected = selected;
            Size = new Size(350, 62);
            Margin = new Padding(4);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            AccessibleName = info.Title;
            AccessibleDescription = info.Desc;
        }

        public bool TickAnimation(float dt)
        {
            float target = _hover ? 1f : 0f;
            float difference = target - _hoverAmount;
            if (Math.Abs(difference) < 0.01f) { _hoverAmount = target; return false; }
            _hoverAmount += difference * (1f - (float)Math.Exp(-18f * dt));
            Invalidate();
            return true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.RoundedRect(bounds, 14))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(205, Theme.CardTop)))
            using (SolidBrush hoverFill = new SolidBrush(Color.FromArgb((int)(30 * _hoverAmount), Theme.Gold)))
            using (Pen border = new Pen(_selected ? Theme.GoldLight : Color.FromArgb(66 + (int)(76 * _hoverAmount), Theme.CardBorder), _selected ? 1.5f : 1f))
            {
                e.Graphics.FillPath(fill, path);
                if (_hoverAmount > 0.01f) e.Graphics.FillPath(hoverFill, path);
                e.Graphics.DrawPath(border, path);
            }

            Rectangle tagBounds = new Rectangle(10, 18, 56, 26);
            using (GraphicsPath tagPath = Theme.RoundedRect(tagBounds, 6))
            using (SolidBrush tagFill = new SolidBrush(_selected ? Theme.Gold : Theme.ControlBg))
                e.Graphics.FillPath(tagFill, tagPath);
            TextRenderer.DrawText(e.Graphics, _info.Tag, TagFont, tagBounds,
                _selected ? Theme.PitchBlack : Theme.GoldLight, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, _info.Title, TitleFont, new Point(76, 11), Theme.White);
            TextRenderer.DrawText(e.Graphics, _info.Desc, DescriptionFont, new Point(76, 34), Theme.Muted);
        }
    }

    public class ActionPickerPanel : Panel
    {
        private const string SearchHint = "Search actions...";
        public event Action<BindAction> ActionChosen;
        public event Action Cancelled;
        public BindAction ChosenAction { get; private set; }
        private Label _title;
        private string _activeCat = "All";
        private TextBox _searchBox;
        private FlowLayoutPanel _grid;
        private GoldButton[] _catBtns;
        private RoundedSearchField _searchField;
        private readonly List<ActionChoiceCard> _choiceCards = new List<ActionChoiceCard>();
        private readonly string[] _cats = new string[] { "All", "Mouse", "Multi-Click", "Shortcuts", "Media", "Macros" };

        public ActionPickerPanel()
        {
            Dock = DockStyle.Fill;
            Size = new Size(858, 660);
            BackColor = Color.Transparent;

            TexturedPanel bg = new TexturedPanel();
            bg.Dock = DockStyle.Fill;
            Controls.Add(bg);

            _title = new Label();
            _title.Text = "Choose an action";
            _title.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            _title.ForeColor = Theme.White;
            _title.BackColor = Color.Transparent;
            _title.AutoSize = true;
            _title.Location = new Point(52, 22);
            bg.Controls.Add(_title);

            GoldButton back = new GoldButton();
            back.Text = "Back";
            back.Size = new Size(100, 38);
            back.Location = new Point(704, 20);
            back.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            back.Click += delegate { if (Cancelled != null) Cancelled(); };
            bg.Controls.Add(back);

            _searchField = new RoundedSearchField();
            _searchField.Size = new Size(730, 40);
            _searchField.Location = new Point(52, 68);
            _searchField.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _searchBox = _searchField.Input;
            _searchBox.TextChanged += delegate { PopulateCards(); };
            _searchBox.GotFocus += delegate
            {
                if (_searchBox.Text == SearchHint) { _searchBox.Clear(); _searchBox.ForeColor = Theme.White; }
            };
            _searchBox.LostFocus += delegate
            {
                if (_searchBox.Text.Length == 0) { _searchBox.Text = SearchHint; _searchBox.ForeColor = Theme.Muted; }
            };
            bg.Controls.Add(_searchField);

            _catBtns = new GoldButton[_cats.Length];
            int cx = 52;
            for (int i = 0; i < _cats.Length; i++)
            {
                GoldButton cb = new GoldButton();
                cb.Text = _cats[i];
                cb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                cb.Size = new Size(108, 34);
                cb.Location = new Point(cx, 120);
                string cat = _cats[i];
                cb.Click += delegate { _activeCat = cat; UpdateCatButtons(); PopulateCards(); };
                _catBtns[i] = cb;
                bg.Controls.Add(cb);
                cx += 116;
            }

            _grid = new FlowLayoutPanel();
            _grid.Location = new Point(48, 166);
            _grid.Size = new Size(738, 444);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _grid.BackColor = Color.Transparent;
            _grid.AutoScroll = true;
            bg.Controls.Add(_grid);

            UpdateCatButtons();
            PopulateCards();
            _searchBox.Text = SearchHint;
            _searchBox.ForeColor = Theme.Muted;
        }

        public void SetTarget(string label, BindAction current)
        {
            ChosenAction = current;
            _title.Text = "Choose action for " + label;
            _activeCat = "All";
            _searchBox.Text = SearchHint;
            _searchBox.ForeColor = Theme.Muted;
            UpdateCatButtons();
            PopulateCards();
        }

        private void UpdateCatButtons()
        {
            for (int i = 0; i < _cats.Length; i++)
            {
                _catBtns[i].IsAccent = (_cats[i] == _activeCat);
                _catBtns[i].Invalidate();
            }
        }

        private void PopulateCards()
        {
            string q = _searchBox.Text == SearchHint ? "" : _searchBox.Text.Trim().ToLowerInvariant();
            _grid.SuspendLayout();
            for (int i = _grid.Controls.Count - 1; i >= 0; i--)
                _grid.Controls[i].Dispose();
            _grid.Controls.Clear();
            _choiceCards.Clear();
            foreach (ActionInfo info in ActionCatalog.All)
            {
                if (_activeCat != "All" && info.Category != _activeCat) continue;
                if (q.Length > 0 && !info.Title.ToLowerInvariant().Contains(q) && !info.Tag.ToLowerInvariant().Contains(q) &&
                    !info.Desc.ToLowerInvariant().Contains(q) && !info.Category.ToLowerInvariant().Contains(q)) continue;

                bool isCur = (info.Action == ChosenAction);
                ActionChoiceCard card = new ActionChoiceCard(info, isCur);
                ActionInfo captured = info;
                card.Click += delegate
                {
                    ChosenAction = captured.Action;
                    if (ActionChosen != null) ActionChosen(captured.Action);
                };
                _choiceCards.Add(card);
                _grid.Controls.Add(card);
            }
            _grid.ResumeLayout();
        }

        public void TickAnimation(float dt)
        {
            if (!Visible) return;
            for (int i = 0; i < _choiceCards.Count; i++)
                if (_choiceCards[i].Visible) _choiceCards[i].TickAnimation(dt);
        }
    }

    public class MainForm : Form
    {
        public const string WindowTitle = "CRUNE V7";
        private const string KeyboardSearchHint = "Search key or action...";
        private const int HOTKEY_ID_TOGGLE = 9001;
        private const int HOTKEY_ID_SHOW = 9002;
        public static readonly int WM_CRUNE_SHOW = NativeMethods.RegisterWindowMessage("CRUNEV7_SHOW_EXISTING_WINDOW");
        private const int SIDEBAR_COLLAPSED = 56;
        private const int SIDEBAR_EXPANDED = 244;
        private static readonly string KreoExePath = @"C:\Program Files (x86)\Kreo Harpy Gaming Mouse\DevDock.exe";

        private readonly BindConfig _config;
        private IntPtr _hookId = IntPtr.Zero;
        private IntPtr _keyboardHookId = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _hookProc;
        private NativeMethods.LowLevelKeyboardProc _keyboardHookProc;
        private bool _exiting = false;
        private volatile bool _fireActive = false;
        private bool _timerResolutionActive = false;
        private int _pendingActionResult = 0;
        private bool _loadingUi = false;

        // Stopwatch-based animation engine with an 8 ms (120 FPS-class) target.
        private System.Windows.Forms.Timer _frameTimer;
        private Stopwatch _clock = Stopwatch.StartNew();
        private long _lastTicks = 0;

        private NotifyIcon _trayIcon;
        private TexturedPanel _sidebar;
        private Panel _sidebarInner;
        private float _sidebarTarget = SIDEBAR_COLLAPSED;
        private float _sidebarWidth = SIDEBAR_COLLAPSED;
        private bool _sidebarExpanded = false;
        private HamburgerButton _menuButton;

        private List<AnimatedToggle> _toggles = new List<AnimatedToggle>();
        private List<GoldSlider> _sliders = new List<GoldSlider>();
        private List<GoldButton> _buttons = new List<GoldButton>();
        private List<ActionPill> _pills = new List<ActionPill>();

        private AnimatedToggle _masterToggle;
        private Label _masterStatus;
        private Label _hookStatus;
        private MenuItem _toggleMenuItem;
        private TexturedPanel _contentArea;
        private Panel _pageButtons;
        private Panel _pageKeyboard;
        private Panel _pageFlick;
        private Panel _pagePerf;
        private Panel _pageProfiles;
        private ActionPickerPanel _actionPicker;
        private Action<BindAction> _pendingActionSelection;
        private int _activePageIndex = 0;
        private GoldButton[] _navBtns = new GoldButton[5];
        private GoldButton[] _profileBtns = new GoldButton[4];

        private Dictionary<MouseButtonId, ActionPill> _pillMap = new Dictionary<MouseButtonId, ActionPill>();
        private FlowLayoutPanel _keyboardBindings;
        private TextBox _keyboardSearch;
        private Label _keyboardCaptureStatus;
        private bool _capturingKeyboardKey = false;
        private GoldSlider _flickAngleSlider;
        private Label _flickAngleValue;
        private GoldSlider _flickCountsSlider;
        private Label _flickCountsValue;
        private GoldSlider _clickDelaySlider;
        private Label _clickDelayVal;
        private GoldSlider _fireDelaySlider;
        private Label _fireDelayVal;

        public MainForm()
        {
            _config = BindConfig.Load();
            _hookProc = HookCallback;
            _keyboardHookProc = KeyboardHookCallback;

            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            Text = WindowTitle;
            Size = new Size(880, 700);
            MinimumSize = new Size(800, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.PitchBlack;
            ForeColor = Theme.White;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildLayout();
            SetupTray();
            Start120FpsLoop();
            if (_config.Enabled)
            {
                InstallHook();
                if (_hookId == IntPtr.Zero && _keyboardHookId == IntPtr.Zero)
                {
                    _config.Enabled = false;
                    _config.Save();
                    UpdateMasterLabel();
                }
            }
            else SetHookStatus("INPUT HOOKS PAUSED", Theme.Muted);

            bool toggleHotKeyRegistered = NativeMethods.RegisterHotKey(Handle, HOTKEY_ID_TOGGLE, NativeMethods.MOD_NOREPEAT, NativeMethods.VK_F8);
            int toggleHotKeyError = toggleHotKeyRegistered ? 0 : Marshal.GetLastWin32Error();
            bool showHotKeyRegistered = NativeMethods.RegisterHotKey(Handle, HOTKEY_ID_SHOW, NativeMethods.MOD_NOREPEAT, NativeMethods.VK_F9);
            int showHotKeyError = showHotKeyRegistered ? 0 : Marshal.GetLastWin32Error();
            if (!toggleHotKeyRegistered) SetHookStatus("F8 HOTKEY FAILED: " + toggleHotKeyError, Theme.Danger);
            else if (!showHotKeyRegistered) SetHookStatus("F9 HOTKEY FAILED: " + showHotKeyError, Theme.Danger);
            LoadProfileIntoUi();
            SwitchPage(0);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.EnableModernFrame(Handle);
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color color, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = new Font("Segoe UI", size, style);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoSize = true;
            l.Location = new Point(x, y);
            return l;
        }

        private GoldButton TrackBtn(GoldButton b) { _buttons.Add(b); return b; }
        private GoldSlider TrackSlider(GoldSlider s) { _sliders.Add(s); return s; }
        private AnimatedToggle TrackToggle(AnimatedToggle t) { _toggles.Add(t); return t; }

        private void BuildLayout()
        {
            _contentArea = new TexturedPanel();
            _contentArea.Dock = DockStyle.Fill;
            _contentArea.Padding = new Padding(SIDEBAR_COLLAPSED, 0, 0, 0);
            Controls.Add(_contentArea);

            _pageButtons = BuildButtonsPage();
            _pageKeyboard = BuildKeyboardPage();
            _pageFlick = BuildFlickPage();
            _pagePerf = BuildPerformancePage();
            _pageProfiles = BuildProfilesPage();
            _actionPicker = new ActionPickerPanel();
            _actionPicker.Visible = false;
            _actionPicker.ActionChosen += delegate(BindAction action)
            {
                Action<BindAction> selection = _pendingActionSelection;
                _pendingActionSelection = null;
                SwitchPage(_activePageIndex);
                if (selection != null) selection(action);
            };
            _actionPicker.Cancelled += delegate
            {
                _pendingActionSelection = null;
                SwitchPage(_activePageIndex);
            };
            _contentArea.Controls.Add(_pageButtons);
            _contentArea.Controls.Add(_pageKeyboard);
            _contentArea.Controls.Add(_pageFlick);
            _contentArea.Controls.Add(_pagePerf);
            _contentArea.Controls.Add(_pageProfiles);
            _contentArea.Controls.Add(_actionPicker);

            _sidebar = new TexturedPanel();
            _sidebar.TopColor = Color.FromArgb(235, 30, 34, 36);
            _sidebar.BottomColor = Color.FromArgb(230, 19, 22, 24);
            _sidebar.AmbientAccentGlow = false;
            _sidebar.Width = SIDEBAR_COLLAPSED;
            _sidebar.Height = ClientSize.Height;
            _sidebar.Location = new Point(0, 0);
            _sidebar.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            _sidebar.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen border = new Pen(Theme.GoldDim, 1f))
                    pe.Graphics.DrawLine(border, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            };
            Controls.Add(_sidebar);
            _sidebar.BringToFront();

            _sidebarInner = new Panel();
            _sidebarInner.BackColor = Color.Transparent;
            _sidebarInner.Location = new Point(0, 0);
            _sidebarInner.Size = new Size(SIDEBAR_EXPANDED, ClientSize.Height);
            _sidebarInner.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            _sidebarInner.Visible = false;
            _sidebar.Controls.Add(_sidebarInner);

            // Mini logo inside sidebar header
            PictureBox miniLogo = new PictureBox();
            miniLogo.Size = new Size(34, 34);
            miniLogo.Location = new Point(58, 22);
            miniLogo.SizeMode = PictureBoxSizeMode.Zoom;
            miniLogo.BackColor = Color.Transparent;
            if (Icon != null) miniLogo.Image = Icon.ToBitmap();
            _sidebarInner.Controls.Add(miniLogo);

            _sidebarInner.Controls.Add(MakeLabel("CRUNE", 15f, FontStyle.Bold, Theme.GoldLight, 98, 21));
            _sidebarInner.Controls.Add(MakeLabel("V7 CONTROL", 7f, FontStyle.Bold, Theme.Muted, 100, 47));

            _menuButton = new HamburgerButton();
            _menuButton.Location = new Point(9, 18);
            _menuButton.Click += delegate
            {
                _sidebarExpanded = !_sidebarExpanded;
                _sidebarTarget = _sidebarExpanded ? SIDEBAR_EXPANDED : SIDEBAR_COLLAPSED;
                _menuButton.Expanded = _sidebarExpanded;
                _menuButton.Invalidate();
            };
            _sidebar.Controls.Add(_menuButton);
            _menuButton.BringToFront();

            string[] navTitles = new string[] { "Mouse Buttons", "Keyboard & Macros", "Camera Flick", "Speed & Scroll", "Profiles & Device" };
            for (int i = 0; i < navTitles.Length; i++)
            {
                GoldButton b = TrackBtn(new GoldButton());
                b.Text = navTitles[i];
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Size = new Size(200, 46);
                b.Location = new Point(22, 88 + i * 56);
                b.ForeColor = Theme.Muted;
                int idx = i;
                b.Click += delegate
                {
                    SwitchPage(idx);
                    _sidebarExpanded = false;
                    _sidebarTarget = SIDEBAR_COLLAPSED;
                    _menuButton.Expanded = false;
                    _menuButton.Invalidate();
                };
                _navBtns[i] = b;
                _sidebarInner.Controls.Add(b);
            }

            ObsidianCard statusCard = new ObsidianCard();
            statusCard.Size = new Size(200, 96);
            statusCard.Location = new Point(22, 536);
            statusCard.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            _masterStatus = MakeLabel("ACTIVE", 10.5f, FontStyle.Bold, Theme.GoldLight, 16, 18);
            statusCard.Controls.Add(_masterStatus);
            statusCard.Controls.Add(MakeLabel("Press F8 to toggle", 8.5f, FontStyle.Regular, Theme.Muted, 16, 56));
            _hookStatus = MakeLabel("INPUT HOOKS STARTING", 7.5f, FontStyle.Bold, Theme.Muted, 16, 76);
            _hookStatus.AutoSize = false;
            _hookStatus.Size = new Size(170, 14);
            statusCard.Controls.Add(_hookStatus);

            _masterToggle = TrackToggle(new AnimatedToggle());
            _masterToggle.Location = new Point(128, 16);
            _masterToggle.Checked = _config.Enabled;
            _masterToggle.Pos = _config.Enabled ? 1f : 0f;
            _masterToggle.CheckedChanged += delegate
            {
                if (_config.Enabled != _masterToggle.Checked) SetEnabled(_masterToggle.Checked);
            };
            statusCard.Controls.Add(_masterToggle);
            _sidebarInner.Controls.Add(statusCard);

            UpdateMasterLabel();
        }

        private void Start120FpsLoop()
        {
            SetTimerResolution(true);
            _lastTicks = _clock.ElapsedTicks;
            _frameTimer = new System.Windows.Forms.Timer();
            _frameTimer.Interval = 8;
            _frameTimer.Tick += delegate
            {
                int actionResult = Interlocked.Exchange(ref _pendingActionResult, 0);
                if (actionResult == 1)
                {
                    _hookStatus.Text = "INPUT SENT";
                    _hookStatus.ForeColor = Theme.GoldLight;
                }
                else if (actionResult == 2)
                {
                    _hookStatus.Text = "INPUT BLOCKED - CHECK GAME/ADMIN";
                    _hookStatus.ForeColor = Theme.Danger;
                }

                long now = _clock.ElapsedTicks;
                float dt = (float)(now - _lastTicks) / Stopwatch.Frequency;
                if (dt < 0.0083f) return;
                _lastTicks = now;
                if (dt > 0.05f) dt = 0.05f;

                float diff = _sidebarTarget - _sidebarWidth;
                if (Math.Abs(diff) > 0.35f)
                {
                    _sidebarWidth += diff * (1f - (float)Math.Exp(-14f * dt));
                    int w = (int)Math.Round(_sidebarWidth);
                    if (_sidebar.Width != w)
                    {
                        _sidebar.SuspendLayout();
                        _sidebar.Width = w;
                        bool showInner = (w > 115);
                        if (_sidebarInner.Visible != showInner) _sidebarInner.Visible = showInner;
                        _sidebar.ResumeLayout(false);
                    }
                }

                // Tick micro-animations
                if (_menuButton.Visible) _menuButton.TickAnimation(dt);
                _actionPicker.TickAnimation(dt);
                for (int i = 0; i < _toggles.Count; i++) if (_toggles[i].Visible) _toggles[i].TickAnimation(dt);
                for (int i = 0; i < _sliders.Count; i++) if (_sliders[i].Visible) _sliders[i].TickAnimation(dt);
                for (int i = 0; i < _buttons.Count; i++) if (_buttons[i].Visible) _buttons[i].TickAnimation(dt);
                for (int i = 0; i < _pills.Count; i++) if (_pills[i].Visible) _pills[i].TickAnimation(dt);
            };
            _frameTimer.Start();
        }

        private Panel CreatePageHost() { Panel p = new Panel(); p.Dock = DockStyle.Fill; p.BackColor = Color.Transparent; return p; }

        private Panel BuildButtonsPage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Buttons & Click Timing", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Open the menu to switch tabs  •  Choose any action pill to edit a binding  •  F8 toggles remapping", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

            ObsidianCard mapCard = new ObsidianCard();
            mapCard.Size = new Size(730, 306);
            mapCard.Location = new Point(52, 108);
            page.Controls.Add(mapCard);

            MouseButtonId[] order = new MouseButtonId[] { MouseButtonId.XButton1, MouseButtonId.XButton2, MouseButtonId.Middle, MouseButtonId.Right, MouseButtonId.Left };
            string[] labels = new string[] { "Side Button 1 (Back)", "Side Button 2 (Forward)", "Middle Button (Wheel)", "Right Click", "Left Click (caution)" };

            int y = 24;
            for (int i = 0; i < order.Length; i++)
            {
                MouseButtonId btnId = order[i];
                string btnName = labels[i];
                mapCard.Controls.Add(MakeLabel(btnName, 10.5f, FontStyle.Regular, Theme.White, 28, y + 8));

                ActionPill pill = new ActionPill();
                pill.Size = new Size(348, 38);
                pill.Location = new Point(352, y);
                MouseButtonId captured = btnId;
                string capturedName = btnName;
                pill.Click += delegate
                {
                    ShowActionPicker(capturedName, pill.SelectedAction, delegate(BindAction chosen)
                    {
                        pill.SelectedAction = chosen;
                        pill.Invalidate();
                        _config.Current.Bindings[captured] = chosen;
                        _config.Save();
                    });
                };
                _pills.Add(pill);
                _pillMap[btnId] = pill;
                mapCard.Controls.Add(pill);
                y += 53;
            }

            ObsidianCard timingCard = new ObsidianCard();
            timingCard.Size = new Size(730, 198);
            timingCard.Location = new Point(52, 434);
            page.Controls.Add(timingCard);

            timingCard.Controls.Add(MakeLabel("Multi-Click Delay (2x / 3x / 4x Click)", 10.5f, FontStyle.Bold, Theme.White, 28, 22));
            _clickDelayVal = MakeLabel("15 ms", 11.5f, FontStyle.Bold, Theme.GoldLight, 636, 22);
            timingCard.Controls.Add(_clickDelayVal);

            _clickDelaySlider = TrackSlider(new GoldSlider());
            _clickDelaySlider.Minimum = 1; _clickDelaySlider.Maximum = 200;
            _clickDelaySlider.Size = new Size(674, 32); _clickDelaySlider.Location = new Point(28, 52);
            _clickDelaySlider.ValueChanged += delegate { _config.Current.ClickDelayMs = _clickDelaySlider.Value; _clickDelayVal.Text = _clickDelaySlider.Value + " ms"; if (!_loadingUi) _config.Save(); };
            timingCard.Controls.Add(_clickDelaySlider);

            timingCard.Controls.Add(MakeLabel("Fire Key Interval (Hold Rapid Click)", 10.5f, FontStyle.Bold, Theme.White, 28, 108));
            _fireDelayVal = MakeLabel("16 ms", 11.5f, FontStyle.Bold, Theme.GoldLight, 636, 108);
            timingCard.Controls.Add(_fireDelayVal);

            _fireDelaySlider = TrackSlider(new GoldSlider());
            _fireDelaySlider.Minimum = 1; _fireDelaySlider.Maximum = 200;
            _fireDelaySlider.Size = new Size(674, 32); _fireDelaySlider.Location = new Point(28, 138);
            _fireDelaySlider.ValueChanged += delegate { _config.Current.FireDelayMs = _fireDelaySlider.Value; _fireDelayVal.Text = _fireDelaySlider.Value + " ms"; if (!_loadingUi) _config.Save(); };
            timingCard.Controls.Add(_fireDelaySlider);

            return page;
        }

        private Panel BuildKeyboardPage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Keyboard & Macros", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Assign existing actions to keys on the Cosmic Byte Vanth or any standard Windows keyboard.", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

            ObsidianCard card = new ObsidianCard();
            card.Size = new Size(730, 490);
            card.Location = new Point(52, 108);
            page.Controls.Add(card);

            card.Controls.Add(MakeLabel("Keyboard bindings", 12f, FontStyle.Bold, Theme.White, 28, 20));
            GoldButton addKey = TrackBtn(new GoldButton());
            addKey.Text = "Add key binding";
            addKey.IsAccent = true;
            addKey.Size = new Size(180, 40);
            addKey.Location = new Point(28, 48);
            addKey.Click += delegate
            {
                _capturingKeyboardKey = true;
                _keyboardCaptureStatus.Text = "Press a key to bind (Esc cancels).";
                Activate();
                Focus();
            };
            card.Controls.Add(addKey);

            _keyboardCaptureStatus = MakeLabel("Choose a key, then select an action.", 9f, FontStyle.Regular, Theme.Muted, 226, 61);
            card.Controls.Add(_keyboardCaptureStatus);

            RoundedSearchField searchField = new RoundedSearchField();
            searchField.Location = new Point(28, 100);
            searchField.Size = new Size(674, 38);
            _keyboardSearch = searchField.Input;
            _keyboardSearch.TextChanged += delegate { RefreshKeyboardBindings(); };
            _keyboardSearch.GotFocus += delegate
            {
                if (_keyboardSearch.Text == KeyboardSearchHint) { _keyboardSearch.Clear(); _keyboardSearch.ForeColor = Theme.White; }
            };
            _keyboardSearch.LostFocus += delegate
            {
                if (_keyboardSearch.Text.Length == 0) { _keyboardSearch.Text = KeyboardSearchHint; _keyboardSearch.ForeColor = Theme.Muted; }
            };
            card.Controls.Add(searchField);

            _keyboardBindings = new FlowLayoutPanel();
            _keyboardBindings.Location = new Point(28, 148);
            _keyboardBindings.Size = new Size(674, 314);
            _keyboardBindings.FlowDirection = FlowDirection.TopDown;
            _keyboardBindings.WrapContents = false;
            _keyboardBindings.AutoScroll = true;
            _keyboardBindings.BackColor = Color.Transparent;
            card.Controls.Add(_keyboardBindings);
            _keyboardSearch.Text = KeyboardSearchHint;
            _keyboardSearch.ForeColor = Theme.Muted;
            RefreshKeyboardBindings();
            return page;
        }

        private void RefreshKeyboardBindings()
        {
            if (_keyboardBindings == null) return;
            for (int i = _keyboardBindings.Controls.Count - 1; i >= 0; i--)
                _keyboardBindings.Controls[i].Dispose();
            _keyboardBindings.Controls.Clear();
            _buttons.RemoveAll(delegate(GoldButton b) { return b.IsDisposed; });

            string query = _keyboardSearch.Text == KeyboardSearchHint ? "" : _keyboardSearch.Text.Trim();
            List<int> keys = new List<int>(_config.Current.KeyboardBindings.Keys);
            keys.Sort();
            int visible = 0;
            for (int i = 0; i < keys.Count; i++)
            {
                int vk = keys[i];
                BindAction action = _config.Current.KeyboardBindings[vk];
                string keyName = ((Keys)vk).ToString();
                ActionInfo actionInfo = ActionCatalog.Get(action);
                if (query.Length > 0 &&
                    keyName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                    actionInfo.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                    actionInfo.Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                Panel row = new Panel();
                row.Size = new Size(648, 52);
                row.Margin = new Padding(0, 0, 0, 6);
                row.BackColor = Theme.CardTop;

                Label keyLabel = MakeLabel(keyName, 10f, FontStyle.Bold, Theme.White, 12, 16);
                row.Controls.Add(keyLabel);

                GoldButton actionButton = TrackBtn(new GoldButton());
                actionButton.Text = actionInfo.Title;
                actionButton.Size = new Size(300, 38);
                actionButton.Location = new Point(150, 7);
                actionButton.Click += delegate
                {
                    ShowActionPicker(keyName, _config.Current.KeyboardBindings[vk], delegate(BindAction chosen)
                    {
                        if (chosen == BindAction.Default) _config.Current.KeyboardBindings.Remove(vk);
                        else _config.Current.KeyboardBindings[vk] = chosen;
                        _config.Save();
                        RefreshKeyboardBindings();
                    });
                };
                row.Controls.Add(actionButton);

                GoldButton removeButton = TrackBtn(new GoldButton());
                removeButton.Text = "Remove";
                removeButton.Size = new Size(92, 38);
                removeButton.Location = new Point(538, 7);
                removeButton.Click += delegate
                {
                    _config.Current.KeyboardBindings.Remove(vk);
                    _config.Save();
                    RefreshKeyboardBindings();
                };
                row.Controls.Add(removeButton);
                _keyboardBindings.Controls.Add(row);
                visible++;
            }

            if (visible == 0)
            {
                Label empty = MakeLabel(keys.Count == 0 ? "No keys mapped yet. Add a key binding to get started." : "No bindings match your search.", 9.5f, FontStyle.Regular, Theme.Muted, 12, 16);
                empty.Size = new Size(620, 30);
                _keyboardBindings.Controls.Add(empty);
            }
        }

        private Panel BuildFlickPage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Camera Flick", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Configure a straight left or right mouse movement and assign Camera Flick to a key or mouse button.", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

            ObsidianCard card = new ObsidianCard();
            card.Size = new Size(730, 440);
            card.Location = new Point(52, 108);
            page.Controls.Add(card);

            card.Controls.Add(MakeLabel("Flick angle", 12f, FontStyle.Bold, Theme.White, 28, 24));
            _flickAngleValue = MakeLabel(_config.FlickAngleDegrees + "°", 12f, FontStyle.Bold, Theme.GoldLight, 642, 24);
            card.Controls.Add(_flickAngleValue);
            _flickAngleSlider = TrackSlider(new GoldSlider());
            _flickAngleSlider.Minimum = 30;
            _flickAngleSlider.Maximum = 360;
            _flickAngleSlider.Value = _config.FlickAngleDegrees;
            _flickAngleSlider.Size = new Size(674, 32);
            _flickAngleSlider.Location = new Point(28, 56);
            _flickAngleSlider.ValueChanged += delegate
            {
                int snapped = Math.Max(30, Math.Min(360, ((_flickAngleSlider.Value + 15) / 30) * 30));
                if (_flickAngleSlider.Value != snapped) { _flickAngleSlider.Value = snapped; return; }
                _config.FlickAngleDegrees = snapped;
                _flickAngleValue.Text = snapped + "°";
                if (!_loadingUi) _config.Save();
            };
            card.Controls.Add(_flickAngleSlider);
            card.Controls.Add(MakeLabel("Select an angle in 30° steps.", 8.5f, FontStyle.Regular, Theme.Muted, 28, 91));

            card.Controls.Add(MakeLabel("Set direction per key or button", 12f, FontStyle.Bold, Theme.White, 28, 132));
            card.Controls.Add(MakeLabel("Choose Camera Flick Left or Camera Flick Right in that input's action picker.", 9f, FontStyle.Regular, Theme.Muted, 28, 160));

            card.Controls.Add(MakeLabel("Mouse movement for a 360° turn (game-specific)", 11f, FontStyle.Bold, Theme.White, 28, 210));
            _flickCountsValue = MakeLabel(_config.FlickMouseCountsPer360 + " counts", 11f, FontStyle.Bold, Theme.GoldLight, 620, 210);
            card.Controls.Add(_flickCountsValue);
            _flickCountsSlider = TrackSlider(new GoldSlider());
            _flickCountsSlider.Minimum = 1;
            _flickCountsSlider.Maximum = 10000;
            _flickCountsSlider.Value = _config.FlickMouseCountsPer360;
            _flickCountsSlider.Size = new Size(674, 32);
            _flickCountsSlider.Location = new Point(28, 242);
            _flickCountsSlider.ValueChanged += delegate
            {
                int snapped = Math.Max(1, Math.Min(10000, ((_flickCountsSlider.Value + 12) / 25) * 25));
                if (_flickCountsSlider.Value != snapped) { _flickCountsSlider.Value = snapped; return; }
                _config.FlickMouseCountsPer360 = snapped;
                _flickCountsValue.Text = snapped + " counts";
                if (!_loadingUi) _config.Save();
            };
            card.Controls.Add(_flickCountsSlider);

            card.Controls.Add(MakeLabel("Calibrate this value per game. Sensitivity and raw-input settings vary, so the degree amount is approximate.", 8.5f, FontStyle.Regular, Theme.Muted, 28, 294));
            return page;
        }

        private Panel BuildPerformancePage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Speed & Scroll", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Live Windows pointer speed, scroll wheel lines, and mouse acceleration.", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

            ObsidianCard card = new ObsidianCard();
            card.Size = new Size(730, 300);
            card.Location = new Point(52, 108);
            page.Controls.Add(card);

            int curSpeed = NativeMethods.GetMouseSpeed();
            card.Controls.Add(MakeLabel("Pointer Speed (1 - 20)", 11f, FontStyle.Bold, Theme.White, 28, 28));
            Label spVal = MakeLabel(curSpeed.ToString(), 11.5f, FontStyle.Bold, Theme.GoldLight, 656, 28);
            card.Controls.Add(spVal);

            GoldSlider spSlider = TrackSlider(new GoldSlider());
            spSlider.Minimum = 1; spSlider.Maximum = 20; spSlider.Value = curSpeed;
            spSlider.Size = new Size(674, 32); spSlider.Location = new Point(28, 60);
            spSlider.ValueChanged += delegate { spVal.Text = spSlider.Value.ToString(); NativeMethods.SetMouseSpeed(spSlider.Value); };
            card.Controls.Add(spSlider);

            int curScroll = NativeMethods.GetScrollLines();
            card.Controls.Add(MakeLabel("Scroll Wheel Speed (lines per notch)", 11f, FontStyle.Bold, Theme.White, 28, 122));
            Label scVal = MakeLabel(curScroll + " lines", 11.5f, FontStyle.Bold, Theme.GoldLight, 624, 122);
            card.Controls.Add(scVal);

            GoldSlider scSlider = TrackSlider(new GoldSlider());
            scSlider.Minimum = 1; scSlider.Maximum = 10; scSlider.Value = curScroll;
            scSlider.Size = new Size(674, 32); scSlider.Location = new Point(28, 154);
            scSlider.ValueChanged += delegate { scVal.Text = scSlider.Value + " lines"; NativeMethods.SetScrollLines(scSlider.Value); };
            card.Controls.Add(scSlider);

            card.Controls.Add(MakeLabel("Enhance Pointer Precision (Mouse Acceleration)", 10.5f, FontStyle.Bold, Theme.White, 28, 228));
            AnimatedToggle epToggle = TrackToggle(new AnimatedToggle());
            epToggle.Location = new Point(644, 222);
            epToggle.Checked = NativeMethods.GetEnhancePointerPrecision();
            epToggle.Pos = epToggle.Checked ? 1f : 0f;
            epToggle.CheckedChanged += delegate { NativeMethods.SetEnhancePointerPrecision(epToggle.Checked); };
            card.Controls.Add(epToggle);

            GoldButton winBtn = TrackBtn(new GoldButton());
            winBtn.Text = "Open Windows Mouse Properties";
            winBtn.Size = new Size(280, 44);
            winBtn.Location = new Point(52, 434);
            winBtn.Click += delegate { try { Process.Start("control.exe", "main.cpl"); } catch { } };
            page.Controls.Add(winBtn);

            return page;
        }

        private Panel BuildProfilesPage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Profiles & Devices", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Switch between saved bindings and view connected-device support.", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

            ObsidianCard profCard = new ObsidianCard();
            profCard.Size = new Size(730, 176);
            profCard.Location = new Point(52, 108);
            page.Controls.Add(profCard);

            for (int i = 0; i < 4; i++)
            {
                GoldButton b = TrackBtn(new GoldButton());
                b.Text = _config.Profiles[i].Name;
                b.Size = new Size(328, 52);
                b.Location = new Point(28 + (i % 2) * 346, 26 + (i / 2) * 68);
                int idx = i;
                b.Click += delegate { _config.ActiveProfileIndex = idx; _config.Save(); LoadProfileIntoUi(); };
                _profileBtns[i] = b;
                profCard.Controls.Add(b);
            }

            ObsidianCard hwCard = new ObsidianCard();
            hwCard.Size = new Size(730, 190);
            hwCard.Location = new Point(52, 306);
            page.Controls.Add(hwCard);

            hwCard.Controls.Add(MakeLabel("Kreo Harpy Hardware Controls", 12f, FontStyle.Bold, Theme.White, 28, 24));
            hwCard.Controls.Add(MakeLabel("DPI stages, 125-1000 Hz USB polling rate, and onboard RGB lighting are stored\non the mouse firmware via Kreo's proprietary USB driver.", 9.5f, FontStyle.Regular, Theme.Muted, 28, 58));

            GoldButton openKreo = TrackBtn(new GoldButton());
            openKreo.Text = "Open Kreo Harpy Software";
            openKreo.IsAccent = true;
            openKreo.Size = new Size(240, 44);
            openKreo.Location = new Point(28, 118);
            openKreo.Click += delegate { if (File.Exists(KreoExePath)) Process.Start(KreoExePath); else MessageBox.Show("Not found:\n" + KreoExePath, "CRUNE"); };
            hwCard.Controls.Add(openKreo);

            GoldButton resetBtn = TrackBtn(new GoldButton());
            resetBtn.Text = "Reset Active Profile";
            resetBtn.Size = new Size(190, 44);
            resetBtn.Location = new Point(284, 118);
            resetBtn.Click += delegate
            {
                MouseProfile p = _config.Current;
                foreach (MouseButtonId id in Enum.GetValues(typeof(MouseButtonId))) p.Bindings[id] = BindAction.Default;
                p.KeyboardBindings.Clear();
                p.ClickDelayMs = 15; p.FireDelayMs = 16;
                _config.Save(); LoadProfileIntoUi();
            };
            hwCard.Controls.Add(resetBtn);

            ObsidianCard keyboardCard = new ObsidianCard();
            keyboardCard.Size = new Size(730, 116);
            keyboardCard.Location = new Point(52, 510);
            page.Controls.Add(keyboardCard);
            keyboardCard.Controls.Add(MakeLabel("Cosmic Byte Vanth Keyboard", 11f, FontStyle.Bold, Theme.White, 24, 18));
            keyboardCard.Controls.Add(MakeLabel("Key remapping and macros work through Windows. Direct RGB or firmware controls are not available in this version.", 8.5f, FontStyle.Regular, Theme.Muted, 24, 52));

            return page;
        }

        private void SwitchPage(int index)
        {
            _activePageIndex = index;
            _pendingActionSelection = null;
            _actionPicker.Visible = false;
            _pageButtons.Visible = (index == 0);
            _pageKeyboard.Visible = (index == 1);
            _pageFlick.Visible = (index == 2);
            _pagePerf.Visible = (index == 3);
            _pageProfiles.Visible = (index == 4);
            for (int i = 0; i < _navBtns.Length; i++) { _navBtns[i].IsActiveNav = (i == index); _navBtns[i].Invalidate(); }
        }

        private void ShowActionPicker(string label, BindAction current, Action<BindAction> selection)
        {
            _pendingActionSelection = selection;
            _actionPicker.SetTarget(label, current);
            _pageButtons.Visible = false;
            _pageKeyboard.Visible = false;
            _pageFlick.Visible = false;
            _pagePerf.Visible = false;
            _pageProfiles.Visible = false;
            _actionPicker.Visible = true;
            _actionPicker.BringToFront();
        }

        private void LoadProfileIntoUi()
        {
            _loadingUi = true;
            MouseProfile p = _config.Current;
            foreach (KeyValuePair<MouseButtonId, ActionPill> kv in _pillMap)
            {
                BindAction act;
                if (!p.Bindings.TryGetValue(kv.Key, out act)) act = BindAction.Default;
                kv.Value.SelectedAction = act;
                kv.Value.Invalidate();
            }
            _clickDelaySlider.Value = Math.Max(1, Math.Min(200, p.ClickDelayMs));
            _clickDelayVal.Text = p.ClickDelayMs + " ms";
            _fireDelaySlider.Value = Math.Max(1, Math.Min(200, p.FireDelayMs));
            _fireDelayVal.Text = p.FireDelayMs + " ms";
            for (int i = 0; i < 4; i++) { if (_profileBtns[i] != null) { _profileBtns[i].IsAccent = (i == _config.ActiveProfileIndex); _profileBtns[i].Invalidate(); } }
            _loadingUi = false;
            RefreshKeyboardBindings();
        }

        private void UpdateMasterLabel()
        {
            _masterStatus.Text = _config.Enabled ? "ACTIVE" : "PAUSED";
            _masterStatus.ForeColor = _config.Enabled ? Theme.GoldLight : Theme.Danger;
            if (_masterToggle.Checked != _config.Enabled) _masterToggle.Checked = _config.Enabled;
            UpdateTrayStatus();
        }

        private void UpdateTrayStatus()
        {
            if (_trayIcon == null) return;
            _trayIcon.Text = _config.Enabled
                ? "CRUNE - ACTIVE | F8 pauses | F9 opens"
                : "CRUNE - PAUSED | F8 resumes | F9 opens";
            if (_toggleMenuItem != null)
                _toggleMenuItem.Text = _config.Enabled ? "Pause remapping (F8)" : "Resume remapping (F8)";
        }

        private void SetupTray()
        {
            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("Open CRUNE (F9)", delegate { ShowFromTray(); });
            _toggleMenuItem = new MenuItem("", delegate { ToggleEnabled(); });
            menu.MenuItems.Add(_toggleMenuItem);
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("Exit CRUNE (stop remapping)", delegate { ExitApp(); });
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = Icon != null ? Icon : SystemIcons.Application;
            _trayIcon.ContextMenu = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { ShowFromTray(); };
            _trayIcon.BalloonTipClicked += delegate { ShowFromTray(); };
            UpdateTrayStatus();
        }

        private void HideToTray()
        {
            // Keep input hooks and the message loop alive while the window is hidden.
            if (_frameTimer != null) _frameTimer.Stop();
            SetTimerResolution(false);
            Hide();
        }

        private void ShowFromTray()
        {
            SetTimerResolution(true);
            _lastTicks = _clock.ElapsedTicks;
            if (_frameTimer != null) _frameTimer.Start();
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void SetTimerResolution(bool enabled)
        {
            if (enabled && !_timerResolutionActive)
                _timerResolutionActive = NativeMethods.timeBeginPeriod(1) == 0;
            else if (!enabled && _timerResolutionActive)
            {
                NativeMethods.timeEndPeriod(1);
                _timerResolutionActive = false;
            }
        }

        private void ToggleEnabled()
        {
            SetEnabled(!_config.Enabled);
        }

        private void SetEnabled(bool enabled)
        {
            if (_config.Enabled == enabled) return;

            if (enabled)
            {
                if (!UninstallHooks())
                {
                    _config.Save();
                    UpdateMasterLabel();
                    return;
                }

                InstallHook();
                if (_hookId == IntPtr.Zero && _keyboardHookId == IntPtr.Zero)
                {
                    _config.Enabled = false;
                    _config.Save();
                    UpdateMasterLabel();
                    return;
                }
                _config.Enabled = true;
            }
            else
            {
                _config.Enabled = false;
                _fireActive = false;
                if (UninstallHooks()) SetHookStatus("INPUT HOOKS PAUSED", Theme.Muted);
            }

            _config.Save();
            UpdateMasterLabel();
        }

        private bool TryUnhook(ref IntPtr hook, out int error)
        {
            error = 0;
            if (hook == IntPtr.Zero) return true;
            if (NativeMethods.UnhookWindowsHookEx(hook))
            {
                hook = IntPtr.Zero;
                return true;
            }

            error = Marshal.GetLastWin32Error();
            if (error == NativeMethods.ERROR_INVALID_HOOK_HANDLE)
            {
                hook = IntPtr.Zero;
                return true;
            }
            return false;
        }

        private bool UninstallHooks()
        {
            int mouseError, keyboardError;
            bool mouseRemoved = TryUnhook(ref _hookId, out mouseError);
            bool keyboardRemoved = TryUnhook(ref _keyboardHookId, out keyboardError);
            if (mouseRemoved && keyboardRemoved) return true;

            string status = !mouseRemoved && !keyboardRemoved
                ? "HOOK RELEASE FAILED M:" + mouseError + " K:" + keyboardError
                : !mouseRemoved
                    ? "MOUSE HOOK RELEASE FAILED: " + mouseError
                    : "KEYBOARD HOOK RELEASE FAILED: " + keyboardError;
            SetHookStatus(status, Theme.Danger);
            return false;
        }

        private void SetHookStatus(string text, Color color)
        {
            if (_hookStatus == null) return;
            _hookStatus.Text = text;
            _hookStatus.ForeColor = color;
        }

        private void InstallHook()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
            {
                _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
                int mouseError = _hookId == IntPtr.Zero ? Marshal.GetLastWin32Error() : 0;
                _keyboardHookId = NativeMethods.SetWindowsHookExKeyboard(NativeMethods.WH_KEYBOARD_LL, _keyboardHookProc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
                int keyboardError = _keyboardHookId == IntPtr.Zero ? Marshal.GetLastWin32Error() : 0;

                if (_hookId == IntPtr.Zero && _keyboardHookId == IntPtr.Zero)
                {
                    _hookStatus.Text = "HOOKS FAILED M:" + mouseError + " K:" + keyboardError;
                    _hookStatus.ForeColor = Theme.Danger;
                }
                else if (_hookId == IntPtr.Zero)
                {
                    _hookStatus.Text = "MOUSE HOOK FAILED: " + mouseError;
                    _hookStatus.ForeColor = Theme.Danger;
                }
                else if (_keyboardHookId == IntPtr.Zero)
                {
                    _hookStatus.Text = "KEYBOARD HOOK FAILED: " + keyboardError;
                    _hookStatus.ForeColor = Theme.Danger;
                }
                else
                {
                    _hookStatus.Text = "INPUT HOOKS READY";
                    _hookStatus.ForeColor = Theme.GoldLight;
                }
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int msg = wParam.ToInt32();
            if (nCode < 0 || !_config.Enabled || msg == NativeMethods.WM_MOUSEMOVE || msg == NativeMethods.WM_MOUSEWHEEL || msg == NativeMethods.WM_MOUSEHWHEEL)
                return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);

            NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
            if (info.dwExtraInfo == NativeMethods.MAGIC_EXTRA_INFO)
                return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);

            bool isDown = false, isUp = false;
            MouseButtonId? btn = null;
            if (msg == NativeMethods.WM_LBUTTONDOWN) { btn = MouseButtonId.Left; isDown = true; }
            else if (msg == NativeMethods.WM_LBUTTONUP) { btn = MouseButtonId.Left; isUp = true; }
            else if (msg == NativeMethods.WM_RBUTTONDOWN) { btn = MouseButtonId.Right; isDown = true; }
            else if (msg == NativeMethods.WM_RBUTTONUP) { btn = MouseButtonId.Right; isUp = true; }
            else if (msg == NativeMethods.WM_MBUTTONDOWN) { btn = MouseButtonId.Middle; isDown = true; }
            else if (msg == NativeMethods.WM_MBUTTONUP) { btn = MouseButtonId.Middle; isUp = true; }
            else if (msg == NativeMethods.WM_XBUTTONDOWN || msg == NativeMethods.WM_XBUTTONUP)
            {
                int xBtn = (int)((info.mouseData >> 16) & 0xFFFF);
                if (xBtn == NativeMethods.XBUTTON1) btn = MouseButtonId.XButton1;
                else if (xBtn == NativeMethods.XBUTTON2) btn = MouseButtonId.XButton2;
                isDown = (msg == NativeMethods.WM_XBUTTONDOWN);
                isUp = (msg == NativeMethods.WM_XBUTTONUP);
            }

            if (btn.HasValue)
            {
                BindAction action;
                if (_config.Current.Bindings.TryGetValue(btn.Value, out action) && action != BindAction.Default)
                {
                    if (action == BindAction.FireHold)
                    {
                        if (isDown && !_fireActive)
                        {
                            _fireActive = true;
                            int fd = _config.Current.FireDelayMs;
                            ThreadPool.QueueUserWorkItem(delegate
                            {
                                while (_fireActive && _config.Enabled)
                                {
                                    bool sent = NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP, 0);
                                    Interlocked.Exchange(ref _pendingActionResult, sent ? 1 : 2);
                                    if (!sent) { _fireActive = false; break; }
                                    Thread.Sleep(Math.Max(1, Math.Min(250, fd)));
                                }
                            });
                        }
                        else if (isUp) _fireActive = false;
                    }
                    else if (isDown && action != BindAction.Disabled)
                    {
                        BindAction ac = action; int dc = _config.Current.ClickDelayMs;
                        QueueAction(ac, dc);
                    }
                    if (isDown || isUp) return new IntPtr(1);
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            int message = wParam.ToInt32();
            if (nCode < 0 || !_config.Enabled ||
                (message != NativeMethods.WM_KEYDOWN && message != NativeMethods.WM_SYSKEYDOWN &&
                 message != NativeMethods.WM_KEYUP && message != NativeMethods.WM_SYSKEYUP))
                return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);

            NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
            if ((info.flags & NativeMethods.LLKHF_INJECTED) != 0 || info.dwExtraInfo == NativeMethods.MAGIC_EXTRA_INFO)
                return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);

            Form activeForm = Form.ActiveForm;
            if (activeForm == this || (activeForm != null && activeForm.Owner == this))
                return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);

            int key = (int)info.vkCode;
            if (key == (int)Keys.F8 || key == (int)Keys.F9)
                return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);

            BindAction action;
            if (!_config.Current.KeyboardBindings.TryGetValue(key, out action) || action == BindAction.Default)
                return NativeMethods.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);

            bool isDown = message == NativeMethods.WM_KEYDOWN || message == NativeMethods.WM_SYSKEYDOWN;
            bool isUp = message == NativeMethods.WM_KEYUP || message == NativeMethods.WM_SYSKEYUP;
            if (action == BindAction.FireHold)
            {
                if (isDown && !_fireActive)
                {
                    _fireActive = true;
                    int fireDelay = _config.Current.FireDelayMs;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        while (_fireActive && _config.Enabled)
                        {
                            bool sent = NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP, 0);
                            Interlocked.Exchange(ref _pendingActionResult, sent ? 1 : 2);
                            if (!sent) { _fireActive = false; break; }
                            Thread.Sleep(Math.Max(1, Math.Min(250, fireDelay)));
                        }
                    });
                }
                else if (isUp) _fireActive = false;
            }
            else if (isDown && action != BindAction.Disabled)
                QueueAction(action, _config.Current.ClickDelayMs);

            return new IntPtr(1);
        }

        private void QueueAction(BindAction action, int delayMs)
        {
            int angle = _config.FlickAngleDegrees;
            bool right = _config.FlickRight;
            int counts = _config.FlickMouseCountsPer360;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool sent = ExecuteAction(action, delayMs, angle, right, counts);
                Interlocked.Exchange(ref _pendingActionResult, sent ? 1 : 2);
            });
        }

        private static bool ExecuteAction(BindAction action, int delayMs, int flickAngleDegrees, bool flickRight, int flickMouseCountsPer360)
        {
            switch (action)
            {
                case BindAction.LeftClick: return NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP, 0);
                case BindAction.RightClick: return NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_RIGHTDOWN, NativeMethods.MOUSEEVENTF_RIGHTUP, 0);
                case BindAction.MiddleClick: return NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_MIDDLEDOWN, NativeMethods.MOUSEEVENTF_MIDDLEUP, 0);
                case BindAction.Backward: return NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1);
                case BindAction.Forward: return NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON2);
                case BindAction.DoubleClick: return NativeMethods.SendMultiLeftClick(2, delayMs);
                case BindAction.TripleClick: return NativeMethods.SendMultiLeftClick(3, delayMs);
                case BindAction.QuadraClick: return NativeMethods.SendMultiLeftClick(4, delayMs);
                case BindAction.Copy: return NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_C);
                case BindAction.Paste: return NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_V);
                case BindAction.Undo: return NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_Z);
                case BindAction.SelectAll: return NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_A);
                case BindAction.Search: return NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_F);
                case BindAction.CloseWindow: return NativeMethods.SendKeyCombo(NativeMethods.VK_MENU, NativeMethods.VK_F4);
                case BindAction.ShowDesktop: return NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_D);
                case BindAction.FileExplorer: return NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_E);
                case BindAction.LockPC: return NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_L);
                case BindAction.PlayPause: return NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_PLAY_PAUSE);
                case BindAction.NextTrack: return NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_NEXT_TRACK);
                case BindAction.PrevTrack: return NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_PREV_TRACK);
                case BindAction.StopMedia: return NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_STOP);
                case BindAction.VolUp: return NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_UP);
                case BindAction.VolDown: return NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_DOWN);
                case BindAction.Mute: return NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_MUTE);
                case BindAction.Calculator: return NativeMethods.SendSingleKey(NativeMethods.VK_LAUNCH_APP2);
                case BindAction.Browser: return NativeMethods.SendSingleKey(NativeMethods.VK_BROWSER_HOME);
                case BindAction.CameraFlick: return NativeMethods.SendCameraFlick(flickRight, flickAngleDegrees, flickMouseCountsPer360);
                case BindAction.CameraFlickLeft: return NativeMethods.SendCameraFlick(false, flickAngleDegrees, flickMouseCountsPer360);
                case BindAction.CameraFlickRight: return NativeMethods.SendCameraFlick(true, flickAngleDegrees, flickMouseCountsPer360);
                default: return false;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (_capturingKeyboardKey)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                _capturingKeyboardKey = false;
                if (e.KeyCode == Keys.Escape)
                {
                    _keyboardCaptureStatus.Text = "Key binding canceled.";
                    return;
                }
                if (e.KeyCode == Keys.F8 || e.KeyCode == Keys.F9)
                {
                    _keyboardCaptureStatus.Text = "F8 and F9 are reserved by CRUNE V7.";
                    return;
                }

                int key = e.KeyValue;
                BindAction current;
                if (!_config.Current.KeyboardBindings.TryGetValue(key, out current)) current = BindAction.Default;
                string keyName = ((Keys)key).ToString();
                ShowActionPicker(keyName, current, delegate(BindAction chosen)
                {
                    if (chosen == BindAction.Default) _config.Current.KeyboardBindings.Remove(key);
                    else _config.Current.KeyboardBindings[key] = chosen;
                    _config.Save();
                    _keyboardCaptureStatus.Text = keyName + " binding updated.";
                    RefreshKeyboardBindings();
                });
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_ID_TOGGLE) { ToggleEnabled(); return; }
                if (id == HOTKEY_ID_SHOW) { if (Visible) HideToTray(); else ShowFromTray(); return; }
            }
            if (m.Msg == WM_CRUNE_SHOW) { ShowFromTray(); return; }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Hide to tray on X so macros keep running at ~0% CPU!
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (_trayIcon != null && _trayIcon.Visible)
                {
                    string message = _config.Enabled
                        ? "Remapping is still active. Reopen CRUNE from the system tray, or use Exit to stop it."
                        : "CRUNE is in the system tray, but remapping is paused.";
                    _trayIcon.ShowBalloonTip(3500, "CRUNE running in tray", message, ToolTipIcon.Info);
                }
                HideToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        private void ExitApp()
        {
            _exiting = true;
            _fireActive = false;
            if (_frameTimer != null) _frameTimer.Stop();
            SetTimerResolution(false);
            NativeMethods.UnregisterHotKey(Handle, HOTKEY_ID_TOGGLE);
            NativeMethods.UnregisterHotKey(Handle, HOTKEY_ID_SHOW);
            if (_hookId != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_hookId); _hookId = IntPtr.Zero; }
            if (_keyboardHookId != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_keyboardHookId); _keyboardHookId = IntPtr.Zero; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            Application.Exit();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            NativeMethods.SetProcessDPIAware();
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "CRUNEV7SingleInstanceMutex", out createdNew))
            {
                if (!createdNew)
                {
                    IntPtr existingWindow = NativeMethods.FindWindow(null, MainForm.WindowTitle);
                    bool showRequested = existingWindow != IntPtr.Zero &&
                        NativeMethods.PostMessage(existingWindow, MainForm.WM_CRUNE_SHOW, IntPtr.Zero, IntPtr.Zero);
                    if (!showRequested)
                        showRequested = NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, MainForm.WM_CRUNE_SHOW, IntPtr.Zero, IntPtr.Zero);
                    if (!showRequested)
                        MessageBox.Show("CRUNE is already running, but its window could not be reopened. Use the CRUNE tray icon to open it.",
                            MainForm.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
