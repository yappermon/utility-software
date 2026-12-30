# CRUNE V10 M1 — Architecture Audit, Performance Baseline, and Rust Feasibility

**Date:** 2026-12-30
**Branch:** `v10-development` (local only; not pushed)
**Base commit:** `3b8d6d137d122c4bb3dff746a4ee55b670b1b33e` (official V9.0.0)
**Scope:** V10 Milestone 1 only — audit, reproducible baseline, Rust feasibility, and migration planning. No Rust production implementation, no C# component rewrite, no Macro Studio implementation, no changes to the V9 installation or user settings.
**M1 status:** **Complete** for the audit, baseline, feasibility assessment, and plan. Rust compilation/benchmarking could not be performed locally because no Rust or C++ toolchain is installed; that is recorded as an environment/feasibility constraint and a first M2 prerequisite, not hidden or fabricated.

---

## 1. Executive Summary

CRUNE V9 is a compact, two-project C# WinUI 3 application:

- **`CRUNE.App`** — WinUI 3 shell, five XAML pages, MVVM state, shared controls, theme service, and Win32 window/tray/hotkey integration.
- **`CRUNE.Core`** — configuration model, V7-compatible INI store, JSON UI settings store, camera-flick math, Windows pointer settings, and a low-level hook-based input remapping service.
- **`CRUNE.Tests`** — 27 xUnit tests covering configuration, UI preference storage, camera-flick math, and held-input state.

The source architecture is clean enough to extend without a rewrite. The only genuinely performance-critical component is **`InputRemappingService` in `CRUNE.Core/Input/NativeInput.cs`** (low-level hooks, action dispatch, multi-click timing, rapid-click holds, and `SendInput`). It is already isolated from WinUI and is the right first candidate for a native Rust engine behind a narrow interface. File stores, configuration metadata, theme handling, window/tray integration, and all XAML should remain in C#/WinUI for V10’s first native migration.

Key measured findings (full data in Sections 7–8):

- Warm visible startup reaches an interactive Overview in **p50 1.49 s** (window handle at p50 **1.14 s**); the cold first run took **4.61 s** to Overview. Startup ready working set is about **137 MB**, private memory about **59 MB**.
- Visible/hidden idle CPU is low but coarse-sampled: **0–1.9% of one core** visible and **1.25% of one core** hidden over 5 s samples (Windows processor-time accounting here is quantized to 15.625 ms ticks).
- The hook callback hot path is fast on average (**p50 300–400 ns** for unbound mouse/key events) but allocates **48–120 bytes per event** and has tail spikes up to **0.16–0.45 ms** in the direct-call harness. At high mouse polling rates, per-event allocation is unnecessary GC pressure on a low-level hook path.
- Action dispatch uses `Task.Run` per activation: **p50 2.3 µs / p99 17.7 µs** dispatch-to-`InputSent` for a no-op `Disabled` action, **264.7 bytes allocated per action**, and **128,658 actions/s** batch throughput with no injection. Task-per-action preserves little ordering/timing guarantee and adds pool/GC overhead.
- The largest behavioral performance issue is timer granularity: `Task.Delay(x)` for `x` = 1, 4, 8, and 15 ms all completed at about **15.8–15.9 ms p50**; a 16 ms request completed at **30.9 ms p50**. Multi-click spacing below ~16 ms is therefore effectively quantized, and Rapid Click (Hold) intervals below ~16 ms cannot reach their nominal rate. Default Fire delay 16 ms behaves closer to ~31 ms per click in this environment.
- Configuration and UI file operations are not hot-path bottlenecks: INI load p50 **0.33 ms**, save p50 **2.22 ms**; UI JSON load p50 **0.30 ms**, save p50 **1.98 ms**. However, they run synchronously on the UI thread when settings change, so the ~4–6 ms p95 single calls can cause visible UI jank; long tails reach 6–16 ms.
- Camera-flick math is negligible (**9.34 ns/op**).
- No Rust or C++ toolchain exists locally. Rust feasibility is therefore a source/architecture assessment; no Rust or C++ timings are claimed.

**Recommended V10 architecture split:** keep the WinUI/C# application, XAML, view models, profile/UI stores, configuration contracts, and Windows system-settings integration in C#; extract the input engine (hooks, action scheduling, rapid-click/multi-click timing, `SendInput`, camera-flick injection) into a Rust `cdylib` with a versioned C ABI and a thin C# `IInputEngine` adapter. Keep the current C# implementation behind the interface until Rust parity and benchmarks are proven. Do not port the legacy root `Program.cs` or attempt to move WinUI itself.

---

## 2. Scope, Constraints, and Method

### In scope

- Read the actual source of `CRUNE.App`, `CRUNE.Core`, `CRUNE.Tests`, solution/project files, verification scripts, and historical root files.
- Verify Git/release/installation state before changes.
- Design and run reproducible C# baselines separating:
  - **application-level measurements** (`benchmarks/run-app-baseline.ps1`), and
  - **isolated component microbenchmarks** (`benchmarks/CRUNE.Benchmarks`).
- Inspect local toolchains and Windows APIs relevant to a future Rust native engine.
- Produce a dependency map, component inventory, migration recommendation, risk list, testing strategy, and M2 entry plan.

### Explicit non-actions in M1

- No production source file under `CRUNE.App`, `CRUNE.Core`, or `CRUNE.Tests` was modified.
- No Rust/C++ production code, prototype, or build dependency was added.
- No Macro Studio/recorder/playback feature was added. V9 has no such feature.
- No stable V9 installation file, desktop/Start Menu shortcut, running V9 process, or real user settings file was changed.
- No physical or synthetic input was injected; no Windows pointer/scroll/timer settings were changed.
- The existing UIAutomation and stability scripts were inspected but **not executed**, because they stop running CRUNE instances, temporarily modify real `%APPDATA%`/`%LOCALAPPDATA%` files, and would disrupt the live installed V9 process the user has running.

### Method

1. Verified branch/tag/commit integrity and clean working tree before creating `v10-development` from the official V9.0.0 commit.
2. Inspected all current application/core/test source files and relevant build/verification scripts.
3. Added M1-only benchmark harness under `benchmarks/` and measured the unmodified V9 code in Release.
4. For full-app measurement, built a temporary isolated copy of the same source with only a distinct single-instance mutex and redirected data directory so it could run beside the live installed V9 without touching real user data. The temporary copy was deleted afterward.
5. Ran the existing Release unit tests to confirm the base remains green.
6. Re-checked user-data hashes, installed-app state, and Git status after measurements.

---

## 3. Repository, Branch, Release, and Environment State

### Git state

| Item | Value |
| --- | --- |
| Working directory | `%USERPROFILE%\Documents\utility-software-v8` |
| Current branch | `v10-development` |
| Branch base / HEAD before M1 commit | `3b8d6d137d122c4bb3dff746a4ee55b670b1b33e` |
| `main` / `v9-stable` / `v9-ui-redesign` | `3b8d6d137d122c4bb3dff746a4ee55b670b1b33e` (unchanged) |
| Tag `v9.0.0` | Annotated tag object `811080dec5642ca86062fea1f3f3f1a0ba1ca7d7`, dereferences to `3b8d6d1…` |
| Historical branches | `backup/v7-before-v8` (`31ad22c`), `v7-update` (`31ad22c`), `v8-winui-migration` (`c0e6808`), `v9-m3-wip-backup` (`5ef780b`) — preserved/unmodified |
| Branch push state | `v10-development` is local only; not pushed |
| Pre-existing working tree | Clean at `3b8d6d1` before M1 additions |

The only tracked-tree changes for M1 are the new files under `benchmarks/` and `Documentation/` described in Section 12.

### Stable V9 installation and user data (untouched)

| Item | Verified state |
| --- | --- |
| Install path | `%LOCALAPPDATA%\Programs\CRUNE V9 Stable` |
| Installed files / bytes | 513 files, 185,048,365 bytes |
| `CRUNE.exe` ProductVersion | `1.0.0+3b8d6d137d122c4bb3dff746a4ee55b670b1b33e` |
| Running process | Installed V9 process still running after M1 (PID omitted) |
| Shortcut targets | Desktop `CRUNE.lnk` and Start Menu `CRUNE V9 Stable.lnk` / `CRUNE.lnk` all point to the installed V9 `CRUNE.exe` |
| `%APPDATA%\CRUNE\profiles.ini` | Unchanged before/after (size, timestamp, and SHA-256 checked; values omitted) |
| `%LOCALAPPDATA%\CRUNE\ui-settings.json` | Unchanged before/after (size, timestamp, and SHA-256 checked; values omitted) |

Because the installed V9 process holds the `CRUNEV8SingleInstanceMutex`, launching the normal Release build would only restore the installed app and exit. The app-level baseline therefore used the isolated temporary build described in Section 7. It is source-identical to V9 for all measured behavior except the mutex string and data-folder selection, and it could not trigger or change the installed app’s data.

### Machine and toolchain inventory

| Item | Result |
| --- | --- |
| OS | Windows 10 Home Single Language, version 10.0.19045 (22H2), x64 |
| CPU | Intel Core i3-7020U @ 2.30 GHz, 2 physical cores / 4 logical processors |
| RAM | 12,481,060 KB total visible (~11.9 GiB); ~3.2 GiB free at survey time |
| .NET SDK | 10.0.405; MSBuild 18.9.25; runtime host 10.0.16 |
| .NET runtimes | Microsoft.NETCore.App 8.0.11, 10.0.11, 10.0.16; WindowsDesktop 8.0.11, 10.0.11, 10.0.16 |
| App target | `net10.0-windows10.0.19041.0`, min platform `10.0.17763.0`, `win-x64`, self-contained, unpackaged |
| WinUI / SDK packages | Microsoft.WindowsAppSDK `1.8.250907003`; Windows SDK package `10.0.28000.87`; SDK BuildTools `10.0.28000.3231` |
| PowerShell | Windows PowerShell 5.1.19041.6456 (Desktop); `pwsh` absent |
| **Rust** | **Absent** — no `rustc`, `cargo`, or `rustup` on PATH; no `%USERPROFILE%\.cargo` or `%USERPROFILE%\.rustup`; only `CARGO_TERM_PROGRESS_WHEN=never` is set |
| **C++/native build** | **Absent/unusable for build** — no `cl`, `cmake`, or `msbuild` on PATH; `vswhere` absent; no Visual Studio installation found; Windows Kits `10.0.18362.0` directory exists (linker not on PATH, and far older than the SDK package used by the app) |
| .NET tools | No global dotnet tools installed (no `dotnet-counters` / `dotnet-trace`) |

**Toolchain conclusion:** C# builds/tests and benchmarks are reproducible on this machine. Rust cannot be compiled, linked, benchmarked, or packaged locally until a Rust toolchain plus MSVC Build Tools/linker or a CI environment is supplied. The current installed Windows SDK alone is not a configured native build environment. Adding toolchains is an explicit infrastructure step for M2, not silently performed in M1.

---

## 4. Current Architecture Audit

### 4.1 Project and dependency map

```text
CRUNE.sln
├── CRUNE.App (WinUI 3 WinExe, net10.0-windows10.0.19041.0, win-x64, self-contained)
│   ├── Program.cs / App.xaml(.cs)       single-instance mutex, WinUI Application startup
│   ├── MainWindow.xaml(.cs)             shell, navigation cache, window/titlebar, wiring
│   ├── ViewModels/
│   │   ├── MainViewModel.cs             INotifyPropertyChanged state, commands, persistence orchestration
│   │   └── RelayCommand.cs              ICommand adapter
│   ├── Pages/                           Overview, Mouse, Keyboard, Profiles, Speed (Settings)
│   ├── Controls/                        BindingSelector, SegmentedControl
│   ├── Services/                        ThemeService, ThemePalette, MotionHelper, converter
│   ├── Windows/                         WindowController (tray/hotkeys/subclass), WindowInterop
│   ├── Themes/Theme.xaml                Light/Default(Dark)/HighContrast dictionaries + styles
│   └── Assets/                          logo.png, logo.ico
│
├── CRUNE.Core (class library, same target framework)
│   ├── Input/NativeInput.cs             P/Invoke + InputRemappingService + HeldInputState
│   ├── Configuration/BindConfig.cs      enums, ActionCatalog, MouseProfile, BindConfig
│   ├── Configuration/IniConfigurationStore.cs   profiles.ini load/validate/save
│   ├── Configuration/UiSettingsStore.cs ui-settings.json theme preference
│   ├── CameraFlick/CameraFlickCalculator.cs     angle snap + relative delta
│   └── Windows/WindowsSystemSettings.cs SystemParametersInfo pointer/scroll read/write
│
├── CRUNE.Tests (xUnit; references CRUNE.Core)
│   ├── ConfigurationTests.cs            held state, INI round-trip/legacy/errors, flick math
│   └── UiSettingsStoreTests.cs          JSON theme round-trip/fallback/error safety
│
├── scripts/verification/                PowerShell UIAutomation/stability scripts (V9 baseline)
├── Documentation/                       V9 release/handoff/planning docs + this V10 audit/progress
└── Legacy root files                    Program.cs, build.ps1, README_V8.md, MIGRATION_PLAN.md,
                                         root logo.ico/CRUNE.lnk — historical V7 WinForms material,
                                         not in CRUNE.sln and not used by V9
```

**Dependency direction:** `CRUNE.App` → `CRUNE.Core`; `CRUNE.Tests` → `CRUNE.Core`. `CRUNE.Core` has no reference to `CRUNE.App` or WinUI. This is a good seam: the input engine can be replaced without touching XAML or WinUI page code, provided a narrow application-facing contract is introduced.

**Current coupling caveats:**

- `MainWindow` constructs `new InputRemappingService()` directly; `MainViewModel` takes a concrete `InputRemappingService`, concrete `IniConfigurationStore`/`UiSettingsStore`, and works directly with `BindConfig`, `BindAction`, `ActionCatalog`, `MouseButtonId`, `UiTheme`, and `WindowsSystemSettings`. There is no `IInputEngine`/store abstraction yet.
- `CRUNE.Core` mixes UI-facing contracts (`ActionCatalog` presentation strings/categories/tags, `BindAction` enum, profile names) with the native input implementation (`NativeInput`/`InputRemappingService`). A Rust engine should consume a small numeric snapshot DTO rather than move presentation metadata or profile classes into native code.
- `MainWindow` wires `InputSent`/`Error` events to `DispatcherQueue.TryEnqueue(...)`; this is the only cross-thread UI marshaling path from the input service.

### 4.2 Startup, runtime, and shutdown lifecycle

1. **Single instance** (`CRUNE.App/Program.cs`): creates named mutex `CRUNEV8SingleInstanceMutex`; if already held, tries `FindWindow(null, "CRUNE V9")` to show/foreground the existing window, otherwise shows a MessageBox, then exits.
2. **WinUI startup**: `ComWrappersSupport.InitializeComWrappers()`, `Application.Start`, installs `DispatcherQueueSynchronizationContext`, creates `App`, loads `App.xaml` resources/themes, `App.OnLaunched` creates `MainWindow` and activates it.
3. **MainWindow constructor**: `InitializeComponent()`, gathers nav items, gets HWND through `WindowInterop.GetHandle`, creates `WindowController`, creates `MainViewModel(_input)`, creates `ThemeService`, subscribes events, configures window (move/resize, custom titlebar, titlebar colors), starts async input initialization, initializes tray icon/hotkeys/subclass, sets enabled status, navigates to Overview.
4. **MainViewModel constructor**: loads `ui-settings.json` theme, synchronously loads/validates `profiles.ini` (or defaults with warning/status on failure), initializes binding/profile collections, reads current Windows pointer/scroll/precision settings via `SystemParametersInfo`, calls `_input.UpdateConfiguration(_config)` which deep-copies the config snapshot and cancels rapid clicks.
5. **Input startup** (`InitializeInputAsync` → `SetEnabledAsync`/`StartAsync`): gates enable state with `SemaphoreSlim`; if config enabled, start hook thread. Hook thread installs `WH_MOUSE_LL` and `WH_KEYBOARD_LL`, creates message queue with `PeekMessage`, signals startup, and runs `GetMessage`/`TranslateMessage`/`DispatchMessage` until `WM_QUIT` posted by stop.
6. **Theme**: `ThemeService` sets root `RequestedTheme` from System/Light/Dark, listens to `ActualThemeChanged` and `UISettings.ColorValuesChanged`, updates titlebar colors via `ThemePalette`.
7. **Window/tray** (`WindowController`): subclasses window with `SetWindowSubclass`; loads tray icon via `Shell_NotifyIconW`; registers F8 toggle and F9 show/hide via `RegisterHotKey(..., MOD_NOREPEAT, ...)`; `WM_CLOSE` hides to tray instead of exiting unless `AllowClose`; tray menu has Open/Pause-Resume/Exit; handles `WM_HOTKEY`, `WM_SHOWWINDOW`, tray callbacks, `WM_SYSCOMMAND SC_CLOSE`.
8. **Shutdown**: tray Exit sets `AllowClose`, calls `Close()`; `MainWindow_Closed` disables remapping (which persists `Enabled=false` to `profiles.ini` if it was enabled), disposes `InputRemappingService` (posts `WM_QUIT`, waits completion, unhooks), unsubscribes theme/VM events, disposes `WindowController` (unregister hotkeys, remove tray icon, remove subclass, destroy icon).
9. **Navigation**: five destinations are cached (`NavigationCacheMode="Required"` per design docs); `NavigateTo` calls `Frame.Navigate(pageType, _viewModel, EntranceNavigationTransitionInfo)`; pages set `DataContext` in `OnNavigatedTo`; responsive layout is adjusted in code-behind on `SizeChanged`/`Loaded`.

### 4.3 Input remapping and action pipeline

- **Mouse hook callback** (`ProcessMouseCallback`): early pass-through for `code < 0`; marshals `MouseHookData` via `Marshal.PtrToStructure<MouseHookData>`; skips injected events whose `ExtraInfo == MagicExtraInfo (0x4D42494E)`; maps button message; constructs `inputId = "mouse:" + button` string; stops rapid clicks on up; suppresses repeats/suppresses disabled; if enabled and binding action exists and is not Default:
  - `FireHold`: on down, starts rapid-click loop (CTS in dictionary keyed by inputId, `Task.Run` loop calling `SendMouseClick` then `await Task.Delay(clamp(delay,1,250), token)`).
  - other actions: on down (except `Disabled`), `QueueAction(action, config)`.
- **Keyboard hook callback** (`ProcessKeyboardCallback`): filters key messages; marshals `KeyboardHookData`; ignores injected flag (`0x10`) or MagicExtraInfo; reserves F8/F9; builds `"key:" + key` string; suppresses repeats via `HeldInputState` lock; stops rapid clicks on key up; if enabled/bound/non-Default:
  - FireHold starts rapid-click loop on down.
  - Other actions: if foreground window is this app, passes through (except FireHold); otherwise queues action on down; `Disabled` is suppressed without injection.
- **Snapshot model**: `UpdateConfiguration` deep-copies `BindConfig` (`BindConfig.Copy()` copies four profiles and dictionaries), writes via `Volatile.Write` to `_configuration`, sets `_enabled`, and cancels rapid clicks. Hook callbacks read `Volatile.Read(ref _configuration)`; a queued action captures the snapshot reference (`config`) and uses its `Current` profile click delay and flick settings. There is no lock on the snapshot read itself; collections inside the snapshot are not mutated after publication by convention.
- **Action execution** (`QueueAction` → `ExecuteActionAsync`): each activation creates `Task.Run(async …)`; executes one action: `SendMouseClick` (2 `INPUT`s) for clicks/navigation, multi-click (2/3/4 clicks with `Task.Delay(clickDelay)` between), `SendKeyCombo` (modifier down/key down/key up/modifier up), `SendSingleKey` (key down/key up), or `SendCameraFlick` (1 relative `MOUSEEVENTF_MOVE` `SendInput` with computed delta). After completion, invokes `InputSent?.Invoke(sent)`. Exceptions in hook callback pathway trigger `DisableAfterHookFailure` (sets enabled 0, cancels rapid clicks, raises `Error`).
- **Held input state**: `HeldInputState` is a lock-protected `HashSet<string>` with `TryPress`, `IsHeld`, `Release`, `Clear`; used to suppress key/mouse auto-repeat while held; separate from rapid-click CTS dictionary which has its own lock.
- **SendInput wrappers** (`NativeInput`): P/Invoke `user32!SendInput` with `INPUT` (union Mouse/Keyboard) structs; `ExtraInfo = MagicExtraInfo` marks injected events; all wrappers check returned count.

### 4.4 Persistence, UI state, and system settings

- **`profiles.ini`** (`IniConfigurationStore`, path `%APPDATA%\CRUNE\profiles.ini`):
  - Global keys: `Enabled`, `ActiveProfileIndex`, `FlickAngleDegrees`, `FlickRight`, `FlickMouseCountsPer360`.
  - Four `[Profile0]`..`[Profile3]` sections with `Name`, `ClickDelayMs`, `FireDelayMs`, mouse binding entries (`Left`, `Right`, `Middle`, `XButton1`, `XButton2`) and keyboard `Keyboard_<VK>` entries.
  - Load is line-based, ignores blank/`#` comments, collects warnings for malformed/unknown keys, clamps/normalizes values, returns defaults if missing, wraps IO/access exceptions in `InvalidOperationException`.
  - Save copies and normalizes snapshot, writes all lines to a temporary file with UTF-8 no BOM, then atomic `File.Move(temp, path, overwrite: true)`; cleans temp on failure.
  - Format/path must remain V7/V8-compatible; this is a hard compatibility constraint for V10.
- **`ui-settings.json`** (`UiSettingsStore`, path `%LOCALAPPDATA%\CRUNE\ui-settings.json`):
  - Stores `{"theme":"System|Light|Dark"}`; `Load` parses case-insensitively, falls back to `System` on missing/invalid/unreadable/unknown data; `TrySave` validates enum, writes temp JSON, moves atomically, returns `false` on failure rather than throwing. Theme is UI-only and kept separate so `profiles.ini` is untouched.
- **Windows pointer/scroll settings** (`WindowsSystemSettings`): read/write via `SystemParametersInfo`:
  - `SPI_GETMOUSESPEED`/`SPI_SETMOUSESPEED` (1–20),
  - `SPI_GETWHEELSCROLLLINES`/`SPI_SETWHEELSCROLLLINES` (1–10),
  - `SPI_GETMOUSE`/`SPI_SETMOUSE` (3-int array, acceleration flag in `[2]`),
  - writes use `SPIF_UPDATEINIFILE | SPIF_SENDCHANGE`; failures throw `Win32Exception`.
  - `MainViewModel.ResetWindowsSettings` writes standard values 10/3/false and re-reads on error.
- **`MainViewModel` behaviors**: loads state, exposes computed display properties for Overview/Profile/Mouse/Keyboard rows; `ThemeIndex` setter persists JSON and raises `ThemePreferenceChanged`; `HandleKeyCapture` reserves Esc/F8/F9, adds default keyboard binding and saves; `ChangeAction`, `SelectProfile`, `ResetActiveProfile`, `CreateProfile`, `RemoveProfile` mutate config, persist immediately, refresh VM collections, and call `_input.UpdateConfiguration(_config)`; `RefreshKeyboardBindings` recreates `KeyboardBindingViewModel` items on every search text change (small list, UI only); `OpenKreoSoftware` launches fixed optional path via shell if present; `SetEnabledAsync` toggles config, saves, starts/stops hooks, updates status.
- **Theme/UI services**: `ThemeService` uses cached `UISettings`; `MotionHelper` caches one `UISettings`; `ThemePalette` traverses `Application.Current.Resources`/`ThemeDictionaries` recursively each lookup; `BindingSelector` generates `RadioButton` option rows on flyout/category change and animates selection pulse; `SegmentedControl` builds radio segments and animated indicator. Pages use code-behind responsive reflow rather than `AdaptiveTrigger` because AdaptiveTrigger did not activate in this desktop host.

### 4.5 Existing macro capability and legacy files

- **No Macro Studio or macro recorder/playback engine exists.** The “Macros” category in `ActionCatalog` contains only the three Camera Flick actions; multi-click and Rapid Click (Hold) are action behaviors on the input service. The UI label “Keyboard & macros” refers to rebinding keyboard inputs to these built-in actions.
- **Root `Program.cs` (120 KB)** is historical V7 WinForms code retained for history. It contains its own `NativeMethods`, `BindConfig`/`MouseProfile`, WinForms controls, tray icon, hooks, `Thread.Sleep` FireHold loop, and `MainForm`, with `Application.Run(new MainForm())`. It is not built by `CRUNE.sln`, has no reference from `CRUNE.App`/`CRUNE.Core`, and should not be treated as a V10 production asset or migrated. Its comment “macros keep running at ~0% CPU” is historical UI copy, not a macro subsystem.
- `build.ps1`, `README_V8.md`, `MIGRATION_PLAN.md`, root `logo.ico`, and `.lnk` files are likewise legacy/reference material; `build-v8.ps1` is a legacy-named helper that restores/tests/builds the current V9 solution.

---

## 5. Component Inventory and Migration Assessment

Recommendations use: **Keep C#** (UI/contract stay managed), **Wrap in C#** (thin C# boundary around native), **Move to Rust** (native engine candidate).

| Component / location | Behavior | Dependents | Performance sensitivity | Rust migration benefit | Recommendation |
| --- | --- | --- | --- | --- | --- |
| `CRUNE.Core/Input/NativeInput.cs` — `InputRemappingService` (`StartAsync`, `StopAsync`, callbacks, `QueueAction`, `ExecuteActionAsync`, rapid clicks) | Owns hook thread/message loop, filters events, dispatches bound actions, manages held state/CTS, injects input | `MainWindow` (constructs/wires events), `MainViewModel` (start/stop/config), `CRUNE.Tests` (`HeldInputState`) | **Critical:** runs on every low-level mouse/key event; callback blocks OS hook chain; action timing/order matters | **High:** deterministic native event loop, no GC/managed marshaling on hot path, precise scheduling, bounded workers/timers | **Move to Rust first** behind C# `IInputEngine` adapter; keep C# snapshot/DTO and fallback until parity proven |
| `CRUNE.Core/Input/NativeInput.cs` — P/Invoke structs/wrappers (`SendMouseClick`, `SendCameraFlick`, `SendKeyCombo`, `SendSingleKey`) | Win32 hook APIs, `SendInput`, message loop, injected-event marker | `InputRemappingService`, `CameraFlickCalculator` | **High:** injection per action | **High:** `windows-sys` FFI, blittable layout, no repeated marshaling/arrays, exception-free native calls | **Move with input engine**; preserve exact struct layouts/flags and `MagicExtraInfo` marker |
| `CRUNE.Core/Input/NativeInput.cs` — `HeldInputState` / rapid-click state | Suppresses repeated downs; CTS dictionary tracks FireHold activations | `InputRemappingService`, unit tests | **High:** per-event locks/dictionary | **High:** single-owner engine thread or fine-grained native state; native timer wheel/cancellation | **Move with input engine**; retain behavior tests |
| `CRUNE.Core/CameraFlick/CameraFlickCalculator.cs` | Angle snap to 30° (30–360), clamp counts 1–10000, integer delta `max(1, counts*angle/360)` with sign | `NativeInput.SendCameraFlick`; tests | **Very low** (9.34 ns/op; negligible) | Negligible by itself; trivial cross-language parity check | **Keep C# math as contract/reference**; compute in Rust at action time if engine owns flick, with golden tests; not a standalone migration target |
| `CRUNE.Core/Configuration/BindConfig.cs` — enums, `ActionCatalog`, `MouseProfile`, `BindConfig` | V7-compatible model, action metadata (title/category/tag/description), copy/normalize | `MainViewModel`, `MainWindow`, `NativeInput`, stores, controls, tests | **Low–medium:** snapshot copy 8.6 µs/4.3 KB on config changes; lookup used in hook path (`Current` only) | **Low:** do not move UI metadata; use a compact engine snapshot DTO | **Keep C#** as authoritative config/UI contract; pass immutable numeric snapshot to Rust |
| `CRUNE.Core/Configuration/IniConfigurationStore.cs` | `profiles.ini` load/validate/atomic save/warnings | `MainViewModel`, tests | **Low** (startup/edits only; 0.33 ms load, 2.22 ms save p50) | **Low:** I/O and compatibility risk outweigh native gain | **Keep C#** (preserve exact path/format/atomic-save behavior) |
| `CRUNE.Core/Configuration/UiSettingsStore.cs` | `ui-settings.json` theme load/save/fallback | `MainViewModel`, tests | **Low** (startup/theme changes only) | **None/low:** pure UI preference storage | **Keep C#** |
| `CRUNE.Core/Windows/WindowsSystemSettings.cs` | Read/write Windows pointer speed, scroll lines, pointer precision via `SystemParametersInfo` | `MainViewModel` | **Low** (startup read/user edit only) | **Low:** trivial P/Invoke; no hot path | **Keep C#** initially; optionally share native helper later only if API ownership warrants it |
| `CRUNE.App/Program.cs`, `App.xaml(.cs)` | Mutex, COM wrappers, WinUI application start, main window launch | OS, `MainWindow` | **Startup critical** (WinUI startup ~1.1–1.5 s warm) | **None:** cannot move WinUI/XAML startup to Rust | **Keep C#/WinUI** |
| `CRUNE.App/MainWindow.xaml(.cs)` | Shell, navigation cache, titlebar/window configuration, service wiring/events, close/exit | XAML resources, pages, VM, Core, `WindowController`, `ThemeService` | **Startup + UI thread responsiveness** | **None/low:** tightly coupled to WinUI/WinRT | **Keep C#/WinUI**; add thin engine abstraction wiring only |
| `CRUNE.App/ViewModels/MainViewModel.cs`, `RelayCommand.cs` | Presentation state, commands, profile/binding ops, sync saves, input config updates, system settings orchestration | Pages, `MainWindow`, Core, `BindingSelector`/controls | **UI thread:** property changes and synchronous file saves (3–16 ms tails) affect UI jank; config refresh costs low | **Low:** state/persistence orchestration belongs in managed UI layer | **Keep C#**; in M2 move file saves off UI thread or debounce only if behavior/compatibility preserved; introduce interfaces |
| `CRUNE.App/Pages/*` (Overview, Mouse, Keyboard, Profiles, Speed/Settings XAML + code-behind) | Page layouts, responsive reflow, input handlers, dialogs, settings controls | ViewModel, controls, theme | **UI render/nav** (measured UIA nav p50 59–170 ms; includes test overhead) | **None** | **Keep C#/XAML** |
| `CRUNE.App/Controls/BindingSelector.xaml(.cs)` | Flyout action picker with category segments, generated option chips, keyboard support, pulse animation | Mouse/Keyboard pages, `ActionCatalog`, `SegmentedControl` | **UI interaction only** (small 32-action catalog; rebuild on open/category) | **None** | **Keep C#/XAML** |
| `CRUNE.App/Controls/SegmentedControl.xaml(.cs)` | Radio segment control + animated indicator; used by Appearance/categories | Pages, `BindingSelector` | **UI interaction only** | **None** | **Keep C#/XAML** |
| `CRUNE.App/Services/ThemeService.cs`, `ThemePalette.cs`, `MotionHelper.cs`, `BooleanToVisibilityConverter.cs` | Theme application/system follow, color lookup, animation preference, bool→visibility | `MainWindow`, pages, controls | **Low–medium** (theme switches/titlebar lookup; startup resource resolution) | **None** | **Keep C#** |
| `CRUNE.App/Themes/Theme.xaml` | 747-line Light/Default(Dark)/HighContrast dictionaries + shared styles/gradients | All XAML | **Startup/resource lookup/render** | **None** | **Keep XAML** |
| `CRUNE.App/Windows/WindowController.cs` | Win32 window subclass, tray icon/menu, F8/F9 global hotkeys, close-to-tray, show/hide | `MainWindow`, `WindowInterop`, OS shell | **Low–medium** (window messages/hotkeys; startup tray setup) | **Low–medium:** could use native Win32, but UI window handle/lifecycle is WinUI-bound; high regression risk for modest gain | **Keep C#** for initial native migration; revisit only after input engine proves toolchain/value |
| `CRUNE.App/Windows/WindowInterop.cs` | HWND access, `FindWindow` restore, MessageBox | `Program`, `MainWindow`, `WindowController` | **Low** (startup/second-instance) | **None** | **Keep C#** |
| `CRUNE.Tests/*.cs` | 27 xUnit tests for config, UI settings, flick, held state | `CRUNE.Core` | N/A | N/A | **Keep C# test project**; extend with interface parity and native integration tests in M2 |
| `scripts/verification/*` | PowerShell UIAutomation (78 checks) and stability audit (19 checks) | Running app, user data backup/restore | N/A | N/A | **Keep PowerShell**; add non-destructive benchmark/test harnesses |
| Legacy root `Program.cs`, `build.ps1`, `README_V8.md`, `MIGRATION_PLAN.md`, root `logo.ico`/`.lnk` | Historical V7 WinForms source/docs/links | None in current build | N/A | N/A | **Do not migrate; leave historical untouched** |
| `benchmarks/*` (added in M1) | Repro harness + JSON baselines | None in production build | N/A | N/A | **Keep as V10 benchmark evidence**; expand for native comparison |
| `CRUNE.App` / `CRUNE.Core` project files | Package/target configuration; App references Core | Build | N/A | M2 adds native asset copy/packaging hook only when Rust slice begins | **Keep C# build**, add deterministic native build step in M2 |

---

## 6. Performance-Sensitive Paths and Bottleneck Analysis

1. **Low-level hook callback path (highest risk)**
   - Runs on the dedicated hook thread’s message loop; any slow callback delays processing of subsequent system input and can affect system-wide responsiveness.
   - Every mouse move invokes `MouseCallback`/`ProcessMouseCallback` even though only button events can remap; every event pays P/Invoke callback transition, `Marshal.PtrToStructure`, and `CallNextHookEx`.
   - Measured managed allocation per direct callback: **48.0 B** (mouse move), **120.1 B** (unbound mouse button), **80.0 B** (unbound keyboard). The mouse-button/keyboard paths also allocate strings like `"mouse:" + button` / `"key:" + key` (and enum/boxing paths) for `inputId` on every event. Generic `PtrToStructure<T>` contributes to per-call allocation on this runtime; regardless of exact attribution, the measured allocation is real and avoidable.
   - Unbound callback tail latency in the harness reached **163–449 µs** (max) with p99 0.6–1.7 µs; such outliers on a hook thread are worth removing through allocation-free, blittable native callbacks. The harness excludes the OS hook-chain round trip, so real end-to-end hook latency is higher and not measured here.

2. **Action scheduling (`Task.Run` per activation)**
   - Each bound press calls `Task.Run(async () => ExecuteActionAsync(...))`; each rapid-click hold starts another `Task.Run` loop. There is no bounded queue, no ordering guarantee between actions, and no dedicated timing scheduler.
   - Dispatch to `InputSent` (no-op `Disabled` action) measured p50 **2.3 µs**, p95 **5.3 µs**, p99 **17.7 µs**, max **74.5 µs**; 2,000-action batch throughput ~**128.7k/s** with **264.7 B/action** allocated. In practice, system input timing and hook ordering—not raw dispatch µs—are the user-visible risk; `Task.Run` continuations can be delayed by thread-pool contention/GC.
   - Concurrency/order: two quick bound presses can complete out of order; per-action `SendInput` batches are atomic at the OS call level, but sequences (multi-click/rapid-click) interleave with other actions and key presses. A native engine should define explicit serialization/queue semantics while preserving V9-visible behavior.

3. **Timer resolution and `Task.Delay` (largest behavioral performance defect)**
   - Host timer query (`NtQueryTimerResolution`, read-only): returned `min = 15.625 ms`, `max = 0.5 ms`, `current = 0.9973 ms`. Observed `Task.Delay` p50: 1/4/8/15 ms requests → **15.79–15.93 ms**; 16 ms → **30.89 ms**; 35 ms → **46.84 ms**; 100 ms → **109.86 ms**.
   - Consequences in V9:
     - Multi-click spacing (`ClickDelayMs` 1–200) below ~15 ms cannot distinguish values; 15 ms spacing yields ~15.9 ms p50 gaps, default 15 ms behaves near one tick.
     - Rapid Click (Hold) default `FireDelayMs = 16` gives about one click per ~31 ms (~32 clicks/s), not ~62.5 clicks/s; values 1–15 ms all cluster around ~15.8 ms (~63 clicks/s max) rather than the nominal rate.
     - Requests of 35/100 ms overshoot by ~11–12 ms p50 (one tick/rounding overhead), and p95 tails can double (15 ms request p95 29.85 ms).
   - A native engine using a waitable timer/high-resolution timer or precise scheduling loop (with documented Windows 10 1809+ compatibility) can substantially improve consistency; alternatively C# could request higher timer resolution or use a dedicated timing thread, but native offers cleaner scheduling without global timer-resolution side effects. Exact improvement must be measured in M2 after toolchain availability.

4. **Synchronous persistence on the UI thread**
   - Every binding/action/profile/delay change calls `IniConfigurationStore.Save` synchronously from the UI event path (and `UpdateConfiguration` copies the config immediately after). Measured INI save p50 **2.22 ms**, p95 **4.69 ms**, p99 **5.99 ms**, max **16.39 ms**; `UpdateConfiguration` p50 **8.6 µs**, p99 **27.6 µs** plus occasional GC pause max 2.04 ms.
   - Not a latency issue for input remapping (only on user edits) but can produce visible jank when dragging sliders/rapidly switching profiles; sliders write on each value change. V9 behavior/save ordering must be preserved; M2 can consider debounced/queued save if compatibility tests accept, or leave as-is since it is outside input hot path.

5. **Startup and memory**
   - WinUI 3 + Windows App SDK 1.8 self-contained startup dominates: warm ready p50 **1.49 s** / window handle p50 **1.14 s**; cold first run **4.61 s** ready / **3.77 s** handle. Startup working set ~**137 MB**, private ~**59 MB**, ~32 threads. After visiting all pages and returning, working set rose to ~**156 MB**, private ~**73 MB** (page/control creation/caching).
   - Idle CPU is low: visible p50 0.93% of one core on run 1; runs ranged 0–1.87% over 5 s (ticks). Hidden-to-tray idle after navigation measured 1.25% of one core over 5 s. Computer-wide system load from the installed V9 and host background activity was present; process CPU is isolated per process.
   - These figures are baseline context, not target regressions; native input engine work should avoid increasing startup/memory (keep DLL small and lazy-start hook thread as today).

6. **Small/negligible paths**
   - `CameraFlickCalculator.CalculateDelta`: **9.34 ns/op** over 2,000,000 iterations (batch throughput; timestamp overhead p50 0 ns/p95 100 ns due Stopwatch granularity).
   - `Task.Run` empty dispatch p50 **0.60 µs** / p99 **2.2 µs** / max **154.3 µs**.
   - Hook start p50 **0.377 ms** (p99 8.26 ms), stop p50 **0.129 ms** (p99 5.13 ms), 20 cycles; hook idle process with hooks active over 5 s used **0.015625 s CPU (0.31% of one core)**, working set ~37 MB/private ~12.4 MB in the console benchmark process. These lifecycle numbers are for a minimal console process, not the WinUI app.

---

## 7. Reproducible Benchmark Methodology

All results were produced on the unmodified V9 source (base `3b8d6d1`) with Release builds. Harness and artifacts live in `benchmarks/` and are documented in `benchmarks/README.md`.

### 7.1 Isolated C# component microbenchmarks

- **Project:** `benchmarks/CRUNE.Benchmarks/CRUNE.Benchmarks.csproj` (`net10.0-windows10.0.19041.0`, Release, references `CRUNE.Core`).
- **Source:** `benchmarks/CRUNE.Benchmarks/Program.cs`; results: `benchmarks/results/microbenchmarks-csharp.json`.
- **Command:**
  ```powershell
  dotnet build .\benchmarks\CRUNE.Benchmarks\CRUNE.Benchmarks.csproj --configuration Release
  .\benchmarks\CRUNE.Benchmarks\bin\Release\net10.0-windows10.0.19041.0\CRUNE.Benchmarks.exe .\benchmarks\results\microbenchmarks-csharp.json
  ```
- **What it measures:**
  - `Stopwatch` timestamp overhead; 2M-iteration camera-flick batch throughput.
  - `UpdateConfiguration` per-call latency (200 warmup, 5,000 samples) and allocation via `GC.GetAllocatedBytesForCurrentThread` (2,000 calls).
  - Direct private hook callback calls (2,000 warmup, 100,000 samples each) with a zeroed `MouseHookData`/`KeyboardHookData` buffer and an unbound default config; mouse-move, unbound mouse-down, keyboard-down, and injected-mouse fast path. No OS hooks are installed for these callback timings.
  - Config/UI store load/save on temporary files in an isolated temp directory (never real user paths), plus config load allocation.
  - Empty `Task.Run` dispatch-to-completion timestamps (50 warmup, 1,000 samples).
  - `QueueAction` dispatch-to-`InputSent` latency using `BindAction.Disabled` (does not call `SendInput`; 50 warmup, 1,000 samples), and 2,000-action batch throughput/allocation.
  - `Task.Delay` requested 1, 4, 8, 15, 16, 35, 100 ms (5 warmups, 80 samples each) measuring actual `Stopwatch` elapsed.
  - Hook thread start/stop latency over 20 cycles (briefly installs normal low-level hooks; no input sent) and hook-idle process CPU/memory over a 5 s window with hooks active.
- **Not measured:** actual OS hook round-trip latency, real `SendInput` injection (no physical/synthetic input), UI thread effects, or GC generation counts.

### 7.2 Application-level baseline

- **Script:** `benchmarks/run-app-baseline.ps1`; results: `benchmarks/results/app-baseline-csharp.json`.
- **Command:**
  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File .\benchmarks\run-app-baseline.ps1
  ```
- **Method:** copies `CRUNE.App`/`CRUNE.Core` source to a temp directory (excluding `bin/obj`), changes only:
  - `Program.cs`: mutex string `CRUNEV8SingleInstanceMutex` → `CRUNEV10M1BaselineMutex`,
  - `BindConfig.cs` / `UiSettingsStore.cs`: default user-data paths read temp `CRUNE_BENCH_DATA_DIR`.
  Builds that temporary copy in Release (0 warnings/0 errors), runs 7 startup/memory/idle iterations with fresh temp data (no `profiles.ini`/`ui-settings.json`), measures:
  - process-start → `MainWindowHandle` available (`windowHandleMs`) and → UIAutomation finds Overview text `Current workspace` (`overviewReadyMs`),
  - working set / private bytes at ready and after 1.5 s settle + 5 s visible idle CPU/thread/handle sample,
  - navigation latency across all five pages for 3 cycles after one warmup cycle (`Select()` to target page text visible via UIA),
  - memory after all-page navigation, then `WM_CLOSE` close-to-tray, verify window hidden, measure 5 s hidden idle CPU.
  Temporary build/data directory is removed at the end; real user-data hashes are printed for verification.
- **Caveats:** UIA observation adds overhead to startup/navigation timings; the app was run on a 2-core/4-thread laptop alongside the live installed V9 and normal background load; cold first run includes cold file cache; sample sizes are small (7 startups, 3 navigation cycles/page, 5 s idle windows). No EventPipe allocation/GC counters were available (`dotnet-counters`/`dotnet-trace` not installed).

---

## 8. Measured Baseline Results

### 8.1 Application-level (`app-baseline-csharp.json`, 2026-12-30T01:24Z)

**Startup**

| Metric | Result |
| --- | --- |
| Cold first run (run 1) | handle **3,766.4 ms**, Overview ready **4,606.9 ms**, WS **138.1 MB**, private **57.6 MB** |
| Warm runs (runs 2–7, n=6) handle | min 1,122.9 ms; p50 **1,144.9 ms**; p95 1,309.5 ms; max 1,309.5 ms; mean 1,208.3 ms |
| Warm runs Overview ready | min 1,400.1 ms; p50 **1,491.6 ms**; p95 1,690.7 ms; max 1,690.7 ms; mean 1,528.5 ms |
| All runs (n=7) Overview ready | p50 1,541.4 ms; p95 4,606.9 ms; mean 1,968.3 ms |
| Warm working set at ready | p50 **136.8 MB** (min 136.4, max 137.6) |
| Warm private bytes at ready | p50 **58.9 MB** (min 57.1, max 61.1) |

**Visible and hidden idle (5 s samples)**

| Sample | WS / Private | Threads / Handles | CPU |
| --- | --- | --- | --- |
| Visible idle, run 1 (first run) | 138.1 MB / 57.5 MB | 32 / 941 | 0.046875 s / 5.03 s = **0.93% of one core** |
| Visible idle, all runs (7) | 136.3–137.5 MB / 56.9–61.0 MB | 31–33 / 941–950 | **0–1.87% of one core** (0–3 ticks over ~5 s) |
| Memory after warm-up + 3 nav cycles (run 1) | **156.4 MB / 73.0 MB** | 32 / 925 | 6.36 s cumulative CPU since process start |
| Hidden idle after close-to-tray (run 1) | **156.2 MB / 73.5 MB** | 32 / 925 | 0.0625 s / 5.00 s = **1.25% of one core** |

The working-set/private increase from ~137/59 MB to ~156/73 MB occurs during the page warm-up/navigation pass and persists while hidden; it reflects page/control caching and WinUI resources. CPU sample counts are quantized by ~15.6 ms process-time ticks, so short samples are coarse.

**Navigation latency (UIA `Select()` → target page text visible; 3 cycles each, includes UIA overhead)**

| Page | Samples (ms) | min | p50 | p95 / max | mean |
| --- | --- | --- | --- | --- | --- |
| Mouse | 110.6, 169.7, 173.2 | 110.6 | **169.7** | 173.2 | 151.1 |
| Keyboard | 59.4, 98.3, 52.4 | 52.4 | **59.4** | 98.3 | 70.1 |
| Profiles | 140.9, 140.3, 136.7 | 136.7 | **140.3** | 140.9 | 139.3 |
| Settings (`SpeedPage`) | 87.7, 74.6, 91.9 | 74.6 | **87.7** | 91.9 | 84.7 |
| Overview | 125.1, 130.1, 166.0 | 125.1 | **130.1** | 166.0 | 140.4 |

### 8.2 Isolated component microbenchmarks (`microbenchmarks-csharp.json`, 2026-12-30T01:21Z)

Run on .NET 10.0.16, x64, 4 logical CPUs, `Stopwatch.Frequency = 10,000,000`. `NtQueryTimerResolution` returned min 15.625 ms / max 0.5 ms / current 0.9973 ms. Percentile columns are nearest-rank; values in ns unless noted.

| Benchmark | n | p50 | p95 | p99 | max | mean | Notes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Timestamp pair overhead | 20,000 | 0 ns | 100 ns | 100 ns | 2,000 ns | 25.7 ns | Stopwatch granularity |
| `CameraFlickCalculator.CalculateDelta` | 2,000,000 | — | — | — | — | **9.34 ns/op** | batch throughput, checksum -100,000,000 |
| `InputRemappingService.UpdateConfiguration` | 5,000 | 8.6 µs | 16.1 µs | 27.6 µs | 2,039 µs | 11.59 µs | **4,296 B/op** allocated (2,000-call allocation run) |
| Hook mouse-move callback (direct) | 100,000 | 300 ns | 400 ns | 900 ns | 449,400 ns | 288.6 ns | **48.0 B/event** |
| Hook unbound mouse-button callback (direct) | 100,000 | 400 ns | 800 ns | 1,700 ns | 163,300 ns | 558.2 ns | **120.1 B/event** |
| Hook unbound keyboard callback (direct) | 100,000 | 400 ns | 600 ns | 1,700 ns | 180,100 ns | 456.7 ns | **80.0 B/event** |
| Hook injected-mouse fast path (direct) | 100,000 | 200 ns | 300 ns | 800 ns | 1,022,200 ns | 226.7 ns | MagicExtraInfo skip |
| INI config load | 2,000 | 327.7 µs | 583.7 µs | 1,152.5 µs | 4,893.5 µs | 353.1 µs | **15,579 B/op** (500-call alloc run) |
| INI config save | 300 | 2.224 ms | 4.694 ms | 5.991 ms | 16.389 ms | 2.594 ms | atomic temp + move |
| UI settings load | 2,000 | 295.8 µs | 506.3 µs | 1,185.4 µs | 6,140.9 µs | 334.3 µs | JSON |
| UI settings save | 200 | 1.982 ms | 4.247 ms | 6.802 ms | 9.426 ms | 2.367 ms | atomic temp + move |
| `Task.Run` empty dispatch | 1,000 | 0.60 µs | 0.70 µs | 2.20 µs | 154.3 µs | 0.745 µs | start → body executes |
| `QueueAction(Disabled)` dispatch | 1,000 | 2.3 µs | 5.3 µs | 17.7 µs | 74.5 µs | 2.95 µs | start → `InputSent`; no injection |
| 2,000-action `QueueAction(Disabled)` batch | 2,000 | — | — | — | — | — | **15.55 ms total, 128,658 actions/s, 264.7 B/action** |
| Hook start latency | 20 | 0.377 ms | 0.499 ms | 8.258 ms | 8.258 ms | 0.778 ms | install hooks on dedicated thread |
| Hook stop latency | 20 | 0.129 ms | 0.420 ms | 5.125 ms | 5.125 ms | 0.379 ms | post quit + unhook |
| Console process hook-idle | 5.009 s | — | — | — | — | — | WS 37.0 MB, private 12.4 MB, 14 threads, **0.312% of one core** (0.015625 s CPU) |

**`Task.Delay` actual elapsed time (ms, 80 samples per request):**

| Requested | min | p50 | p95 | p99 | max | mean | Effective behavior |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| 1 ms | 14.17 | **15.91** | 16.80 | 17.94 | 17.94 | 15.79 | ~1 timer tick (~15.6 ms) |
| 4 ms | 14.35 | **15.93** | 16.14 | 16.62 | 16.62 | 15.79 | same tick bucket |
| 8 ms | 14.75 | **15.85** | 16.14 | 16.33 | 16.33 | 15.67 | same tick bucket |
| 15 ms | 14.76 | **15.94** | 29.85 | 30.27 | 30.27 | 16.85 | mostly 1 tick, p95 jumps to 2 |
| 16 ms | 15.98 | **30.89** | 31.40 | 31.81 | 31.81 | 28.15 | rounds up to 2 ticks |
| 35 ms | 45.61 | **46.84** | 47.94 | 48.32 | 48.32 | 46.87 | ~3 ticks + overhead |
| 100 ms | 104.65 | **109.86** | 111.84 | 119.35 | 119.35 | 109.91 | ~7 ticks + overhead |

**Baseline interpretation:** the measured input path is already low-latency for simple events, but its **allocation rate**, **per-action task creation**, and **timer granularity** are the concrete, reproducible weaknesses to address. Rust is justified primarily by deterministic native scheduling/no-GC hot path, not by rewriting storage or UI.

---

## 9. Rust Feasibility and C# / Rust / C++ Comparison

### 9.1 Local feasibility status

- **Rust toolchain absent:** cannot compile a crate, run `cargo test`/`cargo bench`, generate a DLL, or verify FFI layout/packaging locally.
- **Native linker/VS build tools absent:** even if Rust were installed, `x86_64-pc-windows-msvc` linking needs MSVC Build Tools/linker (or a configured alternative target); only a Windows SDK `10.0.18362.0` directory exists and its `link.exe` is not on PATH. The app’s NuGet-pinned SDK build tools are for .NET/Windows app packaging, not a general C++/Rust native toolchain.
- **Conclusion:** Rust is technically feasible and strategically suitable for the input engine, but **M2 must begin by provisioning and verifying the toolchain** (documented, reproducible install/CI, pinned versions) before any production Rust code is merged. No Rust performance numbers can honestly be produced in M1.

### 9.2 Language/platform comparison

| Dimension | C# / .NET 10 (current) | Rust (proposed native engine) | C++ (alternative) |
| --- | --- | --- | --- |
| Runtime / memory | GC-managed; per-event boxing/marshaling/string allocations measured in hook path; predictable enough at low rates but GC pauses contribute to tail jitter | No GC; `Copy` structs/`Box`/`Arc`, explicit ownership; allocation-free hot loop possible | No GC; manual ownership; footgun-heavy lifetimes/concurrency |
| Windows API integration | P/Invoke works but marshaling (`PtrToStructure`, delegates, arrays) and exceptions cross managed boundary; startup/UI stack already WinUI/C# | `windows`/`windows-sys` crates (`SendInput`, `SetWindowsHookExW`, `GetMessageW`, timers, `SystemParametersInfo` if needed); clean `extern "system"` callbacks | Direct Win32 headers/libs, mature ecosystem; verbose and manual |
| ABI / FFI | Existing `NativeInput` is internal; no stable native contract yet | Export C ABI (`extern "C"`, `#[repr(C)]`, `cdylib`); Rust ABI must never cross boundary; opaque handles + versioned structs/size fields; blittable layouts | C ABI also possible; name mangling/ABI care needed; C++ exceptions must not cross boundary |
| Threading | Dedicated hook thread + thread-pool `Task.Run` per action + `Task.Delay` | Engine owns dedicated hook thread/message loop and one scheduler/timer implementation (single-owner state or explicit fine-grained state); bounded worker(s) if needed; no per-action OS thread/task churn | Same possible; manual synchronization/ownership risks |
| Timing precision | `Task.Delay` subject to ~15.6 ms tick behavior measured; could optimize in C# via waitable/high-res timer or dedicated thread, but not yet done | Can use waitable timer (`CreateWaitableTimerExW` with high-resolution flag where supported) / timer queue / precise scheduling loop; must verify Windows 10 1809 (build 17763) support and behavior | Same Win32 timer options |
| Data overhead | Every config/persistence object is managed; snapshot copy 4.3 KB on user edits; per-event allocations 48–120 B | Compact immutable engine snapshot DTO (~hundreds of bytes); events/results batched or blittable; no per-event managed allocations | Same possible; layout control manual |
| Error handling | .NET exceptions; must catch at hook boundary to disable remap and report | `Result`/status codes at ABI; `catch_unwind` at FFI boundary so panic never unwinds into C#; error callback/buffer; no native exception across FFI | Error codes/exceptions internally; must forbid exceptions crossing C ABI |
| Build / packaging | .NET 10 SDK on machine; self-contained x64 app folder; zero warnings/errors | Needs `rustup`/Rust MSVC toolchain + MSVC Build Tools/Windows SDK; `cargo build --release`; ship `crune_input.dll` in output folder; prefer static CRT (`+crt-static`) and deterministic `Cargo.lock`/`rust-toolchain.toml`; integrate MSBuild copy step; code-signing/AV review may be needed | Needs VS Build Tools/CMake/MSVC (currently absent); same DLL packaging; more build plumbing |
| Safety / maintainability | Very safe memory model; familiar to current codebase; UI integration simple | Memory-safe by default (unsafe confined to Win32 FFI boundary); concise concurrency; good tooling (`clippy`, `cargo test/bench`); new language/toolchain for maintainer | High performance but memory/lifetime safety burden; smaller benefit over Rust; no existing C++ code to reuse |
| Testing | Existing 27 xUnit + UIA scripts; can mock/inject clock/backend if refactored | `cargo test` for scheduler/state machine with mock clock/injector; FFI layout/smoke tests from C#; cross-language golden vectors for flick math; differential benchmarks | Same but tooling absent; higher risk |

### 9.3 Feasibility verdict

- **Technically feasible:** the V9 input engine is self-contained in one Core file with a tiny public surface (`InputRemappingService`), clear native APIs, and no WinUI dependency. A Rust `cdylib` can own hooks, scheduling, and `SendInput` without touching `profiles.ini`, `ui-settings.json`, XAML, or window/tray code.
- **Biggest feasibility risks:** toolchain availability/setup, FFI lifetime/threading correctness, exact behavioral parity for hold/rapid-click/cancel semantics, timer API behavior on Windows 10 1809+, DLL packaging/static CRT, and avoiding unintended input suppression when the app window is focused or when injected events loop back.
- **Not recommended:** porting the UI/XAML, configuration stores, `ActionCatalog`, or `WindowController` to Rust/C++; rewriting the entire app in Rust (WinUI 3 is C#/C++/XAML-centric and Rust UI bindings would add risk with negligible performance benefit); porting the legacy root `Program.cs`; rushing to C++ because it is faster—Rust gives comparable native capability with better safety and no existing C++ codebase to reuse.

---

## 10. Recommended V10 Target Architecture and Migration Plan

### 10.1 Target split

```text
CRUNE.App (C# / WinUI 3 — unchanged frontend)
  Pages / Controls / XAML / Themes / ViewModels / ThemeService / WindowController
        │  depends on Core contracts + application services
        ▼
CRUNE.Core (C#)
  BindConfig / ActionCatalog / MouseProfile / BindAction (UI-facing contract)
  IniConfigurationStore (V7-compatible profiles.ini, unchanged)
  UiSettingsStore (ui-settings.json, unchanged)
  WindowsSystemSettings (SystemParametersInfo, unchanged initially)
  CameraFlickCalculator (kept as C# golden reference/test helper)
  IInputEngine + InputEngineConfiguration snapshot DTO + InputEngineEvent (new abstraction)
  ┌─────────────────────────────────────────────────────────────┐
  │ C# adapter: CSharpInputEngine (existing V9 logic, fallback) │
  │ Rust adapter: NativeInputEngine (P/Invoke into crune_input) │
  └─────────────────────────────────────────────────────────────┘
        │  narrow, versioned C ABI (only config updates + lifecycle + events)
        ▼
crune_input.dll (Rust cdylib, x86_64-pc-windows-msvc)
  Hook thread (WH_MOUSE_LL/WH_KEYBOARD_LL + message loop)
  Event filter (injected marker, F8/F9, foreground-window pass-through)
  Snapshot config (compact numeric DTO)
  Action scheduler/timers (multi-click, Rapid Click Hold, cancellation)
  SendInput wrappers (mouse/key/combo/flick), held-input state
  Status/error callback/event queue (no UI types, no file I/O)
```

**Clear boundary rules:**

- Frontend never sees Rust types/ABI; it consumes `IInputEngine`/DTOs in `CRUNE.Core`. `BindAction` numeric values and input semantics remain identical to V9 so `profiles.ini` and tests stay compatible.
- Keep file I/O and validation in C# (`IniConfigurationStore`, `UiSettingsStore`); only pass the already-validated snapshot to the engine. This avoids duplicating config parsing and protects compatibility.
- Keep `WindowController`, hotkeys F8/F9 registration, tray, and WinUI window lifecycle in C# initially; engine still ignores F8/F9 in the keyboard hook as V9 does, and continues foreground-window pass-through using the app HWND passed through `SetApplicationWindow`.
- Do not move `ActionCatalog` UI metadata/strings; engine receives numeric action IDs + parameters (clickDelay, fireDelay, flickAngle, flickDirection, countsPer360, enabled, profile bindings).

### 10.2 Proposed ABI/interaction contract (for M2)

- **Exports** (names illustrative until implemented): `crune_engine_create`, `crune_engine_destroy`, `crune_engine_set_window`, `crune_engine_update_config` (pointer + byte length, `abi_version` + `struct_size`), `crune_engine_start`, `crune_engine_stop`, `crune_engine_poll_events` (or callback registration), `crune_engine_last_error`.
- **Data:** `#[repr(C)]` fixed-width structs with explicit size/version; arrays of button/key bindings with fixed counts/offsets or flat packed arrays; UTF-8 only for optional error/status text; no managed strings/enum objects across boundary. Copy snapshot on update; Rust owns active snapshot; C# can free/reuse its buffer after return.
- **Events/status:** batch/queue status (input sent result/error) instead of per-event UI callback; if a callback is used, it only enqueues to a thread-safe queue and C# drains/updates UI via `DispatcherQueue.TryEnqueue`, never blocking the hook thread on UI work. Coalesce status updates.
- **Ownership/lifetime:** C# owns engine handle via safe wrapper/dispose; stop/destroy are idempotent and join native threads with timeout; callbacks never retain pointers to caller memory after return; no Rust panics across FFI (`catch_unwind`).
- **Threading:** native engine owns hook message loop and action scheduler; `UpdateConfiguration`/start/stop callable from C# any thread, serialized internally; hook callback never does file I/O, logging to UI blocking, or managed callbacks; rapid-click/multi-click cancellation must preserve V9 semantics (release/pause/profile switch/change binding cancels holds; `DisableAfterHookFailure` disables and reports error).
- **Scheduling:** replace `Task.Run` per activation with bounded native scheduling/queue and precise waitable timers; preserve independent rapid-click holds per input ID and per-input cancellation; define action ordering explicitly (likely FIFO per engine or serialized action queue) and verify against V9 tests/behavior.
- **Packaging:** Rust `cdylib` Release build (`cargo build --release --target x86_64-pc-windows-msvc`) with `+crt-static`; output `crune_input.dll` copied beside `CRUNE.exe` (or in the self-contained output folder); add MSBuild target conditioned on a native build script/DLL presence; pin `rust-toolchain.toml` and commit `Cargo.lock`; ensure `dotnet build` of `CRUNE.App` remains reproducible in environments without Rust (e.g., checked-in build artifact? Better: CI builds native first; for local dev, explicit prerequisite/documentation and clear error if missing; decide policy in M2 without silently changing V9 output). Keep x64-only constraint for V10 M2.

### 10.3 Migration order (recommended, minimal-risk)

1. **M2 prerequisites (infrastructure/contract, no behavior change):**
   - Provide Rust toolchain + MSVC Build Tools/linker in dev/CI; record exact versions; verify `rustc`, `cargo`, native hello/cdylib link.
   - Define `IInputEngine`, `InputEngineConfiguration` snapshot DTO, and event/status model in `CRUNE.Core`; adapt existing `InputRemappingService` to implement it without behavior change (or add thin C# adapter). Add deterministic injection/clock hooks for tests where feasible.
   - Expand benchmarks to measure C# engine via interface (not reflection) and add native-skeleton FFI latency measurement (no input injection).
2. **M2/M3 Rust engine slice:**
   - Create Rust crate `native/crune_input` with config/ABI types, hook thread, filter logic, action executor, timer scheduler, held state/rapid-click cancellation; write unit tests with mock clock/injector and mock Win32 boundary.
   - Cross-language tests: action enum/numeric mapping, flick golden vectors, normalized config snapshot, FFI struct size/layout assertions, error paths, start/stop/unhook lifecycle, no allocations on steady event loop (inspect with native counters/tests).
3. **Controlled cutover:**
   - Ship `NativeInputEngine` behind `IInputEngine` (config flag/build switch initially for dev verification; default remains existing C# adapter until parity proven). Keep `CSharpInputEngine` as fallback/reference for at least one milestone.
   - Run existing unit tests, add parity/integration tests, run benchmark harness comparing C# vs Rust on same machine; validate no regression in startup/memory/CPU, hook callback allocations eliminated, timer interval accuracy dramatically improved, behavior of rapid click/multi-click/cancel/foreground pass-through unchanged.
4. **Default switch after evidence:**
   - Make Rust adapter default only after toolchain/CI build, parity tests, UIA/stability verification (with user-data backup/restore as existing scripts do), and benchmark improvement are recorded. Keep V9 release branch untouched; V10 work stays on `v10-development`.
5. **Later V10 work (not M1/M2):**
   - Consider resolution of remaining performance issues (async/debounced persistence if UI jank matters), optional Rust helper for other hot paths only if measured need, and future Macro Studio built on the stable engine/scheduler—separate milestone, not part of input engine migration.

### 10.4 What to keep in C# (explicit retain recommendation)

- All WinUI 3 presentation: `App`, `MainWindow`, pages, controls, `Theme.xaml`, services, view models.
- `BindConfig`/`ActionCatalog`/`MouseProfile`/`BindAction` public contracts; `IniConfigurationStore`, `UiSettingsStore` (V7/V8 compatibility and UI preference separation).
- `WindowsSystemSettings` and `WindowController`/`WindowInterop` initially; they are not the bottleneck and have heavy Win32/WinUI coupling/regression risk.
- Existing xUnit test project and verification scripts (add new tests/harnesses; do not delete V9 coverage).
- Legacy root files remain untouched historical material.

---

## 11. Risks, Testing Strategy, and Remaining Uncertainties

### Risks and mitigations

| Risk | Mitigation |
| --- | --- |
| No Rust/MSVC toolchain locally; build not reproducible yet | Make toolchain provisioning first M2 task; pin Rust/MSVC/Windows SDK/crate versions; add CI verification; don't merge unverified Rust code |
| FFI/struct layout mismatch or ABI drift | `#[repr(C)]` fixed-width types, version + size fields in config struct, compile-time/runtime size asserts, C# layout tests, ABI version check at `create` |
| Callback/lifecycle crash or hang on shutdown | `catch_unwind` at all exports; no unwind across FFI; stop via posted quit message; idempotent stop/dispose with join timeout; lifecycle/error tests |
| Behavior drift in hold/rapid-click/multi-click/cancel/foreground/app-focused logic | Differential tests against `CSharpInputEngine`; preserve `HeldInputState` semantics; golden action/catalog mapping; mock clock/injector tests; UIA/stability scripts once safe |
| Per-action scheduling change changes ordering/timing expectations | Define and test explicit ordering; benchmark before/after with percentiles; preserve independent hold cancellation and `InputSent` reporting semantics expected by VM |
| Timer API unsupported on Windows 10 1809 min target | Verify waitable high-resolution timer availability/fallback on build 17763; test on available Windows 10 19045; documented fallback scheduling path |
| DLL packaging/CRT/code-signing/AV false positives | Static CRT (`+crt-static`), self-contained x64 folder alongside `CRUNE.exe`, checksum/sign as needed, test on clean extraction folder like existing V9 release |
| Cold-path/GC residual in C# boundary | Keep boundary calls coarse (config updates only), no per-event managed callbacks/strings; benchmark interface-level allocations |
| Persistence/UI jank | Keep saves synchronous initially for compatibility; if optimizing later, queue/debounce carefully while preserving exact `profiles.ini` content/order and tests |
| Accidental impact on user’s stable V9/install/settings | Keep all V10 work on `v10-development`; never modify installed V9 or real user data; use isolated temp data in benchmarks; verify hashes/tag/refs after work |

### Testing strategy

- **Unit:** existing 27 xUnit tests must remain green; add tests for `IInputEngine` contract, snapshot DTO conversion, action ID parity, error/cancel semantics, and cross-language flick golden vectors.
- **Rust unit:** scheduler/rapid-click/multi-click timing with injectable mock clock; hook filter state machine with synthetic event structs; held state; ABI/struct layout tests; no real `SendInput` in tests.
- **Integration/FFI:** load built `crune_input.dll` from C# test, create/update/start/stop/dispose cycles, error-code paths, malformed config snapshot handling, version mismatch rejection; avoid injecting physical input; optionally injectable backend in Rust for deterministic end-to-end.
- **Benchmarks:** reuse/extend `benchmarks/` to compare C# adapter vs Rust adapter under identical machine conditions: hook callback p50/p95/p99 and allocations/event, action dispatch and batch throughput, `Task.Delay`-equivalent timer interval distribution (1–200 ms), startup hook latency, process WS/private/CPU, config update cost. Report separately from app-level UIA measures.
- **Application-level regression:** Release/Debug builds 0 warnings/errors; existing unit tests; UIA 78-check suite and 19-check stability audit (only when it is safe to stop/relaunch CRUNE; scripts already backup/restore real user data, but M1 deliberately avoided running them because installed V9 is live); verify close-to-tray/tray exit/F8/F9/profile/theme flows and no leftover processes/crash dumps.
- **Compatibility:** verify `profiles.ini` byte/semantic round-trip and `ui-settings.json` behavior unchanged; test missing/malformed config warnings; ensure V9 stable install and tag untouched.

### Remaining uncertainties

1. **Rust actual performance is unmeasured** locally (no toolchain). Expected gains (allocation-free hot path, consistent timer scheduling) are hypotheses until M2 benchmarks run.
2. **True OS hook round-trip and injection latency** are not measured; microbench calls callback code directly, and no physical/synthetic input was sent per M1 constraints. Real hook chain + `SendInput` latency and end-to-end input behavior remain unverified here.
3. **Timer behavior on target machines** varies with system timer state/other processes; `NtQueryTimerResolution` returned current ~0.997 ms while observed `Task.Delay` quantization was ~15.6 ms; exact behavior of waitable timers across Windows 10 1809–22H2 and user machines needs M2 validation.
4. **App baseline limitations:** measured from isolated temporary build (mutex/data-path variables only) while installed V9 was running; small samples (7 startups, 3 nav cycles/page, 5 s idle); UIA overhead included; no EventPipe GC/allocation/generation counters; cold run includes file-cache effects; memory figures include WinUI/WinAppSDK baseline, not just CRUNE logic.
5. **Existing verification suites not rerun in M1** (UIA 78 checks / stability 19 checks); V9 documentation records them passed before release. They should be run during M2 after any behavior change, with user-data backup/restore and no live installed-app conflict.
6. **C# improvements without Rust** (e.g., removing per-event allocations via blittable `LibraryImport`/`unsafe` P/Invoke, higher-resolution waitable timers, async persistence) were not attempted in M1; they could be an alternative or parallel fallback if Rust toolchain provisioning is delayed, but would require measurements before claiming parity.
7. **Packaging/CRT/signing policy** for a native DLL in the unpackaged self-contained V9/V10 folder is not yet validated; must be tested on clean folder extraction, with Windows 10 1809 min target and x64-only constraint.
8. **Rapid-click/multi-click timing semantics** on real targets (games/apps) were not physically tested; desired interval accuracy and ordering semantics should be confirmed with the user before changing default timing behavior in M2.

---

## 12. Files Created/Modified, Tests, and Benchmarks

### Files created in M1 (no production C# source modified)

| File | Purpose |
| --- | --- |
| `Documentation/V10_M1_ARCHITECTURE_AUDIT.md` | This M1 audit report |
| `Documentation/V10_PROGRESS.md` | V10 progress record with M1 status/findings |
| `benchmarks/CRUNE.Benchmarks/CRUNE.Benchmarks.csproj` | Isolated Release microbenchmark project referencing `CRUNE.Core` |
| `benchmarks/CRUNE.Benchmarks/Program.cs` | Microbenchmark harness (callback hot path, config stores, dispatch, timers, hooks, allocations) |
| `benchmarks/run-app-baseline.ps1` | Reproducible app-level startup/idle/navigation/tray benchmark using isolated temporary build |
| `benchmarks/results/microbenchmarks-csharp.json` | Measured microbenchmark results (2026-12-30T01:21:13Z) |
| `benchmarks/results/app-baseline-csharp.json` | Measured app-level results (2026-12-30T01:24:29Z) |
| `benchmarks/README.md` | Reproduce/safety/interpretation notes |

No existing tracked file was modified in M1. No V9 installation, shortcut, branch/tag, or user-data file was modified.

### Verification/benchmark commands executed

- `dotnet build benchmarks\CRUNE.Benchmarks\CRUNE.Benchmarks.csproj --configuration Release` → **succeeded, 0 warnings, 0 errors**.
- `benchmarks\CRUNE.Benchmarks\bin\Release\net10.0-windows10.0.19041.0\CRUNE.Benchmarks.exe benchmarks\results\microbenchmarks-csharp.json` → completed, JSON written (Section 8.2).
- `powershell -NoProfile -ExecutionPolicy Bypass -File benchmarks\run-app-baseline.ps1` → temporary isolated Release build **0 warnings, 0 errors**, 7 startup runs + nav/tray measurements completed (Section 8.1).
- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore` → **27 passed, 0 failed, 0 skipped** (Duration ~455 ms).
- Post-measurement checks: `git status` shows only new `benchmarks/` and `Documentation/` files; installed V9 `CRUNE.exe` still running (PID omitted), shortcut targets unchanged; user-data SHA-256 hashes unchanged from pre-M1 (values omitted).

### What was intentionally not run

- V9 UIA/stability scripts (`m4-runtime-verify.ps1`, `m5-stability-audit.ps1`) — would stop/relaunch CRUNE and modify/restore real user data while installed V9 is live; not appropriate for M1 and not needed to establish source audit.
- Any physical/synthetic input injection or OS pointer/scroll/timer setting changes.
- Any Rust/C++ compilation or benchmark (toolchain absent).

---

## 13. M1 Completeness and Handoff

### M1 completion checklist

| M1 requirement | Status |
| --- | --- |
| Repository/branch/release integrity verified before work | **Done** — clean tree at official V9 commit; local `v10-development` created; V9 refs/tag/install untouched |
| Source-code architecture audit (not docs-only) | **Done** — all `CRUNE.App`/`CRUNE.Core`/`CRUNE.Tests` sources and relevant scripts inspected; dependency map and component inventory produced |
| Clear dependency map and component inventory with behavior/location/dependents/perf sensitivity/migration benefit/C# retention recommendation | **Done** — Sections 4–5 |
| Reproducible measured performance baseline with CPU, memory, startup, input-processing/microbench, scheduling consistency, macro/thread overhead, allocations/GC, bottlenecks, p50/p95/p99 | **Done** — Sections 7–8, JSON artifacts + harness committed; no fabricated numbers; physical input avoided |
| Separate application benchmarks from isolated microbenchmarks | **Done** — two independent harnesses and result files |
| Rust toolchain/environment inspection | **Done** — Rust/MSVC absent; documented in Section 3 |
| C# vs Rust vs C++ comparison covering ABI, ownership, threading, data overhead, errors, build/packaging, migration order, risks, testing | **Done** — Sections 9–11 |
| Recommended architecture/migration split and M2 plan | **Done** — Section 10 |
| M1 deliverable docs created/updated | **Done** — this report and `Documentation/V10_PROGRESS.md` |
| No Rust production implementation, no C# rewrites, no Macro Studio, no V9 install/settings changes | **Done** — verified |
| M1 mark complete only after actual audit/measurements | **Done** — audit and C# measurements actually performed; Rust build limitation disclosed |

### M1 verdict

**M1 is complete.** The audit and baseline provide a measured, reproducible V9 reference and a concrete, low-risk architecture plan: keep WinUI/C# as the product shell and data/config layer; isolate the input engine behind a narrow C# abstraction; introduce a Rust native input engine in M2 after provisioning and verifying the missing Rust/MSVC toolchain; prove parity and performance before making it default. The next milestone should not start by rewriting C# stores/UI or by implementing Macro Studio.

### Immediate next steps (M2 entry)

1. Provision and verify Rust toolchain + MSVC linker/Windows SDK build tools on the development machine or CI; record exact versions.
2. Add the `IInputEngine` abstraction/snapshot DTO and adapt the existing C# engine to it without behavior change.
3. Create the Rust `crune_input` crate/FFI skeleton and deterministic mock-clock/mock-injector tests; build and benchmark the callback/scheduling paths against the M1 C# baseline on the same machine.
4. Add parity tests for action mapping, flick math, rapid-click/multi-click/cancel/foreground rules, and ABI layout; run existing 27 unit tests plus new tests and the benchmark harness.
5. Only after Rust parity/performance evidence: make native engine default, then run UIA/stability verification with safe user-data backup/restore and confirm the stable V9 install remains untouched.
