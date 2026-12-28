# CRUNE V8 Migration Plan

## Protected starting point

- Source: `v8-winui-migration`, created from the verified `backup/v7-before-v8` commit `31ad22c969065881f0c5c8f7ac2f1cfc8ad5a288`.
- The remote backup branch was verified to have the same commit as the local V7 checkout before V8 work began.
- The original V7 folder, its built executable and local shortcuts are untouched.
- A separate, hash-verified V7 copy, including `%APPDATA%\CRUNE\profiles.ini`, is stored outside the repository on the development machine.
- The provided design references are dark charcoal control dashboards with rounded layered surfaces, restrained lime and orange accents, and compact, legible typography. V8 will apply that direction to an input utility, not reproduce analytics charts or unrelated dashboard widgets.

## Existing V7 architecture

V7 is a single C# 5 / .NET Framework WinForms executable in `Program.cs`, compiled by `build.ps1` against `System.Windows.Forms` and `System.Drawing`. `MainForm` owns the settings, hook handles, callbacks, UI, animation timer, tray icon, hotkeys, single-instance behavior, and action dispatch. `NativeMethods` contains direct `user32.dll`, `kernel32.dll`, `winmm.dll`, and DWM P/Invoke declarations.

The persistent file is `%APPDATA%\CRUNE\profiles.ini`. `BindConfig` holds the global enable flag, four fixed profiles, the active profile index, and camera-flick angle/direction/counts. Each `MouseProfile` holds five mouse mappings, arbitrary virtual-key mappings, and multi-click/rapid-click delays. The loader tolerates malformed lines but also suppresses all file errors; the writer rewrites the INI directly.

Low-level mouse and keyboard hooks are installed by the UI thread. Mouse and keyboard callbacks suppress a configured physical input and queue synthetic input to the thread pool. Synthetic input has a CRUNE extra-info marker to avoid re-entry. `FireHold` uses one shared flag and worker for all inputs. Mouse and key bindings share the action catalog, including clicks, multi-clicks, shortcuts, media keys, applications, disabled input, and separately directed left/right camera flicks. Camera movement is a single relative mouse move computed from angle and counts per 360 degrees. Windows pointer speed, scroll lines, and acceleration use `SystemParametersInfo`.

`MainForm` implements five tabs, an in-window action picker, keyboard capture/search/removal, four selectable/resettable profiles, status/timing sliders, and a painted WinForms dark-glass interface. Its `NotifyIcon` keeps hooks active when the window is hidden. F8 toggles the hooks; F9 toggles the window. A named mutex and registered window message implement single-instance restore. Exit unregisters hotkeys and hooks and disposes the tray icon. The V7 window also requests a 1 ms timer period while visible.

The current V7 UI offers four fixed profiles; it has no profile create/delete/rename UI or actual device enumeration. The Kreo action launches a hard-coded optional companion executable. Those limitations must not be disguised as implemented features in V8.

## Target architecture

- `CRUNE.Core`: UI-independent action/profile models, validation and `.ini` compatibility, action execution, native input abstractions, low-level hook coordination, hotkey and Windows pointer-setting services.
- `CRUNE.App`: modern .NET WinUI 3 / XAML shell, navigation pages for mouse bindings, keyboard/macros, camera flick, speed/scroll, and profiles/device; reusable styles and controls; view models and Windows tray/window integration.
- `CRUNE.Tests`: automated tests for action metadata, angle/count calculations and INI parsing/round-trip compatibility, with no real global input injection in unit tests.
- `Documentation`: build/test and manual hardware/integration test guidance.

The UI depends on Core through view models and service interfaces. Core does not reference WinForms, WPF, XAML, or the Windows App SDK. Use the existing `.ico` as the window/app icon where supported; preserve the original asset.

## Feature disposition

| V7 feature | V8 treatment |
| --- | --- |
| Left/right/middle/XButton1/XButton2 remapping | Reuse the `WH_MOUSE_LL`/`SendInput` mechanism behind Core services; expose one editable card per button. |
| Keyboard hook and custom virtual-key bindings | Reuse native hook behavior and saved virtual-key IDs; implement capture, search, choose, remove, and reserved F8/F9 behavior in WinUI. |
| Default/disabled, click, navigation, shortcuts, media keys, Calculator, browser | Preserve the action enum and dispatch semantics; keep injected input marked to prevent hook recursion. |
| Double/triple/quad click and per-profile delays | Preserve action counts and delay settings; keep hook callbacks short and execute delayed work away from the hook callback. |
| Hold-to-rapid-click and release cancellation | Preserve press/release behavior and configured interval. Replace the shared worker flag with per-input cancellation so independent held bindings cannot cancel or prolong one another. |
| Left/right camera flick, angle, counts per 360 | Preserve both explicit directions, legacy `CameraFlick` default-direction binding, bounds, and 30-degree snapping; cover the pure calculation with tests. |
| Mouse speed, scroll lines, pointer acceleration | Preserve the documented Windows system parameters, current values, bounds and immediate system update; provide an explicit reset-to-Windows-default where the API's default is known. |
| Four profiles and settings persistence | Preserve four profile indices, names, mappings and macro delays in the existing INI format and continue using `%APPDATA%\CRUNE\profiles.ini`. An empty slot can be created and a used slot can be removed with confirmation; the fixed four-slot format stays readable by V7. |
| Tray, F8/F9, close-to-tray, single instance | Reimplement using Win32 interop plus the WinUI app dispatcher/window handle; explicitly unregister/dispose resources on Exit. Validate in a running desktop session. |
| Painted WinForms UI and custom animation loop | Replace with responsive XAML layout, WinUI controls, a compact expandable sidebar, active navigation, lime primary / orange secondary accents, layered charcoal cards, reduced-motion-aware transitions, and no analytics decoration. |
| Optional Kreo companion launch | Keep optional, report a missing installation, and avoid assuming that device APIs are available. |

## Compatibility and reliability risks

- WinUI 3 needs Windows App SDK build targets and packages in addition to the .NET SDK; unpackaged startup, runtime deployment, and the XAML compiler must be verified on this Windows 10 installation.
- Global low-level hooks require a live message pump and rooted native callbacks. Install/uninstall and dispatcher affinity must be explicit. Hook callbacks must not block on I/O, UI dispatch, waits, or multi-click delays.
- `SendInput` may be blocked by UIPI, ignored by applications using raw input, or behave differently under elevation. A successful build is not evidence of end-to-end game input.
- F8/F9 registration can fail if another application owns the hotkey. Report the Win32 error and clean up any successfully registered hotkey.
- Single-instance restore and tray notification APIs depend on native HWND lifecycle and Windows shell state. Test while visible, hidden, paused, reactivated, and exiting.
- Mouse-speed and acceleration changes are global Windows settings, not per-CRUNE settings; failures and reset behavior must be clear.
- The V7 INI loader currently swallows parse/I/O exceptions. V8 must retain a usable default config while surfacing a clear diagnostic when persisted settings cannot be read or saved.
- Existing V7 shortcuts are machine-specific and must not be repointed or treated as V8 launchers. V7 and V8 need distinct app identity and single-instance identifiers.
- WinUI 3 targets Windows 10 1809 or later; actual package/runtime requirements depend on the selected Windows App SDK deployment mode.

## Test and delivery plan

1. Unit-test INI parsing/round-trip (including legacy `CameraFlick` and keyboard virtual-key entries), validation and flick distance/direction calculations.
2. Build Core, tests and the WinUI 3 app from a clean restore using a supported .NET SDK and Windows App SDK toolchain.
3. Launch the built V8 executable. Record build and launch separately from input tests.
4. Manually verify each of the five mouse buttons and keyboard binding capture/search/removal with harmless actions; verify click counts, delay, and rapid-click press/release.
5. Verify each camera direction, angle snapping and counts against a non-raw-input test target; avoid claiming game compatibility based only on injection success.
6. Verify profile selection and persistence across restart, old `profiles.ini` loading, pointer speed/scroll/acceleration reads and writes, and F8/F9 conflicts.
7. Verify window resizing and display scaling; tray hide/reopen, second launch restore, pause/resume, Exit hook cleanup, and no remaining CRUNE process.

Only completed tests will be reported as tested. Anything requiring physical hardware, elevation, a specific game, or a desktop session unavailable in this environment remains explicitly pending.

## Execution boundary

All V8 changes, plans, docs, project files and tests belong on `v8-winui-migration` only. Never amend, push to, reset, or edit `main`, `v7-update`, or `backup/v7-before-v8`. The original V7 source directory and backup copy remain separate and untouched.
