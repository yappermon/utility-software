using System.Collections.ObjectModel;

namespace CRUNE.Core.Configuration;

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

public sealed record ActionInfo(BindAction Action, string Title, string Category, string Tag, string Description);

public static class ActionCatalog
{
    public static ReadOnlyCollection<ActionInfo> All { get; } = Array.AsReadOnly(new[]
    {
        new ActionInfo(BindAction.Default, "Default", "Mouse", "STD", "Keep native button behavior"),
        new ActionInfo(BindAction.LeftClick, "Left Click", "Mouse", "LMB", "Primary mouse click"),
        new ActionInfo(BindAction.RightClick, "Right Click", "Mouse", "RMB", "Context / secondary click"),
        new ActionInfo(BindAction.MiddleClick, "Middle Click", "Mouse", "MMB", "Scroll wheel click"),
        new ActionInfo(BindAction.Backward, "Backward", "Mouse", "NAV", "Browser / Explorer back"),
        new ActionInfo(BindAction.Forward, "Forward", "Mouse", "NAV", "Browser / Explorer forward"),
        new ActionInfo(BindAction.Disabled, "Disable Button", "Mouse", "OFF", "Ignore button presses"),
        new ActionInfo(BindAction.DoubleClick, "Double Click", "Multi-Click", "2x", "Two left clicks"),
        new ActionInfo(BindAction.TripleClick, "Triple Click", "Multi-Click", "3x", "Three left clicks"),
        new ActionInfo(BindAction.QuadraClick, "Quadra Click", "Multi-Click", "4x", "Four left clicks"),
        new ActionInfo(BindAction.FireHold, "Rapid Click (Hold)", "Multi-Click", "AUTO", "Rapid click while held"),
        new ActionInfo(BindAction.Copy, "Copy", "Shortcuts", "CTRL+C", "Copy selection"),
        new ActionInfo(BindAction.Paste, "Paste", "Shortcuts", "CTRL+V", "Paste from clipboard"),
        new ActionInfo(BindAction.Undo, "Undo", "Shortcuts", "CTRL+Z", "Undo last action"),
        new ActionInfo(BindAction.SelectAll, "Select All", "Shortcuts", "CTRL+A", "Select all content"),
        new ActionInfo(BindAction.Search, "Search", "Shortcuts", "CTRL+F", "Find in the active window"),
        new ActionInfo(BindAction.CloseWindow, "Close Window", "Shortcuts", "ALT+F4", "Close current window"),
        new ActionInfo(BindAction.ShowDesktop, "Show Desktop", "Shortcuts", "WIN+D", "Toggle desktop view"),
        new ActionInfo(BindAction.FileExplorer, "File Explorer", "Shortcuts", "WIN+E", "Open Windows Explorer"),
        new ActionInfo(BindAction.LockPC, "Lock PC", "Shortcuts", "WIN+L", "Lock Windows"),
        new ActionInfo(BindAction.PlayPause, "Play / Pause", "Media", "MEDIA", "Toggle media playback"),
        new ActionInfo(BindAction.NextTrack, "Next Track", "Media", "MEDIA", "Skip to next track"),
        new ActionInfo(BindAction.PrevTrack, "Previous Track", "Media", "MEDIA", "Go back to previous track"),
        new ActionInfo(BindAction.StopMedia, "Stop", "Media", "MEDIA", "Stop media playback"),
        new ActionInfo(BindAction.VolUp, "Volume Up", "Media", "VOL+", "Increase system volume"),
        new ActionInfo(BindAction.VolDown, "Volume Down", "Media", "VOL-", "Decrease system volume"),
        new ActionInfo(BindAction.Mute, "Mute Audio", "Media", "MUTE", "Toggle system mute"),
        new ActionInfo(BindAction.Calculator, "Calculator", "Media", "APP", "Open Windows Calculator"),
        new ActionInfo(BindAction.Browser, "Web Browser", "Media", "APP", "Open default browser"),
        new ActionInfo(BindAction.CameraFlickLeft, "Camera Flick Left", "Macros", "← FLICK", "Turn left by the configured angle"),
        new ActionInfo(BindAction.CameraFlickRight, "Camera Flick Right", "Macros", "FLICK →", "Turn right by the configured angle"),
        new ActionInfo(BindAction.CameraFlick, "Camera Flick (saved direction)", "Macros", "FLICK", "Use the saved default direction")
    });

    private static readonly IReadOnlyDictionary<BindAction, ActionInfo> ByAction =
        All.ToDictionary(item => item.Action);

    public static ActionInfo Get(BindAction action) =>
        ByAction.TryGetValue(action, out var info) ? info : All[0];
}

public sealed class MouseProfile(string name)
{
    public string Name { get; set; } = name;
    public Dictionary<MouseButtonId, BindAction> Bindings { get; } = CreateDefaultBindings();
    public Dictionary<int, BindAction> KeyboardBindings { get; } = [];
    public int ClickDelayMs { get; set; } = 15;
    public int FireDelayMs { get; set; } = 16;

    private static Dictionary<MouseButtonId, BindAction> CreateDefaultBindings() => new()
    {
        [MouseButtonId.Left] = BindAction.Default,
        [MouseButtonId.Right] = BindAction.Default,
        [MouseButtonId.Middle] = BindAction.Default,
        [MouseButtonId.XButton1] = BindAction.DoubleClick,
        [MouseButtonId.XButton2] = BindAction.Default
    };

    public MouseProfile Copy()
    {
        var copy = new MouseProfile(Name)
        {
            ClickDelayMs = ClickDelayMs,
            FireDelayMs = FireDelayMs
        };
        copy.Bindings.Clear();
        foreach (var (key, value) in Bindings)
            copy.Bindings[key] = value;
        foreach (var (key, value) in KeyboardBindings)
            copy.KeyboardBindings[key] = value;
        return copy;
    }
}

public sealed class BindConfig
{
    public bool Enabled { get; set; } = true;
    public int ActiveProfileIndex { get; set; }
    public int FlickAngleDegrees { get; set; } = 180;
    public bool FlickRight { get; set; } = true;
    public int FlickMouseCountsPer360 { get; set; } = 1200;
    public MouseProfile[] Profiles { get; private set; } = CreateDefaultProfiles();
    public MouseProfile Current => Profiles[Math.Clamp(ActiveProfileIndex, 0, 3)];

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CRUNE", "profiles.ini");

    public BindConfig Copy()
    {
        var copy = new BindConfig
        {
            Enabled = Enabled,
            ActiveProfileIndex = Math.Clamp(ActiveProfileIndex, 0, 3),
            FlickAngleDegrees = NormalizeAngle(FlickAngleDegrees),
            FlickRight = FlickRight,
            FlickMouseCountsPer360 = Math.Clamp(FlickMouseCountsPer360, 1, 10000),
            Profiles = Profiles.Select(profile => profile.Copy()).ToArray()
        };
        return copy;
    }

    public void Normalize()
    {
        ActiveProfileIndex = Math.Clamp(ActiveProfileIndex, 0, 3);
        FlickAngleDegrees = NormalizeAngle(FlickAngleDegrees);
        FlickMouseCountsPer360 = Math.Clamp(FlickMouseCountsPer360, 1, 10000);
        for (var i = 0; i < Profiles.Length; i++)
        {
            Profiles[i].ClickDelayMs = Math.Clamp(Profiles[i].ClickDelayMs, 1, 200);
            Profiles[i].FireDelayMs = Math.Clamp(Profiles[i].FireDelayMs, 1, 200);
            foreach (var key in Profiles[i].KeyboardBindings.Keys.Where(key => key is < 0 or > 255).ToArray())
                Profiles[i].KeyboardBindings.Remove(key);
        }
    }

    public static int NormalizeAngle(int angle) =>
        Math.Clamp(((angle + 15) / 30) * 30, 30, 360);

    private static MouseProfile[] CreateDefaultProfiles()
    {
        var profiles = new[]
        {
            new MouseProfile("Profile 1 - Gaming"),
            new MouseProfile("Profile 2 - Work"),
            new MouseProfile("Profile 3 - Media"),
            new MouseProfile("Profile 4 - Custom")
        };
        profiles[1].Bindings[MouseButtonId.XButton1] = BindAction.Copy;
        profiles[1].Bindings[MouseButtonId.XButton2] = BindAction.Paste;
        profiles[2].Bindings[MouseButtonId.XButton1] = BindAction.PlayPause;
        profiles[2].Bindings[MouseButtonId.XButton2] = BindAction.NextTrack;
        profiles[3].Bindings[MouseButtonId.XButton1] = BindAction.Default;
        return profiles;
    }
}
