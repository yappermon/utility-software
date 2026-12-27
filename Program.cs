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
        Browser = 28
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
            new ActionInfo(BindAction.Browser, "Web Browser", "Media", "APP", "Open default browser")
        };

        public static ActionInfo Get(BindAction act)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Action == act) return All[i];
            return All[0];
        }
    }

    internal static class NativeMethods
    {
        public const int WH_MOUSE_LL = 14;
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

        public const int XBUTTON1 = 0x0001;
        public const int XBUTTON2 = 0x0002;
        public const int INPUT_MOUSE = 0;
        public const int INPUT_KEYBOARD = 1;

        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_XDOWN = 0x0080;
        public const uint MOUSEEVENTF_XUP = 0x0100;

        public const uint KEYEVENTF_KEYUP = 0x0002;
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
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

        public static readonly UIntPtr MAGIC_EXTRA_INFO = new UIntPtr(0x4D42494EU);

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x; public int y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public int type; public InputUnion U; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public UIntPtr dwExtraInfo; }

        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint period);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern int RegisterWindowMessage(string lpString);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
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
            }
            catch { }
        }

        public static void SendMouseClick(uint downFlag, uint upFlag, uint mouseData)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_MOUSE; inputs[0].U.mi.dwFlags = downFlag; inputs[0].U.mi.mouseData = mouseData; inputs[0].U.mi.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_MOUSE; inputs[1].U.mi.dwFlags = upFlag; inputs[1].U.mi.mouseData = mouseData; inputs[1].U.mi.dwExtraInfo = MAGIC_EXTRA_INFO;
            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendMultiLeftClick(int count, int delayMs)
        {
            int safe = Math.Max(1, Math.Min(250, delayMs));
            for (int i = 0; i < count; i++)
            {
                SendMouseClick(MOUSEEVENTF_LEFTDOWN, MOUSEEVENTF_LEFTUP, 0);
                if (i < count - 1) Thread.Sleep(safe);
            }
        }

        public static void SendKeyCombo(ushort modifier, ushort keyVk)
        {
            INPUT[] inputs = new INPUT[4];
            inputs[0].type = INPUT_KEYBOARD; inputs[0].U.ki.wVk = modifier; inputs[0].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_KEYBOARD; inputs[1].U.ki.wVk = keyVk; inputs[1].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[2].type = INPUT_KEYBOARD; inputs[2].U.ki.wVk = keyVk; inputs[2].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[2].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[3].type = INPUT_KEYBOARD; inputs[3].U.ki.wVk = modifier; inputs[3].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[3].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            SendInput(4, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void SendSingleKey(ushort keyVk)
        {
            INPUT[] inputs = new INPUT[2];
            inputs[0].type = INPUT_KEYBOARD; inputs[0].U.ki.wVk = keyVk; inputs[0].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            inputs[1].type = INPUT_KEYBOARD; inputs[1].U.ki.wVk = keyVk; inputs[1].U.ki.dwFlags = KEYEVENTF_KEYUP; inputs[1].U.ki.dwExtraInfo = MAGIC_EXTRA_INFO;
            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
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
                    }
                    else
                    {
                        MouseProfile p = cfg.Profiles[section];
                        if (key == "Name") p.Name = val;
                        else if (key == "ClickDelayMs") { int d; if (int.TryParse(val, out d)) p.ClickDelayMs = Math.Max(1, Math.Min(200, d)); }
                        else if (key == "FireDelayMs") { int d; if (int.TryParse(val, out d)) p.FireDelayMs = Math.Max(1, Math.Min(200, d)); }
                        else { try { p.Bindings[(MouseButtonId)Enum.Parse(typeof(MouseButtonId), key, true)] = (BindAction)Enum.Parse(typeof(BindAction), val, true); } catch { } }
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
            for (int i = 0; i < 4; i++)
            {
                MouseProfile p = Profiles[i];
                lines.Add(""); lines.Add("[Profile" + i + "]");
                lines.Add("Name=" + p.Name);
                lines.Add("ClickDelayMs=" + p.ClickDelayMs);
                lines.Add("FireDelayMs=" + p.FireDelayMs);
                foreach (KeyValuePair<MouseButtonId, BindAction> kv in p.Bindings) lines.Add(kv.Key.ToString() + "=" + kv.Value.ToString());
            }
            File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
        }
    }

    internal static class Theme
    {
        public static readonly Color PitchBlack = Color.FromArgb(5, 5, 7);
        public static readonly Color Obsidian = Color.FromArgb(13, 13, 16);
        public static readonly Color CardTop = Color.FromArgb(20, 20, 24);
        public static readonly Color CardBottom = Color.FromArgb(12, 12, 15);
        public static readonly Color CardBorder = Color.FromArgb(46, 42, 34);
        public static readonly Color ControlBg = Color.FromArgb(25, 25, 29);
        public static readonly Color Gold = Color.FromArgb(212, 175, 55);
        public static readonly Color GoldLight = Color.FromArgb(245, 215, 122);
        public static readonly Color GoldDim = Color.FromArgb(105, 86, 32);
        public static readonly Color White = Color.FromArgb(250, 250, 250);
        public static readonly Color Muted = Color.FromArgb(148, 148, 158);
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
                            bmp.SetPixel(x, y, Color.FromArgb(weave + noise, 255, 242, 200));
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
        public Color TopColor = Theme.PitchBlack;
        public Color BottomColor = Theme.Obsidian;
        public bool AmbientGoldGlow = true;
        private Bitmap _cache;

        public TexturedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        private void EnsureCache()
        {
            if (Width <= 0 || Height <= 0) return;
            if (_cache != null && _cache.Width == Width && _cache.Height == Height) return;
            if (_cache != null) _cache.Dispose();
            _cache = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(_cache))
            {
                Rectangle r = new Rectangle(0, 0, Width, Height);
                using (LinearGradientBrush bg = new LinearGradientBrush(r, TopColor, BottomColor, 140f))
                    g.FillRectangle(bg, r);
                if (AmbientGoldGlow)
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
        public int CornerRadius = 14;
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

            using (GraphicsPath path = Theme.RoundedRect(r, 10))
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

    // Sleek selector pill that opens our custom ActionPickerForm
    public class ActionPill : Control
    {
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
            using (GraphicsPath path = Theme.RoundedRect(r, 10))
            {
                using (SolidBrush bg = new SolidBrush(Theme.ControlBg)) e.Graphics.FillPath(bg, path);
                if (_hoverAmt > 0.01f)
                    using (SolidBrush g = new SolidBrush(Color.FromArgb((int)(24 * _hoverAmt), Theme.GoldLight)))
                        e.Graphics.FillPath(g, path);
                Color bc = isCustom ? Color.FromArgb(120 + (int)(80 * _hoverAmt), Theme.Gold) : Color.FromArgb(55 + (int)(65 * _hoverAmt), Theme.GoldDim);
                using (Pen border = new Pen(bc, 1f)) e.Graphics.DrawPath(border, path);
            }

            // Gold/matte badge tag on the left
            Rectangle badge = new Rectangle(8, 8, 62, Height - 16);
            using (GraphicsPath bp = Theme.RoundedRect(badge, 6))
            using (SolidBrush bb = new SolidBrush(isCustom ? Theme.Gold : Color.FromArgb(42, 42, 48)))
                e.Graphics.FillPath(bb, bp);
            TextRenderer.DrawText(e.Graphics, info.Tag, new Font("Segoe UI", 7.5f, FontStyle.Bold), badge,
                isCustom ? Theme.PitchBlack : Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Title text
            Rectangle tr = new Rectangle(80, 0, Width - 110, Height);
            TextRenderer.DrawText(e.Graphics, info.Title, new Font("Segoe UI", 9.5f, FontStyle.Bold), tr,
                isCustom ? Theme.White : Theme.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            // Subtle chevron
            Rectangle cr = new Rectangle(Width - 30, 0, 22, Height);
            TextRenderer.DrawText(e.Graphics, "›", new Font("Segoe UI", 13f, FontStyle.Bold), cr,
                Theme.Gold, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // Custom high-end Obsidian Gold Action Picker modal
    public class ActionPickerForm : Form
    {
        public BindAction ChosenAction { get; private set; }
        private string _activeCat = "All";
        private TextBox _searchBox;
        private FlowLayoutPanel _grid;
        private GoldButton[] _catBtns;
        private readonly string[] _cats = new string[] { "All", "Mouse", "Multi-Click", "Shortcuts", "Media" };

        public ActionPickerForm(string buttonLabel, BindAction current)
        {
            ChosenAction = current;
            AutoScaleMode = AutoScaleMode.None;
            Text = "Choose Action — " + buttonLabel;
            Size = new Size(640, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.PitchBlack;
            ForeColor = Theme.White;
            Font = new Font("Segoe UI", 9.5f);

            TexturedPanel bg = new TexturedPanel();
            bg.Dock = DockStyle.Fill;
            Controls.Add(bg);

            Label title = new Label();
            title.Text = "Select Action for " + buttonLabel;
            title.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
            title.ForeColor = Theme.GoldLight;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(22, 18);
            bg.Controls.Add(title);

            // Search bar inside subtle obsidian border
            Panel searchWrap = new Panel();
            searchWrap.Size = new Size(580, 34);
            searchWrap.Location = new Point(22, 54);
            searchWrap.BackColor = Theme.ControlBg;
            searchWrap.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Theme.GoldDim, 1f)) pe.Graphics.DrawRectangle(p, 0, 0, searchWrap.Width - 1, searchWrap.Height - 1);
            };
            _searchBox = new TextBox();
            _searchBox.BorderStyle = BorderStyle.None;
            _searchBox.BackColor = Theme.ControlBg;
            _searchBox.ForeColor = Theme.White;
            _searchBox.Font = new Font("Segoe UI", 10f);
            _searchBox.Location = new Point(10, 7);
            _searchBox.Width = 560;
            _searchBox.TextChanged += delegate { PopulateCards(); };
            searchWrap.Controls.Add(_searchBox);
            bg.Controls.Add(searchWrap);

            // Category chips
            _catBtns = new GoldButton[_cats.Length];
            int cx = 22;
            for (int i = 0; i < _cats.Length; i++)
            {
                GoldButton cb = new GoldButton();
                cb.Text = _cats[i];
                cb.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                cb.Size = new Size(108, 32);
                cb.Location = new Point(cx, 100);
                string cat = _cats[i];
                cb.Click += delegate { _activeCat = cat; UpdateCatButtons(); PopulateCards(); };
                _catBtns[i] = cb;
                bg.Controls.Add(cb);
                cx += 116;
            }

            _grid = new FlowLayoutPanel();
            _grid.Location = new Point(20, 144);
            _grid.Size = new Size(588, 326);
            _grid.BackColor = Color.Transparent;
            _grid.AutoScroll = true;
            bg.Controls.Add(_grid);

            UpdateCatButtons();
            PopulateCards();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.EnableModernFrame(Handle);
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
            string q = _searchBox.Text.Trim().ToLowerInvariant();
            _grid.SuspendLayout();
            _grid.Controls.Clear();
            foreach (ActionInfo info in ActionCatalog.All)
            {
                if (_activeCat != "All" && info.Category != _activeCat) continue;
                if (q.Length > 0 && !info.Title.ToLowerInvariant().Contains(q) && !info.Tag.ToLowerInvariant().Contains(q) && !info.Desc.ToLowerInvariant().Contains(q)) continue;

                bool isCur = (info.Action == ChosenAction);
                Panel card = new Panel();
                card.Size = new Size(276, 58);
                card.Margin = new Padding(4);
                card.Cursor = Cursors.Hand;
                card.BackColor = isCur ? Color.FromArgb(44, 38, 18) : Theme.CardTop;

                ActionInfo captured = info;
                card.Paint += delegate(object s, PaintEventArgs pe)
                {
                    pe.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    pe.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    Rectangle r = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                    using (GraphicsPath gp = Theme.RoundedRect(r, 10))
                    using (Pen border = new Pen(isCur ? Theme.Gold : Theme.CardBorder, isCur ? 1.5f : 1f))
                        pe.Graphics.DrawPath(border, gp);

                    Rectangle tagRect = new Rectangle(10, 16, 56, 26);
                    using (GraphicsPath tp = Theme.RoundedRect(tagRect, 6))
                    using (SolidBrush tb = new SolidBrush(isCur ? Theme.Gold : Theme.ControlBg))
                        pe.Graphics.FillPath(tb, tp);
                    TextRenderer.DrawText(pe.Graphics, captured.Tag, new Font("Segoe UI", 7.2f, FontStyle.Bold), tagRect,
                        isCur ? Theme.PitchBlack : Theme.GoldLight, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                    TextRenderer.DrawText(pe.Graphics, captured.Title, new Font("Segoe UI", 9.5f, FontStyle.Bold),
                        new Point(76, 10), Theme.White);
                    TextRenderer.DrawText(pe.Graphics, captured.Desc, new Font("Segoe UI", 7.5f),
                        new Point(76, 32), Theme.Muted);
                };
                card.Click += delegate
                {
                    ChosenAction = captured.Action;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                _grid.Controls.Add(card);
            }
            _grid.ResumeLayout();
        }
    }

    public class MainForm : Form
    {
        private const int HOTKEY_ID_TOGGLE = 9001;
        private const int HOTKEY_ID_SHOW = 9002;
        public static readonly int WM_CRUNE_SHOW = NativeMethods.RegisterWindowMessage("CRUNE_SHOW_EXISTING_WINDOW");
        private const int SIDEBAR_COLLAPSED = 22;
        private const int SIDEBAR_EXPANDED = 244;
        private static readonly string KreoExePath = @"C:\Program Files (x86)\Kreo Harpy Gaming Mouse\DevDock.exe";

        private readonly BindConfig _config;
        private IntPtr _hookId = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _hookProc;
        private bool _exiting = false;
        private volatile bool _fireActive = false;
        private bool _loadingUi = false;

        // 60 FPS Stopwatch animation engine
        private System.Windows.Forms.Timer _frameTimer;
        private Stopwatch _clock = Stopwatch.StartNew();
        private long _lastTicks = 0;

        private NotifyIcon _trayIcon;
        private TexturedPanel _sidebar;
        private Panel _sidebarInner;
        private float _sidebarTarget = SIDEBAR_COLLAPSED;
        private float _sidebarWidth = SIDEBAR_COLLAPSED;
        private bool _sidebarPinned = false;
        private Label _railChevron;
        private GoldButton _pinBtn;

        private List<AnimatedToggle> _toggles = new List<AnimatedToggle>();
        private List<GoldSlider> _sliders = new List<GoldSlider>();
        private List<GoldButton> _buttons = new List<GoldButton>();
        private List<ActionPill> _pills = new List<ActionPill>();

        private AnimatedToggle _masterToggle;
        private Label _masterStatus;
        private TexturedPanel _contentArea;
        private Panel _pageButtons;
        private Panel _pagePerf;
        private Panel _pageProfiles;
        private GoldButton[] _navBtns = new GoldButton[3];
        private GoldButton[] _profileBtns = new GoldButton[4];

        private Dictionary<MouseButtonId, ActionPill> _pillMap = new Dictionary<MouseButtonId, ActionPill>();
        private GoldSlider _clickDelaySlider;
        private Label _clickDelayVal;
        private GoldSlider _fireDelaySlider;
        private Label _fireDelayVal;

        public MainForm()
        {
            _config = BindConfig.Load();
            _hookProc = HookCallback;

            AutoScaleMode = AutoScaleMode.None;
            Text = "CRUNE";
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
            Start60FpsLoop();
            InstallHook();
            NativeMethods.RegisterHotKey(Handle, HOTKEY_ID_TOGGLE, 0, NativeMethods.VK_F8);
            NativeMethods.RegisterHotKey(Handle, HOTKEY_ID_SHOW, 0, NativeMethods.VK_F9);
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
            _pagePerf = BuildPerformancePage();
            _pageProfiles = BuildProfilesPage();
            _contentArea.Controls.Add(_pageButtons);
            _contentArea.Controls.Add(_pagePerf);
            _contentArea.Controls.Add(_pageProfiles);

            _sidebar = new TexturedPanel();
            _sidebar.TopColor = Color.FromArgb(11, 11, 14);
            _sidebar.BottomColor = Color.FromArgb(6, 6, 8);
            _sidebar.AmbientGoldGlow = false;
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

            _railChevron = MakeLabel("›", 15f, FontStyle.Bold, Theme.Gold, 4, 300);
            _railChevron.Cursor = Cursors.Hand;
            _sidebar.Controls.Add(_railChevron);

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
            miniLogo.Location = new Point(20, 22);
            miniLogo.SizeMode = PictureBoxSizeMode.Zoom;
            miniLogo.BackColor = Color.Transparent;
            if (Icon != null) miniLogo.Image = Icon.ToBitmap();
            _sidebarInner.Controls.Add(miniLogo);

            _sidebarInner.Controls.Add(MakeLabel("CRUNE", 15f, FontStyle.Bold, Theme.GoldLight, 60, 21));
            _sidebarInner.Controls.Add(MakeLabel("OBSIDIAN GOLD", 7f, FontStyle.Bold, Theme.Muted, 62, 47));

            _pinBtn = TrackBtn(new GoldButton());
            _pinBtn.Text = "Pin Menu";
            _pinBtn.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _pinBtn.Size = new Size(88, 28);
            _pinBtn.Location = new Point(22, 72);
            _pinBtn.Click += delegate
            {
                _sidebarPinned = !_sidebarPinned;
                _pinBtn.IsActiveNav = _sidebarPinned;
                _pinBtn.Text = _sidebarPinned ? "Pinned" : "Pin Menu";
                _pinBtn.Invalidate();
            };
            _sidebarInner.Controls.Add(_pinBtn);

            string[] navTitles = new string[] { "Buttons & Macros", "Speed & Scroll", "Profiles & Device" };
            for (int i = 0; i < 3; i++)
            {
                GoldButton b = TrackBtn(new GoldButton());
                b.Text = navTitles[i];
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.Size = new Size(200, 46);
                b.Location = new Point(22, 122 + i * 56);
                b.ForeColor = Theme.Muted;
                int idx = i;
                b.Click += delegate { SwitchPage(idx); if (!_sidebarPinned) _sidebarTarget = SIDEBAR_COLLAPSED; };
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

            _masterToggle = TrackToggle(new AnimatedToggle());
            _masterToggle.Location = new Point(128, 16);
            _masterToggle.Checked = _config.Enabled;
            _masterToggle.Pos = _config.Enabled ? 1f : 0f;
            _masterToggle.CheckedChanged += delegate
            {
                _config.Enabled = _masterToggle.Checked;
                _config.Save();
                UpdateMasterLabel();
            };
            statusCard.Controls.Add(_masterToggle);
            _sidebarInner.Controls.Add(statusCard);

            UpdateMasterLabel();
        }

        private void Start60FpsLoop()
        {
            _lastTicks = _clock.ElapsedTicks;
            _frameTimer = new System.Windows.Forms.Timer();
            _frameTimer.Interval = 8; // combined with timeBeginPeriod(1) => crisp ~60 FPS
            _frameTimer.Tick += delegate
            {
                long now = _clock.ElapsedTicks;
                float dt = (float)(now - _lastTicks) / Stopwatch.Frequency;
                if (dt < 0.012f) return; // Cap around ~60-80 FPS
                _lastTicks = now;
                if (dt > 0.05f) dt = 0.05f;

                // Smooth hover sidebar animation
                Point pt = PointToClient(Cursor.Position);
                bool inside = ClientRectangle.Contains(pt);
                if (_sidebarPinned) _sidebarTarget = SIDEBAR_EXPANDED;
                else if (inside && pt.X <= (_sidebarWidth + 6)) _sidebarTarget = SIDEBAR_EXPANDED;
                else _sidebarTarget = SIDEBAR_COLLAPSED;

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
                        _railChevron.Visible = (w < 60);
                        _railChevron.Top = Math.Max(40, (_sidebar.Height - _railChevron.Height) / 2);
                        _sidebar.ResumeLayout(false);
                    }
                }

                // Tick micro-animations
                for (int i = 0; i < _toggles.Count; i++) _toggles[i].TickAnimation(dt);
                for (int i = 0; i < _sliders.Count; i++) _sliders[i].TickAnimation(dt);
                for (int i = 0; i < _buttons.Count; i++) _buttons[i].TickAnimation(dt);
                for (int i = 0; i < _pills.Count; i++) _pills[i].TickAnimation(dt);
            };
            _frameTimer.Start();
        }

        private Panel CreatePageHost() { Panel p = new Panel(); p.Dock = DockStyle.Fill; p.BackColor = Color.Transparent; return p; }

        private Panel BuildButtonsPage()
        {
            Panel page = CreatePageHost();
            page.Controls.Add(MakeLabel("Buttons & Click Timing", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Hover the left gold rail to switch tabs  •  Click any pill to open Action Picker  •  F8 toggles", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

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
                    using (ActionPickerForm dlg = new ActionPickerForm(capturedName, pill.SelectedAction))
                    {
                        if (dlg.ShowDialog(this) == DialogResult.OK)
                        {
                            BindAction chosen = dlg.ChosenAction;
                            if (captured == MouseButtonId.Left && chosen != BindAction.Default && chosen != BindAction.LeftClick)
                            {
                                DialogResult dr = MessageBox.Show("Rebinding Left Click may make clicking difficult.\nPress F8 anytime to pause.\n\nContinue?",
                                    "Confirm Left Click Rebind", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                                if (dr != DialogResult.Yes) return;
                            }
                            pill.SelectedAction = chosen;
                            pill.Invalidate();
                            _config.Current.Bindings[captured] = chosen;
                            _config.Save();
                        }
                    }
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
            page.Controls.Add(MakeLabel("Profiles & Kreo Harpy", 22f, FontStyle.Bold, Theme.White, 52, 24));
            page.Controls.Add(MakeLabel("Switch between 4 saved profiles or launch Kreo Harpy for hardware DPI / RGB / Polling.", 9.5f, FontStyle.Regular, Theme.Muted, 54, 66));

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
                p.ClickDelayMs = 15; p.FireDelayMs = 16;
                _config.Save(); LoadProfileIntoUi();
            };
            hwCard.Controls.Add(resetBtn);

            return page;
        }

        private void SwitchPage(int index)
        {
            _pageButtons.Visible = (index == 0);
            _pagePerf.Visible = (index == 1);
            _pageProfiles.Visible = (index == 2);
            for (int i = 0; i < 3; i++) { _navBtns[i].IsActiveNav = (i == index); _navBtns[i].Invalidate(); }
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
        }

        private void UpdateMasterLabel()
        {
            _masterStatus.Text = _config.Enabled ? "ACTIVE" : "PAUSED";
            _masterStatus.ForeColor = _config.Enabled ? Theme.GoldLight : Theme.Danger;
            if (_masterToggle.Checked != _config.Enabled) _masterToggle.Checked = _config.Enabled;
        }

        private void SetupTray()
        {
            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("Open CRUNE (F9)", delegate { ShowFromTray(); });
            menu.MenuItems.Add("Toggle ON/OFF (F8)", delegate { ToggleEnabled(); });
            menu.MenuItems.Add("-");
            menu.MenuItems.Add("Exit CRUNE", delegate { ExitApp(); });
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = Icon != null ? Icon : SystemIcons.Application;
            _trayIcon.Text = "CRUNE — Active in background (F8: Toggle, F9: Open)";
            _trayIcon.ContextMenu = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { ShowFromTray(); };
        }

        private void HideToTray()
        {
            // Zero idle CPU: pause 60 FPS animation loop & restore default Windows timer resolution
            if (_frameTimer != null) _frameTimer.Stop();
            NativeMethods.timeEndPeriod(1);
            Hide();
        }

        private void ShowFromTray()
        {
            NativeMethods.timeBeginPeriod(1);
            _lastTicks = _clock.ElapsedTicks;
            if (_frameTimer != null) _frameTimer.Start();
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void ToggleEnabled() { _config.Enabled = !_config.Enabled; _config.Save(); UpdateMasterLabel(); }

        private void InstallHook()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
                _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(curModule.ModuleName), 0);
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
                            ThreadPool.QueueUserWorkItem(delegate { while (_fireActive && _config.Enabled) { NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP, 0); Thread.Sleep(Math.Max(1, Math.Min(250, fd))); } });
                        }
                        else if (isUp) _fireActive = false;
                    }
                    else if (isDown && action != BindAction.Disabled)
                    {
                        BindAction ac = action; int dc = _config.Current.ClickDelayMs;
                        ThreadPool.QueueUserWorkItem(delegate { ExecuteAction(ac, dc); });
                    }
                    if (isDown || isUp) return new IntPtr(1);
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private static void ExecuteAction(BindAction action, int delayMs)
        {
            switch (action)
            {
                case BindAction.LeftClick: NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_LEFTDOWN, NativeMethods.MOUSEEVENTF_LEFTUP, 0); break;
                case BindAction.RightClick: NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_RIGHTDOWN, NativeMethods.MOUSEEVENTF_RIGHTUP, 0); break;
                case BindAction.MiddleClick: NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_MIDDLEDOWN, NativeMethods.MOUSEEVENTF_MIDDLEUP, 0); break;
                case BindAction.Backward: NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1); break;
                case BindAction.Forward: NativeMethods.SendMouseClick(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON2); break;
                case BindAction.DoubleClick: NativeMethods.SendMultiLeftClick(2, delayMs); break;
                case BindAction.TripleClick: NativeMethods.SendMultiLeftClick(3, delayMs); break;
                case BindAction.QuadraClick: NativeMethods.SendMultiLeftClick(4, delayMs); break;
                case BindAction.Copy: NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_C); break;
                case BindAction.Paste: NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_V); break;
                case BindAction.Undo: NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_Z); break;
                case BindAction.SelectAll: NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_A); break;
                case BindAction.Search: NativeMethods.SendKeyCombo(NativeMethods.VK_CONTROL, NativeMethods.VK_F); break;
                case BindAction.CloseWindow: NativeMethods.SendKeyCombo(NativeMethods.VK_MENU, NativeMethods.VK_F4); break;
                case BindAction.ShowDesktop: NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_D); break;
                case BindAction.FileExplorer: NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_E); break;
                case BindAction.LockPC: NativeMethods.SendKeyCombo(NativeMethods.VK_LWIN, NativeMethods.VK_L); break;
                case BindAction.PlayPause: NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_PLAY_PAUSE); break;
                case BindAction.NextTrack: NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_NEXT_TRACK); break;
                case BindAction.PrevTrack: NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_PREV_TRACK); break;
                case BindAction.StopMedia: NativeMethods.SendSingleKey(NativeMethods.VK_MEDIA_STOP); break;
                case BindAction.VolUp: NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_UP); break;
                case BindAction.VolDown: NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_DOWN); break;
                case BindAction.Mute: NativeMethods.SendSingleKey(NativeMethods.VK_VOLUME_MUTE); break;
                case BindAction.Calculator: NativeMethods.SendSingleKey(NativeMethods.VK_LAUNCH_APP2); break;
                case BindAction.Browser: NativeMethods.SendSingleKey(NativeMethods.VK_BROWSER_HOME); break;
            }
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
            NativeMethods.UnregisterHotKey(Handle, HOTKEY_ID_TOGGLE);
            NativeMethods.UnregisterHotKey(Handle, HOTKEY_ID_SHOW);
            if (_hookId != IntPtr.Zero) { NativeMethods.UnhookWindowsHookEx(_hookId); _hookId = IntPtr.Zero; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            NativeMethods.timeEndPeriod(1);
            Application.Exit();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            NativeMethods.SetProcessDPIAware();
            NativeMethods.timeBeginPeriod(1);
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "CRUNESingleInstanceMutex", out createdNew))
            {
                if (!createdNew)
                {
                    NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, MainForm.WM_CRUNE_SHOW, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
        }
    }
}
