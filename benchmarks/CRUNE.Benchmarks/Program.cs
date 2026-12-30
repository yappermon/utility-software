using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using CRUNE.Core.CameraFlick;
using CRUNE.Core.Configuration;
using CRUNE.Core.Input;

namespace CRUNE.Benchmarks;

internal static class Program
{
    private delegate nint HookCallbackDelegate(int code, nuint message, nint data);
    private delegate void QueueActionDelegate(BindAction action, BindConfig config);

    private const int WhMouseLl = 14;
    private const int WhKeyboardLl = 13;
    private const int WmMouseMove = 0x0200;
    private const int WmLeftButtonDown = 0x0201;
    private const int WmLeftButtonUp = 0x0202;
    private const int WmKeyDown = 0x0100;
    private const ulong MagicExtraInfo = 0x4D42494E;

    [DllImport("ntdll.dll")]
    private static extern int NtQueryTimerResolution(out uint minimum, out uint maximum, out uint current);

    private static readonly double NsPerTick = 1_000_000_000.0 / Stopwatch.Frequency;

    private static async Task<int> Main(string[] args)
    {
        var outputPath = args.Length > 0 ? args[0] : null;
        var results = new Dictionary<string, object?>
        {
            ["timestampUtc"] = DateTime.UtcNow.ToString("o"),
            ["machine"] = new Dictionary<string, object?>
            {
                ["os"] = RuntimeInformation.OSDescription,
                ["osArchitecture"] = RuntimeInformation.OSArchitecture.ToString(),
                ["processArchitecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["processorCount"] = Environment.ProcessorCount,
                ["runtime"] = RuntimeInformation.FrameworkDescription,
                ["stopwatchFrequency"] = Stopwatch.Frequency
            }
        };

        // Timer resolution is queried read-only; no process/system timer settings are changed.
        if (NtQueryTimerResolution(out var minRes, out var maxRes, out var curRes) == 0)
        {
            results["timerResolution"] = new Dictionary<string, object?>
            {
                ["minimumMs"] = minRes / 10000.0,
                ["maximumMs"] = maxRes / 10000.0,
                ["currentMs"] = curRes / 10000.0
            };
        }

        // Timestamp loop overhead baseline (included in per-call raw measurements below).
        var overhead = new double[20_000];
        for (var i = 0; i < overhead.Length; i++)
        {
            var t0 = Stopwatch.GetTimestamp();
            var t1 = Stopwatch.GetTimestamp();
            overhead[i] = (t1 - t0) * NsPerTick;
        }
        results["timestampOverheadNs"] = Summarize(overhead, "ns");

        // Trivial math: batch throughput, no per-call timestamp overhead.
        const int flickIterations = 2_000_000;
        long flickAcc = 0;
        var flickSw = Stopwatch.StartNew();
        for (var i = 0; i < flickIterations; i++)
            flickAcc += CameraFlickCalculator.CalculateDelta(30 + (i % 12) * 30, 1200, (i & 1) == 0);
        flickSw.Stop();
        results["cameraFlickCalculateDelta"] = new Dictionary<string, object?>
        {
            ["iterations"] = flickIterations,
            ["nsPerOp"] = flickSw.Elapsed.TotalNanoseconds / flickIterations,
            ["checksum"] = flickAcc
        };

        // Memory allocation baseline for config snapshots.
        var config = new BindConfig();
        var service = new InputRemappingService();
        service.UpdateConfiguration(config);

        var boundConfig = new BindConfig();
        boundConfig.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.Disabled;
        boundConfig.Profiles[0].KeyboardBindings[0x41] = BindAction.Disabled;
        var boundService = new InputRemappingService();
        boundService.UpdateConfiguration(boundConfig);

        var updateConfigStats = MeasurePerCall(200, 5000, () => service.UpdateConfiguration(config));
        results["updateConfiguration"] = updateConfigStats;

        long allocBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 2000; i++)
            service.UpdateConfiguration(config);
        long allocAfter = GC.GetAllocatedBytesForCurrentThread();
        results["updateConfigurationAllocBytesPerOp"] = (allocAfter - allocBefore) / 2000.0;

        // Private hook callback hot path. No hooks are installed and no input is injected or moved.
        var mouseCallback = CreateDelegate<HookCallbackDelegate>(service, "ProcessMouseCallback");
        var keyboardCallback = CreateDelegate<HookCallbackDelegate>(service, "ProcessKeyboardCallback");
        var boundMouseCallback = CreateDelegate<HookCallbackDelegate>(boundService, "ProcessMouseCallback");
        var boundKeyboardCallback = CreateDelegate<HookCallbackDelegate>(boundService, "ProcessKeyboardCallback");
        var mouseData = Marshal.AllocHGlobal(64);
        var keyboardData = Marshal.AllocHGlobal(64);
        try
        {
            Marshal.Copy(new byte[64], 0, mouseData, 64);
            Marshal.Copy(new byte[64], 0, keyboardData, 64);
            Marshal.WriteInt32(keyboardData, 0, 0x41); // VK_A, unbound in benchmark config.

            long sink = 0;
            var mouseMove = MeasurePerCall(2000, 100_000, () => { sink += mouseCallback(0, WmMouseMove, mouseData); });
            results["hookMouseMoveCallback"] = mouseMove;

            var mouseButton = MeasurePerCall(2000, 100_000, () => { sink += mouseCallback(0, WmLeftButtonDown, mouseData); });
            results["hookMouseButtonUnboundCallback"] = mouseButton;

            var keyboard = MeasurePerCall(2000, 100_000, () => { sink += keyboardCallback(0, WmKeyDown, keyboardData); });
            results["hookKeyboardUnboundCallback"] = keyboard;

            var boundMouseButton = MeasurePerCall(2000, 100_000,
                () => { sink += boundMouseCallback(0, WmLeftButtonDown, mouseData); });
            results["hookMouseButtonBoundCallback"] = boundMouseButton;

            var boundKeyboard = MeasurePerCall(2000, 100_000,
                () => { sink += boundKeyboardCallback(0, WmKeyDown, keyboardData); });
            results["hookKeyboardBoundCallback"] = boundKeyboard;
            results["callbackSink"] = sink;

            long mouseMoveAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += mouseCallback(0, WmMouseMove, mouseData);
            long mouseMoveAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookMouseMoveAllocBytesPerEvent"] = (mouseMoveAllocAfter - mouseMoveAllocBefore) / 100_000.0;

            long mouseButtonAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += mouseCallback(0, WmLeftButtonDown, mouseData);
            long mouseButtonAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookMouseButtonAllocBytesPerEvent"] = (mouseButtonAllocAfter - mouseButtonAllocBefore) / 100_000.0;

            long keyboardAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += keyboardCallback(0, WmKeyDown, keyboardData);
            long keyboardAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookKeyboardAllocBytesPerEvent"] = (keyboardAllocAfter - keyboardAllocBefore) / 100_000.0;

            long boundMouseAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += boundMouseCallback(0, WmLeftButtonDown, mouseData);
            long boundMouseAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookMouseButtonBoundAllocBytesPerEvent"] = (boundMouseAllocAfter - boundMouseAllocBefore) / 100_000.0;

            long boundKeyboardAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += boundKeyboardCallback(0, WmKeyDown, keyboardData);
            long boundKeyboardAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookKeyboardBoundAllocBytesPerEvent"] = (boundKeyboardAllocAfter - boundKeyboardAllocBefore) / 100_000.0;

            Marshal.WriteInt64(mouseData, 24, (long)MagicExtraInfo);
            var injectedMouse = MeasurePerCall(2000, 100_000, () => { sink += mouseCallback(0, WmLeftButtonDown, mouseData); });
            results["hookMouseInjectedFastPath"] = injectedMouse;
            long injectedMouseAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += mouseCallback(0, WmLeftButtonDown, mouseData);
            long injectedMouseAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookMouseInjectedFastPathAllocBytesPerEvent"] =
                (injectedMouseAllocAfter - injectedMouseAllocBefore) / 100_000.0;
            Marshal.Copy(new byte[64], 0, mouseData, 64);

            Marshal.WriteInt32(keyboardData, 8, 0x10);
            var injectedKeyboard = MeasurePerCall(2000, 100_000,
                () => { sink += boundKeyboardCallback(0, WmKeyDown, keyboardData); });
            results["hookKeyboardInjectedFastPath"] = injectedKeyboard;
            long injectedKeyboardAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 100_000; i++)
                sink += boundKeyboardCallback(0, WmKeyDown, keyboardData);
            long injectedKeyboardAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["hookKeyboardInjectedFastPathAllocBytesPerEvent"] =
                (injectedKeyboardAllocAfter - injectedKeyboardAllocBefore) / 100_000.0;
            Marshal.WriteInt32(keyboardData, 8, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(mouseData);
            Marshal.FreeHGlobal(keyboardData);
        }

        // Configuration load/save in an isolated temp directory.
        var tempDir = Directory.CreateTempSubdirectory("crune-v10-bench-");
        try
        {
            var iniPath = Path.Combine(tempDir.FullName, "profiles.ini");
            var iniStore = new IniConfigurationStore(iniPath);
            iniStore.Save(config);
            var loadStats = MeasurePerCall(100, 2000, () => iniStore.Load());
            results["configLoad"] = loadStats;
            var saveStats = MeasurePerCall(20, 300, () => iniStore.Save(config));
            results["configSave"] = saveStats;

            long loadAllocBefore = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 500; i++)
                _ = iniStore.Load();
            long loadAllocAfter = GC.GetAllocatedBytesForCurrentThread();
            results["configLoadAllocBytesPerOp"] = (loadAllocAfter - loadAllocBefore) / 500.0;

            var uiPath = Path.Combine(tempDir.FullName, "ui-settings.json");
            var uiStore = new UiSettingsStore(uiPath);
            uiStore.TrySave(UiTheme.System);
            results["uiSettingsLoad"] = MeasurePerCall(100, 2000, () => _ = uiStore.Load());
            results["uiSettingsSave"] = MeasurePerCall(20, 200, () => uiStore.TrySave(UiTheme.Dark));
        }
        finally
        {
            tempDir.Delete(true);
        }

        // Generic thread-pool dispatch overhead.
        var taskRunSamples = new double[1000];
        foreach (var _ in Enumerable.Range(0, 50))
            await Task.Run(() => { });
        for (var i = 0; i < taskRunSamples.Length; i++)
        {
            long end = 0;
            var start = Stopwatch.GetTimestamp();
            var task = Task.Run(() => Volatile.Write(ref end, Stopwatch.GetTimestamp()));
            await task;
            taskRunSamples[i] = (end - start) * NsPerTick;
        }
        results["taskRunDispatch"] = Summarize(taskRunSamples, "ns");

        // Macro/action dispatch pipeline: QueueAction with Disabled action (no SendInput injection).
        var queueAction = CreateDelegate<QueueActionDelegate>(service, "QueueAction");
        var macroLatency = new List<double>(1000);
        for (var i = 0; i < 50; i++)
            await MeasureQueueAction(queueAction, service, config);
        for (var i = 0; i < 1000; i++)
            macroLatency.Add(await MeasureQueueAction(queueAction, service, config));
        results["macroQueueActionDispatch"] = Summarize(macroLatency.ToArray(), "us");

        const int macroBatch = 2000;
        var completed = 0;
        Action<bool> handler = _ => Interlocked.Increment(ref completed);
        service.InputSent += handler;
        long macroAllocBefore = GC.GetTotalAllocatedBytes(true);
        var batchSw = Stopwatch.StartNew();
        for (var i = 0; i < macroBatch; i++)
            queueAction(BindAction.Disabled, config);
        var spin = new SpinWait();
        while (Volatile.Read(ref completed) < macroBatch && batchSw.Elapsed < TimeSpan.FromSeconds(10))
            spin.SpinOnce();
        batchSw.Stop();
        long macroAllocAfter = GC.GetTotalAllocatedBytes(true);
        service.InputSent -= handler;
        results["macroQueueActionBatch"] = new Dictionary<string, object?>
        {
            ["iterations"] = macroBatch,
            ["completed"] = Volatile.Read(ref completed),
            ["elapsedMs"] = batchSw.Elapsed.TotalMilliseconds,
            ["throughputPerSecond"] = macroBatch / Math.Max(batchSw.Elapsed.TotalSeconds, 0.000001),
            ["allocatedBytesPerAction"] = (macroAllocAfter - macroAllocBefore) / (double)macroBatch
        };

        // Timer/Loop timing consistency at current (unmodified) Windows timer resolution.
        var delayResults = new Dictionary<string, object?>();
        foreach (var requestedMs in new[] { 1, 4, 8, 15, 16, 35, 100 })
        {
            for (var i = 0; i < 5; i++)
                await Task.Delay(requestedMs);
            var samples = new double[80];
            for (var i = 0; i < samples.Length; i++)
            {
                var sw = Stopwatch.StartNew();
                await Task.Delay(requestedMs);
                sw.Stop();
                samples[i] = sw.Elapsed.TotalMilliseconds;
            }
            delayResults[requestedMs.ToString()] = Summarize(samples, "ms");
        }
        results["taskDelayActualMs"] = delayResults;

        results["waitableTimerHighResolution"] =
            await MeasureWaitTimerDelaysAsync(InputWaitTimerMode.HighResolution);
        results["waitableTimerStandard"] =
            await MeasureWaitTimerDelaysAsync(InputWaitTimerMode.Standard);
        results["waitableTimerTaskDelay"] =
            await MeasureWaitTimerDelaysAsync(InputWaitTimerMode.TaskDelay);

        // Rapid-click pacing, CPU, and cancellation with a fake click sender (no SendInput).
        results["rapidClick"] = await MeasureRapidClickAsync(InputWaitTimerMode.HighResolution);
        results["rapidClickStandardFallback"] = await MeasureRapidClickAsync(InputWaitTimerMode.Standard);
        results["rapidClickTaskDelayFallback"] = await MeasureRapidClickAsync(InputWaitTimerMode.TaskDelay);

        // Hook lifecycle and idle-hook component baseline (hooks are installed briefly; no input is sent).
        var startSamples = new double[20];
        var stopSamples = new double[20];
        for (var i = 0; i < startSamples.Length; i++)
        {
            var sw = Stopwatch.StartNew();
            await service.StartAsync();
            sw.Stop();
            startSamples[i] = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            await service.StopAsync();
            sw.Stop();
            stopSamples[i] = sw.Elapsed.TotalMilliseconds;
        }
        results["hookStartLatency"] = Summarize(startSamples, "ms");
        results["hookStopLatency"] = Summarize(stopSamples, "ms");

        var process = Process.GetCurrentProcess();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        process.Refresh();
        var baseWs = process.WorkingSet64 / (1024.0 * 1024.0);
        var basePrivate = process.PrivateMemorySize64 / (1024.0 * 1024.0);
        var baseThreads = process.Threads.Count;
        var baseCpu = process.TotalProcessorTime;

        await service.StartAsync();
        await Task.Delay(500);
        process.Refresh();
        var activeStartCpu = process.TotalProcessorTime;
        var activeStartWall = Stopwatch.GetTimestamp();
        await Task.Delay(5000);
        var activeEndWall = Stopwatch.GetTimestamp();
        process.Refresh();
        var activeCpu = process.TotalProcessorTime - activeStartCpu;
        var wallSeconds = (activeEndWall - activeStartWall) * NsPerTick / 1_000_000_000.0;
        results["hookIdle"] = new Dictionary<string, object?>
        {
            ["baselineWorkingSetMB"] = baseWs,
            ["baselinePrivateMB"] = basePrivate,
            ["baselineThreads"] = baseThreads,
            ["activeWorkingSetMB"] = process.WorkingSet64 / (1024.0 * 1024.0),
            ["activePrivateMB"] = process.PrivateMemorySize64 / (1024.0 * 1024.0),
            ["activeThreads"] = process.Threads.Count,
            ["measurementWallSeconds"] = wallSeconds,
            ["cpuSecondsOverInterval"] = activeCpu.TotalSeconds,
            ["cpuPercentOfOneCore"] = activeCpu.TotalSeconds / wallSeconds * 100.0,
            ["cpuPercentOfSystem"] = activeCpu.TotalSeconds / wallSeconds * 100.0 / Environment.ProcessorCount
        };
        await service.StopAsync();
        await service.DisposeAsync();
        await boundService.DisposeAsync();

        if (NtQueryTimerResolution(out _, out _, out var curResAfter) == 0)
        {
            results["timerResolutionAfter"] = new Dictionary<string, object?>
            {
                ["currentMs"] = curResAfter / 10000.0
            };
        }

        var json = JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });
        if (!string.IsNullOrEmpty(outputPath))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            File.WriteAllText(outputPath, json);
            Console.WriteLine($"Results written to {outputPath}");
        }
        else
        {
            Console.WriteLine(json);
        }
        return 0;
    }

    private static async Task<Dictionary<string, object?>> MeasureWaitTimerDelaysAsync(
        InputWaitTimerMode requestedMode)
    {
        using var timer = InputWaitTimer.CreateForMode(requestedMode);
        var delayResults = new Dictionary<string, object?>();
        foreach (var requestedMs in new[] { 1, 4, 8, 15, 16, 35, 100 })
        {
            for (var i = 0; i < 5; i++)
                await timer.WaitAsync(TimeSpan.FromMilliseconds(requestedMs));
            var samples = new double[40];
            for (var i = 0; i < samples.Length; i++)
            {
                var sw = Stopwatch.StartNew();
                await timer.WaitAsync(TimeSpan.FromMilliseconds(requestedMs));
                sw.Stop();
                samples[i] = sw.Elapsed.TotalMilliseconds;
            }
            delayResults[requestedMs.ToString()] = Summarize(samples, "ms");
        }
        return new Dictionary<string, object?>
        {
            ["requestedMode"] = requestedMode.ToString(),
            ["actualMode"] = timer.Mode.ToString(),
            ["actualMs"] = delayResults
        };
    }

    private static async Task<Dictionary<string, object?>> MeasureRapidClickAsync(
        InputWaitTimerMode requestedMode)
    {
        const int storedFireDelayMs = 16;
        var config = new BindConfig();
        config.Profiles[0].Bindings[MouseButtonId.Left] = BindAction.FireHold;
        config.Profiles[0].FireDelayMs = storedFireDelayMs;

        var clicks = new List<long>();
        var clicksGate = new object();
        bool Click(uint down, uint up, uint data)
        {
            lock (clicksGate)
                clicks.Add(Stopwatch.GetTimestamp());
            return true;
        }

        using var timer = InputWaitTimer.CreateForMode(requestedMode);
        var service = new InputRemappingService(Click, timer);
        service.UpdateConfiguration(config);
        var mouseCallback = CreateDelegate<HookCallbackDelegate>(service, "ProcessMouseCallback");
        int ActiveLoopCount() => service.ActiveRapidClickLoops;
        int ClickCount()
        {
            lock (clicksGate)
                return clicks.Count;
        }
        long[] SnapshotClicks()
        {
            lock (clicksGate)
                return clicks.ToArray();
        }

        var mouseData = Marshal.AllocHGlobal(64);
        try
        {
            Marshal.Copy(new byte[64], 0, mouseData, 64);

            mouseCallback(0, WmLeftButtonDown, mouseData);
            await Task.Delay(150);
            while (ClickCount() < 5)
                await Task.Delay(10);

            lock (clicksGate)
                clicks.Clear();

            var process = Process.GetCurrentProcess();
            process.Refresh();
            var cpuStart = process.TotalProcessorTime;
            var wallStart = Stopwatch.GetTimestamp();
            await Task.Delay(2000);
            var wallEnd = Stopwatch.GetTimestamp();
            process.Refresh();
            var cpuEnd = process.TotalProcessorTime;
            var windowClicks = SnapshotClicks();
            var activeThreads = process.Threads.Count;

            long releaseStart = Stopwatch.GetTimestamp();
            mouseCallback(0, WmLeftButtonUp, mouseData);
            long releaseEnd = Stopwatch.GetTimestamp();

            var spin = new SpinWait();
            while (ActiveLoopCount() > 0 &&
                   (Stopwatch.GetTimestamp() - releaseEnd) * NsPerTick / 1_000_000.0 < 1000)
                spin.SpinOnce();
            long cancelEnd = Stopwatch.GetTimestamp();
            await Task.Delay(100);
            var finalClicks = SnapshotClicks();
            var clicksAfterRelease = finalClicks.Count(timestamp => timestamp > releaseEnd);

            var intervals = new double[Math.Max(0, windowClicks.Length - 1)];
            for (var i = 1; i < windowClicks.Length; i++)
                intervals[i - 1] = (windowClicks[i] - windowClicks[i - 1]) * NsPerTick / 1_000_000.0;
            var wallSeconds = (wallEnd - wallStart) * NsPerTick / 1_000_000_000.0;
            var cpuSeconds = (cpuEnd - cpuStart).TotalSeconds;

            var cancelLatencies = new List<double>();
            var releaseCallbacks = new List<double>();
            for (var trial = 0; trial < 10; trial++)
            {
                lock (clicksGate)
                    clicks.Clear();
                mouseCallback(0, WmLeftButtonDown, mouseData);
                await Task.Delay(80);
                while (ClickCount() < 2)
                    await Task.Delay(5);
                var callbackStart = Stopwatch.GetTimestamp();
                mouseCallback(0, WmLeftButtonUp, mouseData);
                var callbackEnd = Stopwatch.GetTimestamp();
                releaseCallbacks.Add((callbackEnd - callbackStart) * NsPerTick);
                spin = new SpinWait();
                while (ActiveLoopCount() > 0 &&
                       (Stopwatch.GetTimestamp() - callbackEnd) * NsPerTick / 1_000_000.0 < 1000)
                    spin.SpinOnce();
                cancelLatencies.Add((Stopwatch.GetTimestamp() - callbackEnd) * NsPerTick / 1_000_000.0);
                await Task.Delay(20);
            }

            return new Dictionary<string, object?>
            {
                ["storedFireDelayMs"] = storedFireDelayMs,
                ["requestedMode"] = requestedMode.ToString(),
                ["actualMode"] = timer.Mode.ToString(),
                ["effectiveDelayMs"] = RapidClickTiming.EffectiveDelayMs(storedFireDelayMs, timer.Mode),
                ["rapidClickIntervalMs"] = intervals.Length > 0 ? Summarize(intervals, "ms") : null,
                ["clicksInWindow"] = windowClicks.Length,
                ["wallSeconds"] = wallSeconds,
                ["clicksPerSecond"] = windowClicks.Length / wallSeconds,
                ["cpuSeconds"] = cpuSeconds,
                ["cpuPercentOfOneCore"] = cpuSeconds / wallSeconds * 100.0,
                ["activeThreads"] = activeThreads,
                ["releaseCallbackDurationNs"] = Summarize(releaseCallbacks.ToArray(), "ns"),
                ["cancelLatencyMs"] = Summarize(cancelLatencies.ToArray(), "ms"),
                ["clicksAfterRelease"] = clicksAfterRelease
            };
        }
        finally
        {
            mouseCallback(0, WmLeftButtonUp, mouseData);
            Marshal.FreeHGlobal(mouseData);
            await service.DisposeAsync();
        }
    }

    private static async Task<double> MeasureQueueAction(
        QueueActionDelegate queueAction, InputRemappingService service, BindConfig config)
    {
        long end = 0;
        using var completed = new ManualResetEventSlim(false);
        Action<bool> handler = _ =>
        {
            Volatile.Write(ref end, Stopwatch.GetTimestamp());
            completed.Set();
        };
        service.InputSent += handler;
        try
        {
            var start = Stopwatch.GetTimestamp();
            queueAction(BindAction.Disabled, config);
            if (!completed.Wait(TimeSpan.FromSeconds(5)))
                throw new TimeoutException("QueueAction did not complete.");
            return (Volatile.Read(ref end) - start) * NsPerTick / 1000.0;
        }
        finally
        {
            service.InputSent -= handler;
        }
    }

    private static Dictionary<string, object?> MeasurePerCall(int warmup, int count, Action action)
    {
        for (var i = 0; i < warmup; i++)
            action();
        var samples = new double[count];
        for (var i = 0; i < count; i++)
        {
            var t0 = Stopwatch.GetTimestamp();
            action();
            var t1 = Stopwatch.GetTimestamp();
            samples[i] = (t1 - t0) * NsPerTick;
        }
        return Summarize(samples, "ns");
    }

    private static Dictionary<string, object?> Summarize(double[] values, string unit)
    {
        Array.Sort(values);
        double P(double p)
        {
            var index = (int)Math.Ceiling(p / 100.0 * values.Length) - 1;
            return values[Math.Clamp(index, 0, values.Length - 1)];
        }
        return new Dictionary<string, object?>
        {
            ["count"] = values.Length,
            ["unit"] = unit,
            ["min"] = values[0],
            ["p50"] = P(50),
            ["p95"] = P(95),
            ["p99"] = P(99),
            ["max"] = values[^1],
            ["mean"] = values.Average()
        };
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
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();
            var call = Expression.Call(Expression.Constant(target), method, parameters);
            return Expression.Lambda<T>(call, parameters).Compile();
        }
    }
}
