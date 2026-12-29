# CRUNE V9

CRUNE V9 is the WinUI 3 release of CRUNE, a Windows desktop utility for remapping five mouse buttons and keyboard keys to mouse actions, shortcuts, media controls, rapid-click holds, and camera-flick mouse-look macros. It keeps four V7-compatible profile slots, a system-tray lifecycle, and the F8/F9 global hotkeys.

The V9 interface is a five-destination **Warm Liquid Glass** shell: **Overview**, **Mouse**, **Keyboard**, **Profiles**, and **Settings**. Light, Dark, and System themes are supported, and the layout reflows for narrower windows.

## Requirements

- Windows 10 version 1809 (build 17763) or later, x64. The project targets `net10.0-windows10.0.19041.0` with a `10.0.17763.0` minimum platform version; development and verification were performed on Windows 10 22H2. Other Windows versions and architectures have not been verified.
- To build: the .NET 10 SDK and a network connection for the first NuGet restore. Windows App SDK 1.8 and the Windows SDK build tools are pinned by the project. No separate Windows App SDK runtime install is required for the output, which is unpackaged, self-contained, and x64.
- An interactive desktop session is required for remapping. CRUNE runs as the invoking user (`asInvoker`); elevated target applications may require CRUNE to run at a matching integrity level.

## Install and run

V9 is distributed as an unpackaged Release folder, not an MSI or MSIX installer.

1. Download the `CRUNE-v9.0.0-win-x64.zip` release asset, or build from source as described below.
2. Extract the complete folder to a writable location.
3. Run `CRUNE.exe` from that folder. Keep the entire folder together; do not copy `CRUNE.exe` by itself.

Closing the window hides CRUNE to the notification area so remapping can continue. Use **Exit CRUNE** in the tray menu to stop hooks and exit. A second launch restores the existing CRUNE V9 window instead of starting another instance.

User files are kept per user:

- Profiles and bindings: `%APPDATA%\CRUNE\profiles.ini` (V7/V8-compatible format and path)
- UI theme preference: `%LOCALAPPDATA%\CRUNE\ui-settings.json`

## Features

- **Overview:** live active-profile, remap-state and latest-status summary; an enable/pause switch; clickable Mouse and Keyboard assignment summaries; and quick navigation to key pages.
- **Mouse:** bind Left, Right, Middle, Side Button 1, and Side Button 2 through the action picker. Mouse actions include native/default behavior, clicks, navigation, disabled, multi-click, rapid-click hold, shortcuts, media controls, and camera-flick macros.
- **Click timing:** per-profile multi-click delay and rapid-click interval, each adjustable from 1 to 200 ms.
- **Keyboard:** capture a key, assign or change its action from the same action picker, search saved bindings, and remove bindings. Esc cancels capture; F8 and F9 are reserved for CRUNE. Assigning Default removes a keyboard binding.
- **Rapid Click (Hold):** hold the bound input to repeat left clicks at the configured interval; release stops it. Key repeat does not start duplicate activations, and pausing, switching profiles, changing the binding, or exiting cancels an active hold.
- **Camera Flick:** straight left/right mouse-look macros, not webcam or camera-device controls. Left, Right, and saved-direction flick actions can be assigned to mouse or keyboard inputs. Angle is adjustable from 30° to 360° in 30° steps; mouse counts per 360° are adjustable from 1 to 10,000 in 25-count steps. Calibration is global and may need retuning for different games or sensitivities.
- **Profiles:** four V7-compatible slots with active/saved/empty status. Switch profiles, create one in an empty slot, remove one with confirmation, or reset the active profile. The active profile is saved immediately.
- **Settings:** choose System, Light, or Dark theme (applied immediately; System follows Windows theme changes), and adjust Windows pointer speed (1–20), scroll lines per notch (1–10), and Enhance pointer precision. Reset returns those Windows settings to speed 10, three scroll lines, and pointer acceleration off. These pointer changes are global Windows settings.
- **Shell and tray:** cached five-page navigation, close-to-tray behavior, tray menu with Open and Exit, single-instance restore, and global F8/F9 hotkeys. F8 toggles remapping and persists the paused/active state; F9 hides or restores the window.
- **Resilient configuration:** malformed entries in `profiles.ini` or `ui-settings.json` are skipped or replaced with safe defaults, valid values are retained, and the startup warning remains visible after hooks initialize. An invalid theme preference falls back to System.

## Mouse, keyboard, and Camera Flick notes

- Mouse bindings are per profile; keyboard bindings are captured through Windows input. Direct keyboard RGB or firmware control is not included.
- **Default** keeps a mouse button's native behavior and removes a keyboard binding. **Disable Button** suppresses the bound mouse button.
- Camera Flick sends relative mouse movement. It is intended for applications that accept injected mouse motion; raw-input games and applications that ignore injected input may not respond as expected.
- The presentation layer is WinUI 3 with the Warm Liquid Glass theme. HighContrast mode keeps the system contrast palette.

## Known limitations

- Input injection and low-level hooks cannot override every target. Games or applications using raw input may ignore simulated clicks, keys, or mouse movement; elevated targets may require matching elevation; anti-cheat or security software may block hooks or injection.
- F8/F9 require successful global hotkey registration. Another program may already own those keys; registration failures are shown in the status area.
- Automated verification covers the UI, persisted configuration, theme switching, profiles, Camera Flick controls, and stability paths. It does not prove physical input-hook behavior in every target application or game.
- The pre-release verification pass did not include 150%/200% DPI visual sign-off beyond the tested 1240×800 and 760×900 layouts, live OS pointer/scroll writes against real system values, tray-menu click automation, or physical F8/F9 key presses. Treat these as manual checks for your environment.
- Camera Flick calibration is empirical. Start with harmless actions in a non-elevated application and retune counts per 360° when changing game sensitivity or input mode.

## Build

From the repository root in PowerShell:

```powershell
dotnet restore .\CRUNE.sln
dotnet build .\CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore
dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore
```

`.\build-v8.ps1` is a legacy-named helper that performs the same restore, Release test, and Release build steps. The root `build.ps1` and `Program.cs` belong to the historical V7 WinForms source and are not used to build V9.

The V9 Release output is:

```text
CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe
```

Distribute the complete output folder, not only `CRUNE.exe`.

## Testing and verification

The Release verification for this release passed:

- Debug build: 0 warnings, 0 errors
- Release build: 0 warnings, 0 errors
- Unit tests: 27 passed, 0 failed, 0 skipped
- UIAutomation runtime suite: 78/78 in Debug and 78/78 in Release (with screenshots)
- Stability and edge-case audit: 19/19, with no new CRUNE crash dumps

The runtime scripts are tracked in [`scripts/verification`](./scripts/verification):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m4-runtime-verify.ps1 -Label Debug
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m4-runtime-verify.ps1 -Label Release -Screenshots
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m5-stability-audit.ps1
```

These scripts stop running CRUNE processes, temporarily exercise the app with profile and UI-setting changes, back up the current files under `%TEMP%\crune-verify\backup`, and restore them afterward. Run them only when no CRUNE work is in progress.

For manual desktop checks, use [`Documentation/TESTING.md`](./Documentation/TESTING.md). Unit tests and UI automation do not replace target-application testing of physical mouse/keyboard input.

## Project layout

- `CRUNE.App`: WinUI 3 shell, pages, shared styles and controls, view models, theme service, window/tray integration.
- `CRUNE.Core`: configuration and INI store, action catalog, camera-flick calculation, input remapping service, native input and Windows pointer settings.
- `CRUNE.Tests`: xUnit tests for configuration round-trips, malformed-setting diagnostics, camera-flick math, and UI preference storage.
- `scripts/verification`: repo-relative UIAutomation and stability verification scripts.
- `Documentation`: release notes, progress, testing checklist, design plan, and milestone handoffs.
- `Program.cs`, `build.ps1`, and `README_V8.md` are retained historical material and are not the V9 app entry point.

## Release documentation

- [`Documentation/V9_STABLE_RELEASE.md`](./Documentation/V9_STABLE_RELEASE.md) — final V9.0.0 release notes, verification record, and upgrade notes.
- [`Documentation/V9_PROGRESS.md`](./Documentation/V9_PROGRESS.md) — milestone history and verification details.
- [`Documentation/V9_REDESIGN_PLAN.md`](./Documentation/V9_REDESIGN_PLAN.md) — design system, page plan, and architecture guardrails.
- [`Documentation/M4_HANDOFF.md`](./Documentation/M4_HANDOFF.md) and [`Documentation/M5_HANDOFF.md`](./Documentation/M5_HANDOFF.md) — implementation checkpoint records.
