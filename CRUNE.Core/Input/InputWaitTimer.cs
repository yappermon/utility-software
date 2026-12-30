using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CRUNE.Core.Input;

internal enum InputWaitTimerMode
{
    HighResolution,
    Standard,
    TaskDelay
}

internal interface IInputWaitTimer
{
    InputWaitTimerMode Mode { get; }
    Task<bool> WaitAsync(TimeSpan delay, InputCancellation? cancellation = null);
}

internal interface ICancellableInputWait
{
    void Cancel();
}

internal sealed class InputCancellation
{
    private int _cancelled;
    private ICancellableInputWait? _currentWait;

    internal bool IsCancellationRequested => Volatile.Read(ref _cancelled) != 0;

    internal void Cancel()
    {
        if (Interlocked.Exchange(ref _cancelled, 1) != 0)
            return;
        Volatile.Read(ref _currentWait)?.Cancel();
    }

    internal bool TryAttach(ICancellableInputWait wait)
    {
        Volatile.Write(ref _currentWait, wait);
        if (Volatile.Read(ref _cancelled) == 0)
            return true;
        wait.Cancel();
        return false;
    }

    internal void Detach(ICancellableInputWait wait)
        => Interlocked.CompareExchange(ref _currentWait, null, wait);
}

internal sealed class InputWaitTimer : IInputWaitTimer, IDisposable
{
    internal const uint CreateWaitableTimerHighResolution = 0x00000002;
    private const uint TimerAllAccess = 0x001F0003;
    private const uint Infinite = 0xFFFFFFFF;
    private const uint WaitFailed = 0xFFFFFFFF;

    private static readonly Lazy<InputWaitTimer> SharedInstance =
        new(() => new InputWaitTimer(CreateNativeTimer));
    internal static InputWaitTimer Shared => SharedInstance.Value;

    internal readonly record struct TimerSelection(InputWaitTimerMode Mode, nint Handle);

    private readonly object _gate = new();
    private readonly List<WaitOperation> _pending = [];
    private readonly InputWaitTimerMode _mode;
    private readonly nint _timerHandle;
    private readonly nint _wakeEvent;
    private Thread? _thread;
    private bool _disposed;
    private int _threadFailed;
    private int _handlesClosed;

    internal InputWaitTimer(Func<uint, nint> createTimer)
    {
        var selection = SelectTimer(createTimer);
        _mode = selection.Mode;
        _timerHandle = selection.Handle;
        if (_mode != InputWaitTimerMode.TaskDelay)
        {
            _wakeEvent = CreateEventW(0, false, false, null);
            if (_wakeEvent == 0)
            {
                if (_timerHandle != 0)
                    CloseHandle(_timerHandle);
                _timerHandle = 0;
                _mode = InputWaitTimerMode.TaskDelay;
            }
        }
    }

    public InputWaitTimerMode Mode => _mode;

    internal static InputWaitTimer CreateForMode(InputWaitTimerMode mode) => mode switch
    {
        InputWaitTimerMode.HighResolution => new InputWaitTimer(CreateNativeTimer),
        InputWaitTimerMode.Standard => new InputWaitTimer(
            flags => flags == 0 ? CreateNativeTimer(0) : 0),
        _ => new InputWaitTimer(_ => 0)
    };

    internal static TimerSelection SelectTimer(Func<uint, nint> createTimer)
    {
        ArgumentNullException.ThrowIfNull(createTimer);
        var highResolution = createTimer(CreateWaitableTimerHighResolution);
        if (highResolution != 0)
            return new TimerSelection(InputWaitTimerMode.HighResolution, highResolution);

        var standard = createTimer(0);
        if (standard != 0)
            return new TimerSelection(InputWaitTimerMode.Standard, standard);

        return new TimerSelection(InputWaitTimerMode.TaskDelay, 0);
    }

    public Task<bool> WaitAsync(TimeSpan delay, InputCancellation? cancellation = null)
    {
        if (delay < TimeSpan.Zero)
            delay = TimeSpan.Zero;

        if (_mode == InputWaitTimerMode.TaskDelay)
        {
            if (cancellation?.IsCancellationRequested == true)
                return Task.FromResult(false);
            var delayed = new TaskDelayWait(cancellation);
            if (cancellation is not null)
                _ = cancellation.TryAttach(delayed);
            return delayed.RunAsync(delay);
        }

        if (cancellation?.IsCancellationRequested == true)
            return Task.FromResult(false);

        var operation = new WaitOperation(this, delay, cancellation);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (Volatile.Read(ref _threadFailed) != 0)
                return Task.FromResult(false);
            if (cancellation is not null && !cancellation.TryAttach(operation))
            {
                operation.MarkCanceled();
                return operation.Task;
            }
            _pending.Add(operation);
            if (_thread is null)
            {
                _thread = new Thread(TimerThreadMain)
                {
                    IsBackground = true,
                    Name = "CRUNE input timer"
                };
                _thread.Start();
            }
        }

        SignalWake();
        return operation.Task;
    }

    private void TimerThreadMain()
    {
        var handles = new nint[2];
        try
        {
            while (true)
            {
                List<WaitOperation>? canceled = null;
                List<WaitOperation>? elapsed = null;
                var waitForTimer = false;
                var stop = false;

                lock (_gate)
                {
                    if (_disposed)
                    {
                        if (_pending.Count > 0)
                        {
                            canceled = [.. _pending];
                            _pending.Clear();
                        }
                        stop = true;
                    }
                    else
                    {
                        var now = Stopwatch.GetTimestamp();
                        for (var i = _pending.Count - 1; i >= 0; i--)
                        {
                            var operation = _pending[i];
                            if (operation.IsCanceled)
                            {
                                _pending.RemoveAt(i);
                                (canceled ??= []).Add(operation);
                            }
                            else if (operation.Deadline <= now)
                            {
                                _pending.RemoveAt(i);
                                (elapsed ??= []).Add(operation);
                            }
                        }

                        if (_pending.Count > 0)
                        {
                            var earliest = _pending[0].Deadline;
                            for (var i = 1; i < _pending.Count; i++)
                            {
                                if (_pending[i].Deadline < earliest)
                                    earliest = _pending[i].Deadline;
                            }

                            var remaining = earliest - now;
                            if (remaining > 0)
                            {
                                try
                                {
                                    ArmTimer(remaining);
                                    waitForTimer = true;
                                }
                                catch
                                {
                                    (canceled ??= []).AddRange(_pending);
                                    _pending.Clear();
                                    Volatile.Write(ref _threadFailed, 1);
                                }
                            }
                        }
                        else
                        {
                            CancelTimer();
                        }
                    }
                }

                if (canceled is not null)
                {
                    foreach (var operation in canceled)
                    {
                        try
                        {
                            operation.MarkCanceled();
                        }
                        catch
                        {
                        }
                    }
                }
                if (elapsed is not null)
                {
                    foreach (var operation in elapsed)
                    {
                        try
                        {
                            operation.MarkElapsed();
                        }
                        catch
                        {
                        }
                    }
                }
                if (stop)
                    break;

                if (waitForTimer)
                {
                    handles[0] = _timerHandle;
                    handles[1] = _wakeEvent;
                    if (WaitForMultipleObjectsEx(2, handles, false, Infinite, false) == WaitFailed)
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "The input wait timer failed.");
                }
                else
                {
                    handles[0] = _wakeEvent;
                    if (WaitForMultipleObjectsEx(1, handles, false, Infinite, false) == WaitFailed)
                        throw new Win32Exception(Marshal.GetLastWin32Error(), "The input wake event failed.");
                }
            }
        }
        catch
        {
            Volatile.Write(ref _threadFailed, 1);
            List<WaitOperation> remaining;
            lock (_gate)
            {
                remaining = [.. _pending];
                _pending.Clear();
            }
            foreach (var operation in remaining)
            {
                try
                {
                    operation.MarkCanceled();
                }
                catch
                {
                }
            }
        }
        finally
        {
            CloseHandles();
        }
    }

    private void ArmTimer(long remainingStopwatchTicks)
    {
        var dueTime100Ns = (long)Math.Ceiling(
            remainingStopwatchTicks * (10_000_000.0 / Stopwatch.Frequency));
        if (dueTime100Ns < 1)
            dueTime100Ns = 1;
        var relativeDueTime = -dueTime100Ns;
        if (!SetWaitableTimerEx(_timerHandle, ref relativeDueTime, 0, 0, 0, 0, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not arm the input wait timer.");
    }

    private void CancelTimer()
    {
        if (_timerHandle != 0)
            _ = CancelWaitableTimer(_timerHandle);
    }

    private void SignalWake()
    {
        if (_wakeEvent != 0)
            _ = SetEvent(_wakeEvent);
    }

    public void Dispose()
    {
        Thread? thread;
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            thread = _thread;
        }

        SignalWake();
        if (thread is not null && thread != Thread.CurrentThread)
        {
            thread.Join();
            CloseHandles();
        }
        else if (thread is null)
        {
            CloseHandles();
        }
        GC.SuppressFinalize(this);
    }

    private void CloseHandles()
    {
        if (Interlocked.Exchange(ref _handlesClosed, 1) != 0)
            return;
        if (_timerHandle != 0)
            _ = CloseHandle(_timerHandle);
        if (_wakeEvent != 0)
            _ = CloseHandle(_wakeEvent);
    }

    private sealed class WaitOperation : ICancellableInputWait
    {
        private readonly InputWaitTimer _owner;
        private readonly InputCancellation? _cancellation;
        private readonly TaskCompletionSource<bool> _completion = new();
        private int _canceled;

        internal WaitOperation(InputWaitTimer owner, TimeSpan delay, InputCancellation? cancellation)
        {
            _owner = owner;
            _cancellation = cancellation;
            var delayTicks = (long)Math.Round(delay.TotalSeconds * Stopwatch.Frequency);
            Deadline = Stopwatch.GetTimestamp() + Math.Max(0, delayTicks);
        }

        internal long Deadline { get; }
        internal bool IsCanceled => Volatile.Read(ref _canceled) != 0;
        internal Task<bool> Task => _completion.Task;

        public void Cancel()
        {
            if (Interlocked.Exchange(ref _canceled, 1) != 0)
                return;
            _owner.SignalWake();
        }

        internal void MarkCanceled()
        {
            _ = Interlocked.Exchange(ref _canceled, 1);
            if (_completion.TrySetResult(false))
                _cancellation?.Detach(this);
        }

        internal void MarkElapsed()
        {
            if (_completion.TrySetResult(true))
                _cancellation?.Detach(this);
        }
    }

    private sealed class TaskDelayWait : ICancellableInputWait
    {
        private readonly InputCancellation? _cancellation;
        private readonly TaskCompletionSource<bool> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _canceled;

        internal TaskDelayWait(InputCancellation? cancellation)
        {
            _cancellation = cancellation;
        }

        public void Cancel()
        {
            if (Interlocked.Exchange(ref _canceled, 1) != 0)
                return;
            if (_completion.TrySetResult(false))
                _cancellation?.Detach(this);
        }

        internal Task<bool> RunAsync(TimeSpan delay)
        {
            _ = CompleteAfterDelayAsync(delay);
            return _completion.Task;
        }

        private async Task CompleteAfterDelayAsync(TimeSpan delay)
        {
            await Task.Delay(delay).ConfigureAwait(false);
            if (Volatile.Read(ref _canceled) == 0 && _completion.TrySetResult(true))
                _cancellation?.Detach(this);
        }
    }

    private static nint CreateNativeTimer(uint createFlags) =>
        CreateWaitableTimerExW(0, null, createFlags, TimerAllAccess);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWaitableTimerExW(
        nint attributes, string? name, uint createFlags, uint desiredAccess);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateEventW(
        nint attributes,
        [MarshalAs(UnmanagedType.Bool)] bool manualReset,
        [MarshalAs(UnmanagedType.Bool)] bool initialState,
        string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWaitableTimerEx(
        nint timer,
        ref long dueTime,
        int period,
        nint completionRoutine,
        nint completionArgument,
        nint wakeContext,
        uint tolerableDelay);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CancelWaitableTimer(nint timer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForMultipleObjectsEx(
        uint count, [In] nint[] handles, [MarshalAs(UnmanagedType.Bool)] bool waitAll,
        uint milliseconds, [MarshalAs(UnmanagedType.Bool)] bool alertable);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetEvent(nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);
}
