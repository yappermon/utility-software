using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;
using Xunit;

namespace CRUNE.Tests;

public sealed class RapidClickTimingTests
{
    [Theory]
    [InlineData(1, 15.625)]
    [InlineData(8, 15.625)]
    [InlineData(15, 15.625)]
    [InlineData(16, 31.25)]
    [InlineData(17, 31.25)]
    [InlineData(31, 31.25)]
    [InlineData(32, 46.875)]
    [InlineData(35, 46.875)]
    [InlineData(100, 109.375)]
    [InlineData(250, 250)]
    public void HighResolutionRapidClicksPreserveLegacyTickBuckets(int storedDelayMs, double expectedMs)
    {
        Assert.Equal(expectedMs,
            RapidClickTiming.EffectiveDelayMs(storedDelayMs, InputWaitTimerMode.HighResolution), 6);
    }

    [Theory]
    [InlineData(1, 16, 16)]
    [InlineData(2, 16, 16)]
    [InlineData(1, 35, 35)]
    [InlineData(2, 1, 1)]
    public void FallbackTimerModesUseTheStoredDelayDirectly(
        int modeValue, int storedDelayMs, double expectedMs)
    {
        var mode = (InputWaitTimerMode)modeValue;
        Assert.Equal(expectedMs, RapidClickTiming.EffectiveDelayMs(storedDelayMs, mode), 6);
    }

    [Fact]
    public void CompatibilityMappingDoesNotModifyTheConfiguredValue()
    {
        var config = new BindConfig();
        Assert.Equal(16, config.Current.FireDelayMs);

        var effective = RapidClickTiming.EffectiveDelayMs(
            config.Current.FireDelayMs, InputWaitTimerMode.HighResolution);

        Assert.Equal(31.25, effective, 6);
        Assert.Equal(16, config.Current.FireDelayMs);
    }
}

public sealed class InputWaitTimerTests
{
    [Fact]
    public void SelectTimerFallsBackFromHighResolutionToStandardThenTaskDelay()
    {
        var calls = new List<uint>();
        var highResolution = InputWaitTimer.SelectTimer(flags =>
        {
            calls.Add(flags);
            return 111;
        });
        Assert.Equal(InputWaitTimerMode.HighResolution, highResolution.Mode);
        Assert.Equal((nint)111, highResolution.Handle);
        Assert.Equal([InputWaitTimer.CreateWaitableTimerHighResolution], calls);

        calls.Clear();
        var standard = InputWaitTimer.SelectTimer(flags =>
        {
            calls.Add(flags);
            return flags == 0 ? 222 : 0;
        });
        Assert.Equal(InputWaitTimerMode.Standard, standard.Mode);
        Assert.Equal((nint)222, standard.Handle);
        Assert.Equal([InputWaitTimer.CreateWaitableTimerHighResolution, 0u], calls);

        calls.Clear();
        var taskDelay = InputWaitTimer.SelectTimer(flags =>
        {
            calls.Add(flags);
            return 0;
        });
        Assert.Equal(InputWaitTimerMode.TaskDelay, taskDelay.Mode);
        Assert.Equal(0, taskDelay.Handle);
        Assert.Equal([InputWaitTimer.CreateWaitableTimerHighResolution, 0u], calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TimerModesWaitAndCancelWithoutWaitingForTheDelay(int modeValue)
    {
        var mode = (InputWaitTimerMode)modeValue;
        using var timer = InputWaitTimer.CreateForMode(mode);
        if (mode != InputWaitTimerMode.HighResolution)
            Assert.Equal(mode, timer.Mode);

        Assert.True(await timer.WaitAsync(TimeSpan.FromMilliseconds(10)));

        var cancellation = new InputCancellation();
        var wait = timer.WaitAsync(TimeSpan.FromSeconds(10), cancellation);
        await Task.Delay(20);
        var sw = Stopwatch.StartNew();
        cancellation.Cancel();
        Assert.False(await wait.WaitAsync(TimeSpan.FromSeconds(2)));
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(1), $"Cancel took {sw.Elapsed}.");
    }

    [Fact]
    public async Task AlreadyCancelledWaitDoesNotStartTheDelay()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        var cancellation = new InputCancellation();
        cancellation.Cancel();

        var sw = Stopwatch.StartNew();
        Assert.False(await timer.WaitAsync(TimeSpan.FromSeconds(10), cancellation));
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromMilliseconds(100), $"Cancelled wait took {sw.Elapsed}.");
    }
}

public sealed class InputTimingEngineTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ReleaseDuringTimerWaitStopsRapidClicksAcrossTimerModes(int modeValue)
    {
        var mode = (InputWaitTimerMode)modeValue;
        using var timer = InputWaitTimer.CreateForMode(mode);
        using var proxy = new RecordingWaitTimer(timer);
        var clicks = 0;
        await using var harness = new EngineHarness(
            config => ConfigureRapidClick(config, 16),
            () =>
            {
                Interlocked.Increment(ref clicks);
                return true;
            },
            proxy);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => Volatile.Read(ref clicks) >= 1 && proxy.WaitCount >= 1);

            var releaseTimer = Stopwatch.StartNew();
            harness.Mouse(NativeInput.LeftUp);
            releaseTimer.Stop();
            Assert.True(releaseTimer.Elapsed < TimeSpan.FromMilliseconds(250),
                $"Release callback took {releaseTimer.Elapsed}.");
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);

            var clicksAfterRelease = Volatile.Read(ref clicks);
            await Task.Delay(80);
            Assert.Equal(clicksAfterRelease, Volatile.Read(ref clicks));
            Assert.NotEmpty(proxy.Delays);
            var expectedDelay = RapidClickTiming.EffectiveDelayMs(16, timer.Mode);
            Assert.All(proxy.Delays, delay => Assert.Equal(expectedDelay, delay, 6));
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReleaseLandingAsTimerFiresPreventsTheNextClick()
    {
        const int storedDelayMs = 16;
        var clicks = 0;
        EngineHarness? harness = null;
        var raceTimer = new FiringRaceTimer();
        raceTimer.OnTimerFired = () => harness!.Mouse(NativeInput.LeftUp);
        harness = new EngineHarness(
            config => ConfigureRapidClick(config, storedDelayMs),
            () =>
            {
                Interlocked.Increment(ref clicks);
                return true;
            },
            raceTimer);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);
            await Task.Delay(50);

            Assert.True(raceTimer.WaitCalled);
            Assert.Equal(1, Volatile.Read(ref clicks));
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReleaseCallbackDoesNotWaitForABlockedClickToFinish()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        var clickEntered = new ManualResetEventSlim(false);
        var allowClickToReturn = new ManualResetEventSlim(false);
        var clicks = 0;
        await using var harness = new EngineHarness(
            config => ConfigureRapidClick(config, 16),
            () =>
            {
                Interlocked.Increment(ref clicks);
                clickEntered.Set();
                allowClickToReturn.Wait(TimeSpan.FromSeconds(5));
                return true;
            },
            timer);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            Assert.True(clickEntered.Wait(TimeSpan.FromSeconds(2)));

            var sw = Stopwatch.StartNew();
            harness.Mouse(NativeInput.LeftUp);
            sw.Stop();

            Assert.True(sw.Elapsed < TimeSpan.FromMilliseconds(250), $"Release callback took {sw.Elapsed}.");
            Assert.Equal(1, Volatile.Read(ref clicks));
            Assert.Equal(1, harness.Service.ActiveRapidClickLoops);

            allowClickToReturn.Set();
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);
            await Task.Delay(60);
            Assert.Equal(1, Volatile.Read(ref clicks));
        }
        finally
        {
            allowClickToReturn.Set();
            await harness.DisposeAsync();
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task PauseAndStopCancelRapidClicksAndClearHeldState(int modeValue)
    {
        var mode = (InputWaitTimerMode)modeValue;
        using var timer = InputWaitTimer.CreateForMode(mode);
        using var proxy = new RecordingWaitTimer(timer);
        var clicks = 0;
        var config = CreateRapidClickConfig(16);
        await using var harness = new EngineHarness(
            _ => { },
            () =>
            {
                Interlocked.Increment(ref clicks);
                return true;
            },
            proxy,
            config);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => Volatile.Read(ref clicks) >= 1 && proxy.WaitCount >= 1);

            var disabled = config.Copy();
            disabled.Enabled = false;
            harness.Service.UpdateConfiguration(disabled);
            await harness.Service.StopAsync();
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);

            var clicksAfterPause = Volatile.Read(ref clicks);
            await Task.Delay(80);
            Assert.Equal(clicksAfterPause, Volatile.Read(ref clicks));
            Assert.False(harness.IsHeld(MouseButtonId.Left));
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    [Fact]
    public async Task ProfileSwitchCancelsOldRapidClicksAndUsesNewProfileDelay()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        using var proxy = new RecordingWaitTimer(timer);
        var clicks = 0;
        var config = CreateRapidClickConfig(16);
        config.Profiles[1].Bindings[MouseButtonId.Left] = BindAction.FireHold;
        config.Profiles[1].FireDelayMs = 32;
        await using var harness = new EngineHarness(
            _ => { },
            () =>
            {
                Interlocked.Increment(ref clicks);
                return true;
            },
            proxy,
            config);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => Volatile.Read(ref clicks) >= 1 && proxy.WaitCount >= 1);

            var switched = config.Copy();
            switched.ActiveProfileIndex = 1;
            harness.Service.UpdateConfiguration(switched);
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);

            var clicksAfterSwitch = Volatile.Read(ref clicks);
            await Task.Delay(80);
            Assert.Equal(clicksAfterSwitch, Volatile.Read(ref clicks));
            Assert.NotEmpty(proxy.Delays);
            Assert.All(proxy.Delays, delay => Assert.Equal(31.25, delay, 6));

            harness.Mouse(NativeInput.LeftUp);
            proxy.ClearDelays();
            var clicksBeforeSecondHold = Volatile.Read(ref clicks);
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() =>
                Volatile.Read(ref clicks) >= clicksBeforeSecondHold + 2 && proxy.WaitCount >= 1);
            harness.Mouse(NativeInput.LeftUp);
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);

            Assert.NotEmpty(proxy.Delays);
            Assert.All(proxy.Delays, delay => Assert.Equal(46.875, delay, 6));
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    [Fact]
    public async Task EngineHarnessDisposeIsIdempotent()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        var harness = new EngineHarness(_ => { }, () => true, timer);

        await harness.DisposeAsync();
        await harness.DisposeAsync();
    }

    [Fact]
    public async Task MultiClickExceptionIsReportedAndThrowingErrorSubscriberIsIsolated()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        var clicks = 0;
        var errors = 0;
        var config = new BindConfig();
        config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.DoubleClick;
        config.Profiles[0].ClickDelayMs = 1;
        await using var harness = new EngineHarness(
            _ => { },
            () =>
            {
                if (Interlocked.Increment(ref clicks) == 2)
                    throw new InvalidOperationException("multi-click send failed.");
                return true;
            },
            timer,
            config);
        harness.Service.Error += _ =>
        {
            Interlocked.Increment(ref errors);
            throw new InvalidOperationException("Error subscriber failed.");
        };
        harness.Service.Error += _ => Interlocked.Increment(ref errors);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => Volatile.Read(ref errors) >= 2);

            Assert.Equal(2, Volatile.Read(ref clicks));
            Assert.Equal(2, Volatile.Read(ref errors));
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    [Fact]
    public async Task MultiClickUsesConfiguredDelayWithoutRapidClickMapping()
    {
        using var timer = InputWaitTimer.CreateForMode(InputWaitTimerMode.HighResolution);
        using var proxy = new RecordingWaitTimer(timer);
        var clicks = 0;
        var config = new BindConfig();
        config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.DoubleClick;
        config.Profiles[0].ClickDelayMs = 16;
        await using var harness = new EngineHarness(
            _ => { },
            () =>
            {
                Interlocked.Increment(ref clicks);
                return true;
            },
            proxy,
            config);
        try
        {
            harness.Mouse(NativeInput.LeftDown);
            await WaitUntilAsync(() => Volatile.Read(ref clicks) >= 2);
            await WaitUntilAsync(() => harness.Service.ActiveRapidClickLoops == 0);

            Assert.Equal(2, Volatile.Read(ref clicks));
            Assert.Equal(16, Assert.Single(proxy.Delays), 6);
        }
        finally
        {
            await harness.DisposeAsync();
        }
    }

    private static BindConfig CreateRapidClickConfig(int storedFireDelayMs)
    {
        var config = new BindConfig();
        config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.FireHold;
        config.Profiles[0].FireDelayMs = storedFireDelayMs;
        return config;
    }

    private static void ConfigureRapidClick(BindConfig config, int storedFireDelayMs)
    {
        config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.FireHold;
        config.Profiles[0].FireDelayMs = storedFireDelayMs;
    }

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        var sw = Stopwatch.StartNew();
        while (!condition())
        {
            if (sw.ElapsedMilliseconds >= timeoutMs)
                throw new TimeoutException($"Condition was not met within {timeoutMs} ms.");
            await Task.Delay(5);
        }
    }

    private sealed class RecordingWaitTimer : IInputWaitTimer, IDisposable
    {
        private readonly IInputWaitTimer _inner;
        private readonly ConcurrentQueue<double> _delays = new();
        private int _waitCount;

        internal RecordingWaitTimer(IInputWaitTimer inner)
        {
            _inner = inner;
        }

        public InputWaitTimerMode Mode => _inner.Mode;
        internal double[] Delays => _delays.ToArray();
        internal int WaitCount => Volatile.Read(ref _waitCount);

        public Task<bool> WaitAsync(TimeSpan delay, InputCancellation? cancellation = null)
        {
            _delays.Enqueue(delay.TotalMilliseconds);
            Interlocked.Increment(ref _waitCount);
            return _inner.WaitAsync(delay, cancellation);
        }

        internal void ClearDelays()
        {
            while (_delays.TryDequeue(out _))
            {
            }
            Interlocked.Exchange(ref _waitCount, 0);
        }

        public void Dispose()
        {
            if (!ReferenceEquals(_inner, InputWaitTimer.Shared) && _inner is IDisposable disposable)
                disposable.Dispose();
        }
    }

    private sealed class FiringRaceTimer : IInputWaitTimer
    {
        internal Action? OnTimerFired { get; set; }
        internal bool WaitCalled { get; private set; }
        public InputWaitTimerMode Mode => InputWaitTimerMode.HighResolution;

        public Task<bool> WaitAsync(TimeSpan delay, InputCancellation? cancellation = null)
        {
            WaitCalled = true;
            OnTimerFired?.Invoke();
            return Task.FromResult(true);
        }
    }

    private sealed class EngineHarness : IAsyncDisposable
    {
        private delegate nint HookCallbackDelegate(int code, nuint message, nint data);

        private readonly InputRemappingService _service;
        private readonly HookCallbackDelegate _mouseCallback;
        private readonly nint _mouseData;
        private int _disposed;

        internal EngineHarness(
            Action<BindConfig> configure,
            Func<bool> click,
            IInputWaitTimer waitTimer,
            BindConfig? config = null)
        {
            config ??= new BindConfig();
            configure(config);
            _service = new InputRemappingService((_, _, _) => click(), waitTimer);
            _service.UpdateConfiguration(config);
            _mouseData = Marshal.AllocHGlobal(64);
            Marshal.Copy(new byte[64], 0, _mouseData, 64);
            _mouseCallback = CreateDelegate<HookCallbackDelegate>(_service, "ProcessMouseCallback");
        }

        internal InputRemappingService Service => _service;

        internal nint Mouse(int message) => _mouseCallback(0, (nuint)message, _mouseData);

        internal bool IsHeld(MouseButtonId button)
        {
            var field = typeof(InputRemappingService)
                .GetField("_heldInputs", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(typeof(InputRemappingService).FullName, "_heldInputs");
            var held = (HeldInputState)field.GetValue(_service)!;
            return held.IsHeld(InputIds.ForMouse(button));
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;
            _mouseCallback(0, (nuint)NativeInput.LeftUp, _mouseData);
            Marshal.FreeHGlobal(_mouseData);
            await _service.DisposeAsync();
        }

        private static T CreateDelegate<T>(object target, string methodName) where T : Delegate
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingMethodException(target.GetType().FullName, methodName);
            try
            {
                return (T)Delegate.CreateDelegate(typeof(T), target, method);
            }
            catch (ArgumentException)
            {
                var invoke = typeof(T).GetMethod("Invoke")!;
                var parameters = invoke.GetParameters()
                    .Select(parameter => Expression.Parameter(parameter.ParameterType, parameter.Name))
                    .ToArray();
                var call = Expression.Call(Expression.Constant(target), method, parameters);
                return Expression.Lambda<T>(call, parameters).Compile();
            }
        }
    }
}
