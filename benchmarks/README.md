# CRUNE V10 M1 Performance Baseline Harness

This directory contains the reproducible M1 benchmark harness and measured baseline artifacts. It does not change production `CRUNE.App` or `CRUNE.Core` sources.

## Results

- `results/microbenchmarks-csharp.json` — isolated .NET/C# component microbenchmarks from `benchmarks/CRUNE.Benchmarks`.
- `results/app-baseline-csharp.json` — full WinUI application startup, idle CPU/memory, navigation latency, and close-to-tray measurements.

## Reproduce

Run from the repository root in Windows PowerShell 5.1 or later:

```powershell
# 1. Isolated component microbenchmarks (Release)
dotnet build .\benchmarks\CRUNE.Benchmarks\CRUNE.Benchmarks.csproj --configuration Release
.\benchmarks\CRUNE.Benchmarks\bin\Release\net10.0-windows10.0.19041.0\CRUNE.Benchmarks.exe .\benchmarks\results\microbenchmarks-csharp.json

# 2. Application-level baseline (Release, temporary isolated build)
powershell -NoProfile -ExecutionPolicy Bypass -File .\benchmarks\run-app-baseline.ps1
```

The app-level script builds a temporary copy of `CRUNE.App`/`CRUNE.Core` under `%TEMP%` with only two benchmark-isolation changes: a distinct single-instance mutex and a temporary user-data directory selected through `CRUNE_BENCH_DATA_DIR`. This lets the benchmark run alongside a live installed CRUNE V9 installation without touching the installation, its running process, or real files in `%APPDATA%\CRUNE` / `%LOCALAPPDATA%\CRUNE`. The temporary copy is removed when the script finishes.

## Safety

- No physical or synthetic input is injected for these measurements.
- No Windows pointer, scroll, or timer settings are changed.
- Hook lifecycle measurements briefly install normal low-level hooks and pass all events through; they do not alter system input settings.
- The microbenchmark exercises action dispatch with `BindAction.Disabled`, which does not call `SendInput`.
- The app-level harness never interacts with real user settings; the script prints real user-data hashes at the end as a check.

## Interpretation notes

- Microbenchmark callback timings call the private `ProcessMouseCallback` / `ProcessKeyboardCallback` methods directly; they exclude the Windows hook-chain round trip and kernel-to-user scheduling. Callback cases cover mouse move, unbound and bound (`Disabled`) mouse/keyboard input, and injected mouse/keyboard fast paths. Their `*AllocBytesPerEvent` fields measure managed allocation on the calling thread with `GC.GetAllocatedBytesForCurrentThread()`.
- Percentiles are nearest-rank over the samples collected in one run. The baseline machine is a 4-logical-processor Intel i3-7020U laptop with 12.78 GB RAM on Windows 10 22H2; results will vary with CPU, power plan, background load, and timer resolution.
- `Task.Delay` measurements reflect the host's timer state at measurement time; the harness queries `NtQueryTimerResolution` read-only and does not change timer resolution.
- Application startup/navigation figures include WinUI/WinAppSDK initialization and UIAutomation observation overhead; they are not hardware input latency measurements.
- Keep the JSON artifacts with the audit report (`Documentation/V10_M1_ARCHITECTURE_AUDIT.md`) for before/after comparison in later V10 milestones.
