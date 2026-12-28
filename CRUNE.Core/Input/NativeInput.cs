using System.ComponentModel;
using System.Runtime.InteropServices;
using CRUNE.Core.CameraFlick;
using CRUNE.Core.Configuration;

namespace CRUNE.Core.Input;

internal static class NativeInput
{
    internal const int MouseHook = 14;
    internal const int KeyboardHook = 13;
    internal const int MouseMove = 0x0200;
    internal const int LeftDown = 0x0201;
    internal const int LeftUp = 0x0202;
    internal const int RightDown = 0x0204;
    internal const int RightUp = 0x0205;
    internal const int MiddleDown = 0x0207;
    internal const int MiddleUp = 0x0208;
    internal const int MouseWheel = 0x020A;
    internal const int XButtonDown = 0x020B;
    internal const int XButtonUp = 0x020C;
    internal const int MouseHWheel = 0x020E;
    internal const int KeyDown = 0x0100;
    internal const int KeyUp = 0x0101;
    internal const int SystemKeyDown = 0x0104;
    internal const int SystemKeyUp = 0x0105;
    internal const int XButton1 = 1;
    internal const int XButton2 = 2;
    internal const uint InjectedKey = 0x10;
    internal const uint MouseMoveFlag = 0x0001;
    internal const uint LeftMouseDown = 0x0002;
    internal const uint LeftMouseUp = 0x0004;
    internal const uint RightMouseDown = 0x0008;
    internal const uint RightMouseUp = 0x0010;
    internal const uint MiddleMouseDown = 0x0020;
    internal const uint MiddleMouseUp = 0x0040;
    internal const uint XMouseDown = 0x0080;
    internal const uint XMouseUp = 0x0100;
    internal const uint KeyUpFlag = 0x0002;
    internal const ulong MagicExtraInfo = 0x4D42494E;

    internal const ushort VkControl = 0x11;
    internal const ushort VkMenu = 0x12;
    internal const ushort VkLWin = 0x5B;
    internal const ushort VkA = 0x41;
    internal const ushort VkC = 0x43;
    internal const ushort VkD = 0x44;
    internal const ushort VkE = 0x45;
    internal const ushort VkF = 0x46;
    internal const ushort VkL = 0x4C;
    internal const ushort VkV = 0x56;
    internal const ushort VkZ = 0x5A;
    internal const ushort VkF4 = 0x73;
    internal const ushort VkVolumeMute = 0xAD;
    internal const ushort VkVolumeDown = 0xAE;
    internal const ushort VkVolumeUp = 0xAF;
    internal const ushort VkMediaNext = 0xB0;
    internal const ushort VkMediaPrevious = 0xB1;
    internal const ushort VkMediaStop = 0xB2;
    internal const ushort VkMediaPlayPause = 0xB3;
    internal const ushort VkLaunchCalculator = 0xB7;
    internal const ushort VkBrowserHome = 0xAC;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Point { internal int X; internal int Y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseHookData
    {
        internal Point Position;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardHookData
    {
        internal uint VirtualKey;
        internal uint ScanCode;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Input
    {
        internal uint Type;
        internal InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct InputUnion
    {
        [FieldOffset(0)] internal MouseInput Mouse;
        [FieldOffset(0)] internal KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInput
    {
        internal int X;
        internal int Y;
        internal uint MouseData;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct KeyboardInput
    {
        internal ushort VirtualKey;
        internal ushort ScanCode;
        internal uint Flags;
        internal uint Time;
        internal nuint ExtraInfo;
    }

    internal delegate nint MouseHookProc(int code, nuint message, nint data);
    internal delegate nint KeyboardHookProc(int code, nuint message, nint data);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    internal static extern nint SetWindowsHookEx(int idHook, MouseHookProc callback, nint module, uint threadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true, EntryPoint = "SetWindowsHookExW")]
    internal static extern nint SetKeyboardHookEx(int idHook, KeyboardHookProc callback, nint module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    internal static extern nint CallNextHookEx(nint hook, int code, nuint message, nint data);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern nint GetModuleHandle(string? moduleName);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern uint SendInput(uint count, [In] Input[] inputs, int inputSize);

    [DllImport("user32.dll")]
    internal static extern nint GetForegroundWindow();

    internal static bool SendMouseClick(uint down, uint up, uint data)
    {
        var inputs = new Input[2];
        inputs[0].Type = 0;
        inputs[0].Data.Mouse = new MouseInput { Flags = down, MouseData = data, ExtraInfo = (nuint)MagicExtraInfo };
        inputs[1].Type = 0;
        inputs[1].Data.Mouse = new MouseInput { Flags = up, MouseData = data, ExtraInfo = (nuint)MagicExtraInfo };
        return SendInput(2, inputs, Marshal.SizeOf<Input>()) == 2;
    }

    internal static bool SendCameraFlick(bool right, int angleDegrees, int countsPer360)
    {
        var input = new Input
        {
            Type = 0,
            Data = new InputUnion
            {
                Mouse = new MouseInput
                {
                    X = CameraFlickCalculator.CalculateDelta(angleDegrees, countsPer360, right),
                    Flags = MouseMoveFlag,
                    ExtraInfo = (nuint)MagicExtraInfo
                }
            }
        };
        return SendInput(1, [input], Marshal.SizeOf<Input>()) == 1;
    }

    internal static bool SendKeyCombo(ushort modifier, ushort key)
    {
        var inputs = new[]
        {
            Key(modifier, 0),
            Key(key, 0),
            Key(key, KeyUpFlag),
            Key(modifier, KeyUpFlag)
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }

    internal static bool SendSingleKey(ushort key)
    {
        var inputs = new[] { Key(key, 0), Key(key, KeyUpFlag) };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }

    private static Input Key(ushort key, uint flags) => new()
    {
        Type = 1,
        Data = new InputUnion
        {
            Keyboard = new KeyboardInput
            {
                VirtualKey = key,
                Flags = flags,
                ExtraInfo = (nuint)MagicExtraInfo
            }
        }
    };
}

public sealed class InputRemappingService : IDisposable
{
    private readonly NativeInput.MouseHookProc _mouseCallback;
    private readonly NativeInput.KeyboardHookProc _keyboardCallback;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, CancellationTokenSource> _rapidClicks = new();
    private readonly object _rapidClicksGate = new();
    private BindConfig _configuration = new();
    private nint _mouseHook;
    private nint _keyboardHook;
    private nint _applicationWindow;
    private int _enabled;
    private int _disposed;

    public InputRemappingService()
    {
        _mouseCallback = MouseCallback;
        _keyboardCallback = KeyboardCallback;
    }

    public event Action<bool>? InputSent;
    public bool IsRunning => _mouseHook != 0 && _keyboardHook != 0;

    public void SetApplicationWindow(nint handle) => _applicationWindow = handle;

    public void UpdateConfiguration(BindConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var snapshot = config.Copy();
        Volatile.Write(ref _configuration, snapshot);
        Volatile.Write(ref _enabled, snapshot.Enabled ? 1 : 0);
        if (!snapshot.Enabled)
            StopRapidClicks();
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_mouseHook != 0 && _keyboardHook != 0)
            return;
        if (_mouseHook != 0 || _keyboardHook != 0)
            Stop();

        var module = NativeInput.GetModuleHandle(null);
        _mouseHook = NativeInput.SetWindowsHookEx(NativeInput.MouseHook, _mouseCallback, module, 0);
        if (_mouseHook == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the low-level mouse hook.");

        _keyboardHook = NativeInput.SetKeyboardHookEx(NativeInput.KeyboardHook, _keyboardCallback, module, 0);
        if (_keyboardHook == 0)
        {
            var error = Marshal.GetLastWin32Error();
            Stop();
            throw new Win32Exception(error, "Could not install the low-level keyboard hook.");
        }
        Volatile.Write(ref _enabled, Volatile.Read(ref _configuration).Enabled ? 1 : 0);
    }

    public void Stop()
    {
        Volatile.Write(ref _enabled, 0);
        StopRapidClicks();
        var mouse = _mouseHook;
        var keyboard = _keyboardHook;
        var errors = new List<Exception>();
        if (mouse != 0)
        {
            if (NativeInput.UnhookWindowsHookEx(mouse))
                _mouseHook = 0;
            else
                errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not remove the low-level mouse hook."));
        }
        if (keyboard != 0)
        {
            if (NativeInput.UnhookWindowsHookEx(keyboard))
                _keyboardHook = 0;
            else
                errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not remove the low-level keyboard hook."));
        }
        if (errors.Count > 0)
            throw new AggregateException("One or more CRUNE input hooks could not be removed.", errors);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        Stop();
        GC.SuppressFinalize(this);
    }

    private nint MouseCallback(int code, nuint message, nint data)
    {
        if (code < 0 || Volatile.Read(ref _enabled) == 0)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var msg = unchecked((int)message);
        if (msg is NativeInput.MouseMove or NativeInput.MouseWheel or NativeInput.MouseHWheel)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var info = Marshal.PtrToStructure<NativeInput.MouseHookData>(data);
        if (info.ExtraInfo == (nuint)NativeInput.MagicExtraInfo)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var (button, down) = GetMouseButton(msg, info.MouseData);
        if (button is null)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var config = Volatile.Read(ref _configuration);
        if (!config.Current.Bindings.TryGetValue(button.Value, out var action) || action == BindAction.Default)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var inputId = "mouse:" + button.Value;
        if (action == BindAction.FireHold)
        {
            if (down)
                StartRapidClicks(inputId, config.Current.FireDelayMs);
            else
                StopRapidClicks(inputId);
        }
        else if (down && action != BindAction.Disabled)
        {
            QueueAction(action, config);
        }

        return 1;
    }

    private nint KeyboardCallback(int code, nuint message, nint data)
    {
        var msg = unchecked((int)message);
        if (code < 0 || Volatile.Read(ref _enabled) == 0 ||
            msg is not (NativeInput.KeyDown or NativeInput.SystemKeyDown or NativeInput.KeyUp or NativeInput.SystemKeyUp) ||
            (_applicationWindow != 0 && NativeInput.GetForegroundWindow() == _applicationWindow))
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var info = Marshal.PtrToStructure<NativeInput.KeyboardHookData>(data);
        if ((info.Flags & NativeInput.InjectedKey) != 0 || info.ExtraInfo == (nuint)NativeInput.MagicExtraInfo)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var key = (int)info.VirtualKey;
        if (key is 0x77 or 0x78)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var config = Volatile.Read(ref _configuration);
        if (!config.Current.KeyboardBindings.TryGetValue(key, out var action) || action == BindAction.Default)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var down = msg is NativeInput.KeyDown or NativeInput.SystemKeyDown;
        var inputId = "key:" + key;
        if (action == BindAction.FireHold)
        {
            if (down)
                StartRapidClicks(inputId, config.Current.FireDelayMs);
            else
                StopRapidClicks(inputId);
        }
        else if (down && action != BindAction.Disabled)
        {
            QueueAction(action, config);
        }

        return 1;
    }

    private static (MouseButtonId? Button, bool Down) GetMouseButton(int message, uint data)
    {
        return message switch
        {
            NativeInput.LeftDown => (MouseButtonId.Left, true),
            NativeInput.LeftUp => (MouseButtonId.Left, false),
            NativeInput.RightDown => (MouseButtonId.Right, true),
            NativeInput.RightUp => (MouseButtonId.Right, false),
            NativeInput.MiddleDown => (MouseButtonId.Middle, true),
            NativeInput.MiddleUp => (MouseButtonId.Middle, false),
            NativeInput.XButtonDown => ((data >> 16) == NativeInput.XButton1 ? MouseButtonId.XButton1 :
                (data >> 16) == NativeInput.XButton2 ? MouseButtonId.XButton2 : null, true),
            NativeInput.XButtonUp => ((data >> 16) == NativeInput.XButton1 ? MouseButtonId.XButton1 :
                (data >> 16) == NativeInput.XButton2 ? MouseButtonId.XButton2 : null, false),
            _ => (null, false)
        };
    }

    private void QueueAction(BindAction action, BindConfig config)
    {
        _ = Task.Run(async () =>
        {
            var sent = await ExecuteActionAsync(action, config.Current.ClickDelayMs, config.FlickAngleDegrees,
                config.FlickRight, config.FlickMouseCountsPer360).ConfigureAwait(false);
            InputSent?.Invoke(sent);
        });
    }

    private void StartRapidClicks(string inputId, int delayMs)
    {
        var cancellation = new CancellationTokenSource();
        lock (_rapidClicksGate)
        {
            if (!_rapidClicks.TryAdd(inputId, cancellation))
            {
                cancellation.Dispose();
                return;
            }
        }

        _ = RunRapidClicksAsync(inputId, delayMs, cancellation);
    }

    private async Task RunRapidClicksAsync(string inputId, int delayMs, CancellationTokenSource cancellation)
    {
        var token = cancellation.Token;
        try
        {
            while (!token.IsCancellationRequested && Volatile.Read(ref _enabled) != 0)
            {
                var sent = NativeInput.SendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0);
                InputSent?.Invoke(sent);
                if (!sent)
                    break;
                await Task.Delay(Math.Clamp(delayMs, 1, 250), token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            lock (_rapidClicksGate)
            {
                if (_rapidClicks.TryGetValue(inputId, out var current) && ReferenceEquals(current, cancellation))
                    _rapidClicks.TryRemove(inputId, out _);
                cancellation.Dispose();
            }
        }
    }

    private void StopRapidClicks(string inputId)
    {
        lock (_rapidClicksGate)
        {
            if (_rapidClicks.TryRemove(inputId, out var cancellation))
                cancellation.Cancel();
        }
    }

    private void StopRapidClicks()
    {
        lock (_rapidClicksGate)
        {
            foreach (var cancellation in _rapidClicks.Values)
                cancellation.Cancel();
            _rapidClicks.Clear();
        }
    }

    private static async Task<bool> ExecuteActionAsync(
        BindAction action, int clickDelay, int flickAngle, bool flickRight, int countsPer360)
    {
        switch (action)
        {
            case BindAction.LeftClick:
                return NativeInput.SendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0);
            case BindAction.RightClick:
                return NativeInput.SendMouseClick(NativeInput.RightMouseDown, NativeInput.RightMouseUp, 0);
            case BindAction.MiddleClick:
                return NativeInput.SendMouseClick(NativeInput.MiddleMouseDown, NativeInput.MiddleMouseUp, 0);
            case BindAction.Backward:
                return NativeInput.SendMouseClick(NativeInput.XMouseDown, NativeInput.XMouseUp, NativeInput.XButton1);
            case BindAction.Forward:
                return NativeInput.SendMouseClick(NativeInput.XMouseDown, NativeInput.XMouseUp, NativeInput.XButton2);
            case BindAction.DoubleClick:
                return await SendMultiClickAsync(2, clickDelay).ConfigureAwait(false);
            case BindAction.TripleClick:
                return await SendMultiClickAsync(3, clickDelay).ConfigureAwait(false);
            case BindAction.QuadraClick:
                return await SendMultiClickAsync(4, clickDelay).ConfigureAwait(false);
            case BindAction.Copy:
                return NativeInput.SendKeyCombo(NativeInput.VkControl, NativeInput.VkC);
            case BindAction.Paste:
                return NativeInput.SendKeyCombo(NativeInput.VkControl, NativeInput.VkV);
            case BindAction.Undo:
                return NativeInput.SendKeyCombo(NativeInput.VkControl, NativeInput.VkZ);
            case BindAction.SelectAll:
                return NativeInput.SendKeyCombo(NativeInput.VkControl, NativeInput.VkA);
            case BindAction.Search:
                return NativeInput.SendKeyCombo(NativeInput.VkControl, NativeInput.VkF);
            case BindAction.CloseWindow:
                return NativeInput.SendKeyCombo(NativeInput.VkMenu, NativeInput.VkF4);
            case BindAction.ShowDesktop:
                return NativeInput.SendKeyCombo(NativeInput.VkLWin, NativeInput.VkD);
            case BindAction.FileExplorer:
                return NativeInput.SendKeyCombo(NativeInput.VkLWin, NativeInput.VkE);
            case BindAction.LockPC:
                return NativeInput.SendKeyCombo(NativeInput.VkLWin, NativeInput.VkL);
            case BindAction.PlayPause:
                return NativeInput.SendSingleKey(NativeInput.VkMediaPlayPause);
            case BindAction.NextTrack:
                return NativeInput.SendSingleKey(NativeInput.VkMediaNext);
            case BindAction.PrevTrack:
                return NativeInput.SendSingleKey(NativeInput.VkMediaPrevious);
            case BindAction.StopMedia:
                return NativeInput.SendSingleKey(NativeInput.VkMediaStop);
            case BindAction.VolUp:
                return NativeInput.SendSingleKey(NativeInput.VkVolumeUp);
            case BindAction.VolDown:
                return NativeInput.SendSingleKey(NativeInput.VkVolumeDown);
            case BindAction.Mute:
                return NativeInput.SendSingleKey(NativeInput.VkVolumeMute);
            case BindAction.Calculator:
                return NativeInput.SendSingleKey(NativeInput.VkLaunchCalculator);
            case BindAction.Browser:
                return NativeInput.SendSingleKey(NativeInput.VkBrowserHome);
            case BindAction.CameraFlick:
                return NativeInput.SendCameraFlick(flickRight, flickAngle, countsPer360);
            case BindAction.CameraFlickLeft:
                return NativeInput.SendCameraFlick(false, flickAngle, countsPer360);
            case BindAction.CameraFlickRight:
                return NativeInput.SendCameraFlick(true, flickAngle, countsPer360);
            default:
                return false;
        }
    }

    private static async Task<bool> SendMultiClickAsync(int count, int delayMs)
    {
        var delay = Math.Clamp(delayMs, 1, 250);
        for (var i = 0; i < count; i++)
        {
            if (!NativeInput.SendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0))
                return false;
            if (i < count - 1)
                await Task.Delay(delay).ConfigureAwait(false);
        }
        return true;
    }
}
