# CRUNE V10 Progress

## Current status — 2026-12-30

**V10 Milestone 1 is complete on local branch `v10-development` (not pushed).** V10 work is based on official V9.0.0 commit `3b8d6d137d122c4bb3dff746a4ee55b670b1b33e`; V9 `main`, `v9-stable`, `v9-ui-redesign`, tag `v9.0.0`, historical branches, the installed V9 app, and real user settings remain untouched.

- Full M1 report: [`V10_M1_ARCHITECTURE_AUDIT.md`](./V10_M1_ARCHITECTURE_AUDIT.md)
- Benchmark harness and results: [`benchmarks/README.md`](../benchmarks/README.md)
  - `benchmarks/results/microbenchmarks-csharp.json`
  - `benchmarks/results/app-baseline-csharp.json`
- V9 release record: [`V9_STABLE_RELEASE.md`](./V9_STABLE_RELEASE.md)

No Rust production code, C# rewrite, Macro Studio code, or desktop deployment change was made in M1.

## Milestone 1 — architecture audit, baseline, Rust feasibility, migration plan (complete)

### Repository/environment state

- Created local `v10-development` from `3b8d6d1` after verifying clean working tree and annotated tag `v9.0.0` (`811080d` → `3b8d6d1`).
- Installed V9 remains at `%LOCALAPPDATA%\Programs\CRUNE V9 Stable` (513 files, 185,048,365 bytes, ProductVersion `1.0.0+3b8d6d137d122c4bb3dff746a4ee55b670b1b33e`); shortcuts unchanged; live V9 process stayed running (PID omitted).
- Real `%APPDATA%\CRUNE\profiles.ini` and `%LOCALAPPDATA%\CRUNE\ui-settings.json` hash/timestamp unchanged before/after M1.
- Host: Windows 10 22H2 (19045) x64; Intel i3-7020U 2C/4T @ 2.30 GHz; 12 GB RAM; .NET SDK 10.0.405 / runtime 10.0.16; WinAppSDK 1.8.250907003.
- **Rust toolchain absent** (`rustc`, `cargo`, `rustup`, `.cargo`, `.rustup` absent); **MSVC/C++ build toolchain absent** (`cl`, `cmake`, `msbuild`, `vswhere` absent; Windows SDK only `10.0.18362.0`). No Rust/C++ compile or benchmark was possible locally; M2 must provision/verify toolchain first.

### Architecture findings

- Clean two-project direction: `CRUNE.App` (WinUI 3) → `CRUNE.Core` (config, stores, input, camera-flick, Windows settings); `CRUNE.Tests` → `CRUNE.Core`. Core has no WinUI dependency.
- Only performance-critical component is `CRUNE.Core/Input/NativeInput.cs` (`InputRemappingService`): dedicated hook thread, `WH_MOUSE_LL`/`WH_KEYBOARD_LL` callbacks, snapshot config swapped via `Volatile`, `Task.Run` per action, `Task.Delay` for multi-click/rapid-click, `SendInput` wrappers.
- UI shell wiring, five cached pages, controls, theme service, `WindowController` tray/hotkeys/subclass are separate from input engine; stores remain V7/V8-compatible (`profiles.ini` and separate `ui-settings.json`).
- Existing “Macros” category is only Camera Flick actions; **no Macro Studio/recorder/playback exists**. Root `Program.cs` (120 KB) is historical V7 WinForms material, not in the solution/build.
- `MainWindow` constructs concrete `InputRemappingService`; `MainViewModel` uses concrete input service/stores/direct Core types. No `IInputEngine` abstraction yet — M2 should add one.

### Measured C# baseline (V9 source, Release)

**Application-level** (`benchmarks/run-app-baseline.ps1`, isolated temporary build with distinct mutex/temp data dir to coexist with live installed V9; no real user data touched):

- Warm startup to Overview: **p50 1.49 s** (window handle p50 1.14 s); cold first run 4.61 s ready / 3.77 s handle.
- Memory at ready (warm): **~136.8 MB working set / ~58.9 MB private**, ~32 threads. After warm-up/navigation of all pages: ~156 MB WS / ~73 MB private.
- Visible idle CPU: p50 ~0.93% of one core (range 0–1.87% across 5 s samples); hidden tray idle after nav: 1.25% of one core (coarse 15.625 ms CPU tick sampling).
- UIA navigation latency (3 cycles, includes UIA overhead): Mouse p50 170 ms, Keyboard 59 ms, Profiles 140 ms, Settings 88 ms, Overview 130 ms.

**Microbenchmarks** (`benchmarks/CRUNE.Benchmarks`, .NET 10.0.16, 4 logical CPUs):

- Hook callback direct calls (unbound): mouse-move p50 300 ns / p99 900 ns / **48 B/event**; mouse button p50 400 ns / p99 1.7 µs / **120 B/event**; keyboard p50 400 ns / p99 1.7 µs / **80 B/event**. Allocations on hook path are a primary target.
- `UpdateConfiguration`: p50 8.6 µs / p99 27.6 µs, **4,296 B/op** (5,000 samples; UI edit path only).
- `QueueAction(Disabled)` dispatch → `InputSent`: p50 2.3 µs / p99 17.7 µs / max 74.5 µs; batch 2,000 actions = 15.55 ms (128.7k/s, **264.7 B/action**).
- `Task.Delay` actual p50: 1/4/8/15 ms requests all ~15.8–15.9 ms; 16 ms → **30.9 ms**; 35 ms → 46.8 ms; 100 ms → 109.9 ms. Timer quantization is the biggest behavioral scheduling issue (Rapid Click default 16 ms behaves ~31 ms; sub-16 ms delays collapse to ~15.9 ms).
- Stores: INI load p50 0.33 ms / save 2.22 ms; UI JSON load 0.30 ms / save 1.98 ms (sync on UI thread during edits; p99 saves ~6–7 ms, max 9–16 ms).
- Camera-flick math 9.34 ns/op; hook start p50 0.377 ms / stop 0.129 ms; minimal console process with hooks idle 0.31% one core.
- `NtQueryTimerResolution` read-only query: min 15.625 ms / max 0.5 ms / current 0.9973 ms; no timer/system settings changed.

### Rust feasibility and recommended V10 split

- Rust is feasible and preferred over C++ for the input engine: memory-safe native code, no GC/per-event allocations, deterministic hook thread/scheduler/timers, `windows-sys`/`windows` Win32 bindings, C ABI `cdylib`. C++ offers similar raw performance but more safety/build burden and no existing C++ code; not recommended for M1/M2.
- **Keep in C#/WinUI:** all XAML/pages/controls/view models, `BindConfig`/`ActionCatalog`/profile contracts, `IniConfigurationStore` (exact V7/V8 format/path), `UiSettingsStore`, `WindowsSystemSettings`, `WindowController`/`WindowInterop` initially, tests/verification scripts. Do not port legacy root files.
- **Move to Rust first:** low-level hooks, event filtering, held state, rapid-click/multi-click scheduling, `SendInput` wrappers and camera-flick injection, behind a thin C# `IInputEngine` + compact immutable snapshot DTO/adapter.
- **Migration order:** provision/verify Rust+MSVC toolchain (M2 prerequisite) → add C# `IInputEngine`/DTO + adapter with no behavior change → Rust crate with deterministic mock clock/injector tests and versioned C ABI → parity + differential benchmarks → make native adapter default only after evidence; keep C# fallback until then. Macro Studio and any broader throughput work remain later milestones, not M2.

### M1 verification

- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: **27/27 passed**.
- Benchmark micro harness build/run: succeeded, 0 warnings/errors; JSON results saved.
- App-level temp isolated build/run: succeeded, 0 warnings/errors; 7 startup runs + navigation/tray/idle samples saved.
- Real user data hashes and installed V9 state verified unchanged; V9 UIA/stability scripts deliberately not run because installed V9 is live and those scripts stop CRUNE/modify-then-restore real user data.

### Remaining uncertainties / M2 handoff

- Rust/C++ actual performance is unmeasured until toolchain is provisioned; no Rust figures are claimed.
- Real OS hook round-trip + `SendInput` latency and physical input behavior remain unmeasured (M1 prohibited disruptive physical testing).
- App baseline used isolated temp build and small samples; UIA overhead and host background load affect absolute numbers; no EventPipe GC/allocation counters available locally.
- Timer behavior across Windows 10 1809 (minimum target) and user machines needs validation in M2.
- M2 starts with toolchain setup + `IInputEngine`/snapshot DTO extraction + Rust FFI skeleton and differential benchmarks; no production switch until parity/tests pass.

## Files added in M1

- `Documentation/V10_M1_ARCHITECTURE_AUDIT.md`
- `Documentation/V10_PROGRESS.md`
- `benchmarks/README.md`
- `benchmarks/CRUNE.Benchmarks/CRUNE.Benchmarks.csproj`
- `benchmarks/CRUNE.Benchmarks/Program.cs`
- `benchmarks/run-app-baseline.ps1`
- `benchmarks/results/microbenchmarks-csharp.json`
- `benchmarks/results/app-baseline-csharp.json`

No existing tracked file was modified.
