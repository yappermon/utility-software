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
    internal const uint QuitMessage = 0x0012;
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
    internal struct Message
    {
        internal nint Window;
        internal uint Value;
        internal nuint WParam;
        internal nint LParam;
        internal uint Time;
        internal Point Position;
        internal uint Private;
    }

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

    [DllImport("kernel32.dll")]
    internal static extern uint GetCurrentThreadId();

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern int GetMessage(out Message message, nint window, uint minimum, uint maximum);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PeekMessage(out Message message, nint window, uint minimum, uint maximum, uint remove);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool TranslateMessage(ref Message message);

    [DllImport("user32.dll")]
    internal static extern nint DispatchMessage(ref Message message);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PostThreadMessage(uint threadId, uint message, nuint wParam, nint lParam);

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

internal static class InputIds
{
    private const uint KeyboardNamespace = 0x8000_0000;

    internal static uint ForMouse(MouseButtonId button) => (uint)button;

    internal static uint ForKey(int virtualKey) => KeyboardNamespace | unchecked((uint)virtualKey);
}

public sealed class InputRemappingService : IInputEngine
{
    private static readonly int MouseDataOffset =
        Marshal.OffsetOf<NativeInput.MouseHookData>("MouseData").ToInt32();
    private static readonly int MouseExtraInfoOffset =
        Marshal.OffsetOf<NativeInput.MouseHookData>("ExtraInfo").ToInt32();
    private static readonly int KeyboardVirtualKeyOffset =
        Marshal.OffsetOf<NativeInput.KeyboardHookData>("VirtualKey").ToInt32();
    private static readonly int KeyboardFlagsOffset =
        Marshal.OffsetOf<NativeInput.KeyboardHookData>("Flags").ToInt32();
    private static readonly int KeyboardExtraInfoOffset =
        Marshal.OffsetOf<NativeInput.KeyboardHookData>("ExtraInfo").ToInt32();

    private readonly NativeInput.MouseHookProc _mouseCallback;
    private readonly NativeInput.KeyboardHookProc _keyboardCallback;
    private readonly Func<uint, uint, uint, bool> _sendMouseClick;
    private readonly IInputWaitTimer _waitTimer;
    private readonly Dictionary<uint, InputCancellation> _rapidClicks = [];
    private readonly object _rapidClicksGate = new();
    private readonly HeldInputState _heldInputs = new();
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);
    private BindConfig _configuration = new();
    private nint _mouseHook;
    private nint _keyboardHook;
    private nint _applicationWindow;
    private Thread? _hookThread;
    private Task<Exception?>? _hookCompletion;
    private uint _hookThreadId;
    private int _enabled;
    private int _disposed;
    private int _activeRapidClickLoops;

    public InputRemappingService() : this(null, null)
    {
    }

    internal InputRemappingService(Func<uint, uint, uint, bool>? sendMouseClick) : this(sendMouseClick, null)
    {
    }

    internal InputRemappingService(
        Func<uint, uint, uint, bool>? sendMouseClick,
        IInputWaitTimer? waitTimer)
    {
        _mouseCallback = MouseCallback;
        _keyboardCallback = KeyboardCallback;
        _sendMouseClick = sendMouseClick ?? NativeInput.SendMouseClick;
        _waitTimer = waitTimer ?? InputWaitTimer.Shared;
    }

    // InputSent and Error handlers must not block, because they can run on the timing thread.
    public event Action<bool>? InputSent;
    public event Action<Exception>? Error;
    public bool IsRunning => _hookThread?.IsAlive == true;
    internal int ActiveRapidClickLoops => Volatile.Read(ref _activeRapidClickLoops);

    public void SetApplicationWindow(nint handle) => _applicationWindow = handle;

    public void UpdateConfiguration(BindConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var snapshot = config.Copy();
        Volatile.Write(ref _configuration, snapshot);
        Volatile.Write(ref _enabled, snapshot.Enabled ? 1 : 0);
        CancelRapidClicks(clearHeldInputs: false);
    }

    public async Task StartAsync()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            if (_hookThread is { IsAlive: true })
                return;

            if (_hookCompletion is not null)
            {
                var previousError = await _hookCompletion.ConfigureAwait(false);
                _hookThread = null;
                _hookCompletion = null;
                if (previousError is not null)
                    throw previousError;
            }

            var startup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var completion = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _hookCompletion = completion.Task;
            _hookThread = new Thread(() => RunHookThread(startup, completion))
            {
                IsBackground = true,
                Name = "CRUNE input hooks"
            };
            try
            {
                _hookThread.Start();
            }
            catch
            {
                _hookThread = null;
                _hookCompletion = null;
                throw;
            }
            try
            {
                await startup.Task.ConfigureAwait(false);
            }
            catch (Exception startupError)
            {
                var cleanupError = await completion.Task.ConfigureAwait(false);
                _hookThread = null;
                _hookCompletion = null;
                if (cleanupError is not null && !ReferenceEquals(cleanupError, startupError))
                    throw new AggregateException("Input hook startup and cleanup both failed.", startupError, cleanupError);
                throw;
            }
        }

        finally
        {
            _lifecycleGate.Release();
        }
    }

    public async Task StopAsync()
    {
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            await StopCoreAsync().ConfigureAwait(false);
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    private async Task StopCoreAsync()
    {
        Volatile.Write(ref _enabled, 0);
        CancelRapidClicks(clearHeldInputs: true);

        var thread = _hookThread;
        var completion = _hookCompletion;
        if (thread is null || completion is null)
            return;

        if (thread.IsAlive && !NativeInput.PostThreadMessage(
                _hookThreadId, NativeInput.QuitMessage, 0, 0))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not stop the low-level input hook thread.");
        }

        var error = await completion.ConfigureAwait(false);
        _hookThread = null;
        _hookCompletion = null;
        _hookThreadId = 0;
        if (error is not null)
            throw error;
    }

    private void RunHookThread(
        TaskCompletionSource startup,
        TaskCompletionSource<Exception?> completion)
    {
        Exception? failure = null;
        try
        {
            _hookThreadId = NativeInput.GetCurrentThreadId();
            var module = NativeInput.GetModuleHandle(null);
            _mouseHook = NativeInput.SetWindowsHookEx(NativeInput.MouseHook, _mouseCallback, module, 0);
            if (_mouseHook == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the low-level mouse hook.");

            _keyboardHook = NativeInput.SetKeyboardHookEx(NativeInput.KeyboardHook, _keyboardCallback, module, 0);
            if (_keyboardHook == 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the low-level keyboard hook.");

            NativeInput.PeekMessage(out _, 0, 0, 0, 0);
            startup.TrySetResult();
            while (true)
            {
                var result = NativeInput.GetMessage(out var message, 0, 0, 0);
                if (result == 0)
                    break;
                if (result < 0)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "The low-level input hook message loop failed.");
                NativeInput.TranslateMessage(ref message);
                NativeInput.DispatchMessage(ref message);
            }
        }
        catch (Exception ex)
        {
            failure = ex;
            startup.TrySetException(ex);
        }
        finally
        {
            CancelRapidClicks(clearHeldInputs: true);
            var errors = new List<Exception>();
            if (_mouseHook != 0)
            {
                if (NativeInput.UnhookWindowsHookEx(_mouseHook))
                    _mouseHook = 0;
                else
                    errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not remove the low-level mouse hook."));
            }
            if (_keyboardHook != 0)
            {
                if (NativeInput.UnhookWindowsHookEx(_keyboardHook))
                    _keyboardHook = 0;
                else
                    errors.Add(new Win32Exception(Marshal.GetLastWin32Error(), "Could not remove the low-level keyboard hook."));
            }

            if (errors.Count > 0)
                failure = failure is null ? new AggregateException(errors) :
                    new AggregateException("The input hook thread failed to stop cleanly.", [failure, .. errors]);
            if (failure is not null && startup.Task.IsCompletedSuccessfully)
                ReportError(failure);
            completion.TrySetResult(failure);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifecycleGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (Volatile.Read(ref _disposed) != 0)
                return;
            await StopCoreAsync().ConfigureAwait(false);
            Volatile.Write(ref _disposed, 1);
            GC.SuppressFinalize(this);
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    private nint MouseCallback(int code, nuint message, nint data)
    {
        try
        {
            return ProcessMouseCallback(code, message, data);
        }
        catch (Exception ex)
        {
            DisableAfterHookFailure(ex);
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);
        }
    }

    private nint ProcessMouseCallback(int code, nuint message, nint data)
    {
        if (code < 0)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var msg = unchecked((int)message);
        if (msg is not (NativeInput.LeftDown or NativeInput.LeftUp or
            NativeInput.RightDown or NativeInput.RightUp or
            NativeInput.MiddleDown or NativeInput.MiddleUp or
            NativeInput.XButtonDown or NativeInput.XButtonUp))
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        if (Marshal.ReadIntPtr(data, MouseExtraInfoOffset) == (nint)NativeInput.MagicExtraInfo)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var mouseData = unchecked((uint)Marshal.ReadInt32(data, MouseDataOffset));
        var (button, down) = GetMouseButton(msg, mouseData);
        if (button is null)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var inputId = InputIds.ForMouse(button.Value);
        if (!down && StopRapidClicks(inputId))
            return 1;
        if (down && _heldInputs.IsHeld(inputId))
            return 1;
        if (Volatile.Read(ref _enabled) == 0)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        var config = Volatile.Read(ref _configuration);
        if (!config.Current.Bindings.TryGetValue(button.Value, out var action) || action == BindAction.Default)
            return NativeInput.CallNextHookEx(_mouseHook, code, message, data);

        if (action == BindAction.FireHold)
        {
            if (down)
                StartRapidClicks(inputId, config.Current.FireDelayMs, config);
        }
        else if (down && action != BindAction.Disabled)
        {
            QueueAction(action, config);
        }

        return 1;
    }

    private nint KeyboardCallback(int code, nuint message, nint data)
    {
        try
        {
            return ProcessKeyboardCallback(code, message, data);
        }
        catch (Exception ex)
        {
            DisableAfterHookFailure(ex);
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);
        }
    }

    private nint ProcessKeyboardCallback(int code, nuint message, nint data)
    {
        var msg = unchecked((int)message);
        if (code < 0 ||
            msg is not (NativeInput.KeyDown or NativeInput.SystemKeyDown or NativeInput.KeyUp or NativeInput.SystemKeyUp))
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var flags = unchecked((uint)Marshal.ReadInt32(data, KeyboardFlagsOffset));
        if ((flags & NativeInput.InjectedKey) != 0 ||
            Marshal.ReadIntPtr(data, KeyboardExtraInfoOffset) == (nint)NativeInput.MagicExtraInfo)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var key = Marshal.ReadInt32(data, KeyboardVirtualKeyOffset);
        if (key is 0x77 or 0x78)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var down = msg is NativeInput.KeyDown or NativeInput.SystemKeyDown;
        var inputId = InputIds.ForKey(key);
        if (!down && StopRapidClicks(inputId))
            return 1;
        if (down && _heldInputs.IsHeld(inputId))
            return 1;
        if (Volatile.Read(ref _enabled) == 0)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        var config = Volatile.Read(ref _configuration);
        if (!config.Current.KeyboardBindings.TryGetValue(key, out var action) || action == BindAction.Default)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);
        if (action != BindAction.FireHold && _applicationWindow != 0 &&
            NativeInput.GetForegroundWindow() == _applicationWindow)
            return NativeInput.CallNextHookEx(_keyboardHook, code, message, data);

        if (action == BindAction.FireHold)
        {
            if (down)
                StartRapidClicks(inputId, config.Current.FireDelayMs, config);
        }
        else if (down && action != BindAction.Disabled)
        {
            QueueAction(action, config);
        }

        return 1;
    }

    private void DisableAfterHookFailure(Exception error)
    {
        Volatile.Write(ref _enabled, 0);
        CancelRapidClicks(clearHeldInputs: true);
        ReportError(error);
    }

    private void ReportError(Exception error)
    {
        var handlers = Error;
        if (handlers is null)
            return;
        foreach (Action<Exception> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(error);
            }
            catch
            {
            }
        }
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
            try
            {
                var sent = await ExecuteActionAsync(action, config.Current.ClickDelayMs, config.FlickAngleDegrees,
                    config.FlickRight, config.FlickMouseCountsPer360).ConfigureAwait(false);
                InputSent?.Invoke(sent);
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }
        });
    }

    private void StartRapidClicks(uint inputId, int delayMs, BindConfig config)
    {
        InputCancellation cancellation;
        lock (_rapidClicksGate)
        {
            if (Volatile.Read(ref _enabled) == 0 ||
                !ReferenceEquals(config, Volatile.Read(ref _configuration)))
                return;
            if (!_heldInputs.TryPress(inputId))
                return;
            cancellation = new InputCancellation();
            _rapidClicks[inputId] = cancellation;
        }

        _ = Task.Run(() => RunRapidClicksAsync(inputId, delayMs, cancellation));
    }

    private async Task RunRapidClicksAsync(uint inputId, int delayMs, InputCancellation cancellation)
    {
        var reportedResult = false;
        var effectiveDelayMs = RapidClickTiming.EffectiveDelayMs(delayMs, _waitTimer.Mode);
        var delay = TimeSpan.FromMilliseconds(effectiveDelayMs);
        Interlocked.Increment(ref _activeRapidClickLoops);
        try
        {
            while (true)
            {
                if (cancellation.IsCancellationRequested || Volatile.Read(ref _enabled) == 0)
                    break;
                var sent = _sendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0);
                if (!reportedResult || !sent)
                {
                    InputSent?.Invoke(sent);
                    reportedResult = true;
                }
                if (!sent)
                    break;
                if (!await _waitTimer.WaitAsync(delay, cancellation).ConfigureAwait(false))
                    break;
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            ReportError(ex);
        }
        finally
        {
            lock (_rapidClicksGate)
            {
                if (_rapidClicks.TryGetValue(inputId, out var current) && ReferenceEquals(current, cancellation))
                    _rapidClicks.Remove(inputId);
            }
            Interlocked.Decrement(ref _activeRapidClickLoops);
        }
    }

    private bool StopRapidClicks(uint inputId)
    {
        InputCancellation? cancellation;
        bool wasHeld;
        lock (_rapidClicksGate)
        {
            wasHeld = _heldInputs.Release(inputId);
            _rapidClicks.Remove(inputId, out cancellation);
        }
        cancellation?.Cancel();
        return wasHeld;
    }

    private void CancelRapidClicks(bool clearHeldInputs)
    {
        List<InputCancellation>? cancellations = null;
        lock (_rapidClicksGate)
        {
            if (clearHeldInputs)
                _heldInputs.Clear();
            if (_rapidClicks.Count > 0)
            {
                cancellations = [.. _rapidClicks.Values];
                _rapidClicks.Clear();
            }
        }
        if (cancellations is not null)
        {
            foreach (var cancellation in cancellations)
                cancellation.Cancel();
        }
    }

    private async Task<bool> ExecuteActionAsync(
        BindAction action, int clickDelay, int flickAngle, bool flickRight, int countsPer360)
    {
        switch (action)
        {
            case BindAction.LeftClick:
                return _sendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0);
            case BindAction.RightClick:
                return _sendMouseClick(NativeInput.RightMouseDown, NativeInput.RightMouseUp, 0);
            case BindAction.MiddleClick:
                return _sendMouseClick(NativeInput.MiddleMouseDown, NativeInput.MiddleMouseUp, 0);
            case BindAction.Backward:
                return _sendMouseClick(NativeInput.XMouseDown, NativeInput.XMouseUp, NativeInput.XButton1);
            case BindAction.Forward:
                return _sendMouseClick(NativeInput.XMouseDown, NativeInput.XMouseUp, NativeInput.XButton2);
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

    private async Task<bool> SendMultiClickAsync(int count, int delayMs)
    {
        var delay = TimeSpan.FromMilliseconds(Math.Clamp(delayMs, 1, 250));
        for (var i = 0; i < count; i++)
        {
            if (!_sendMouseClick(NativeInput.LeftMouseDown, NativeInput.LeftMouseUp, 0))
                return false;
            if (i < count - 1 &&
                !await _waitTimer.WaitAsync(delay).ConfigureAwait(false))
                return false;
        }
        return true;
    }
}

internal sealed class HeldInputState
{
    private readonly object _gate = new();
    private readonly HashSet<uint> _heldInputs = [];

    internal bool TryPress(uint inputId)
    {
        lock (_gate)
            return _heldInputs.Add(inputId);
    }

    internal bool IsHeld(uint inputId)
    {
        lock (_gate)
            return _heldInputs.Contains(inputId);
    }

    internal bool Release(uint inputId)
    {
        lock (_gate)
            return _heldInputs.Remove(inputId);
    }

    internal void Clear()
    {
        lock (_gate)
            _heldInputs.Clear();
    }
}
