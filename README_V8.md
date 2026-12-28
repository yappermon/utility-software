# CRUNE V8

CRUNE V8 is the WinUI 3 migration of the CRUNE mouse and keyboard utility. V8 is being developed on the separate `v8-winui-migration` branch. The original WinForms V7 source and V7 executable remain unchanged.

## Requirements

- Windows 10 version 1809 (build 17763) or later; the development machine used for validation is Windows 10 22H2.
- .NET 10 SDK.
- Windows App SDK 1.8 and the Windows SDK build tools restored from NuGet. The app project pins the versions it builds with.
- Windows 10 SDK developer tools for the WinUI XAML compiler.
- A network connection on first build to restore NuGet dependencies.

The output is an unpackaged, self-contained x64 desktop app. Distribute the complete Release output directory, not only `CRUNE.exe`. Hook installation and injected input may be limited by Windows integrity levels, target applications that use raw input, and other programs claiming F8/F9.

## Build and test

From the repository root in PowerShell:

```powershell
.\build-v8.ps1
```

Or run the individual steps:

```powershell
dotnet restore .\CRUNE.sln
dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore
dotnet build .\CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore
```

The executable is produced at:

```text
CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe
```

Run it from its Release output folder. V8 uses its own single-instance name and window title, so launching it does not activate or replace an existing V7 process. Closing the window hides it to the notification area; choose **Exit CRUNE** in the tray menu to stop hooks and exit.

## Project structure

- `CRUNE.App`: WinUI 3 / XAML app shell, pages, shared styles, view models, window and tray integration.
- `CRUNE.Core`: UI-independent configuration, action catalog, camera-flick calculation, native input hooks and Windows pointer settings.
- `CRUNE.Tests`: automated tests for V7 INI compatibility, malformed-setting diagnostics, and camera-flick calculation.
- `Documentation`: manual validation and release notes.
- `MIGRATION_PLAN.md`: verified V7 architecture, V8 feature mapping, compatibility risks and testing plan.

The V8 interface uses the supplied dark-control-panel references as inspiration: charcoal surfaces, clear spacing, rounded cards, lime as the primary accent and orange as the secondary accent. Controls are focused on mouse/keyboard remapping, not analytics.

## Features

- Five mouse button bindings and keyboard key capture, action selection, search and removal.
- Default, disabled, click, navigation, shortcut, media, calculator/browser, multi-click, rapid-click and legacy camera-flick actions.
- Per-binding left and right camera-flick actions with a 30-degree angle step and adjustable counts per 360-degree turn.
- A dedicated input-hook message thread keeps native keyboard/mouse callbacks off the WinUI dispatcher.
- Rapid-click is hold-to-activate: key repeat cannot start duplicates, key-up stops the action, and mode changes or shutdown cancel active holds.
- Four V7-compatible profile slots. An empty slot can be created; a saved profile can be removed to free a slot. Removing a profile requires confirmation.
- Windows pointer speed, scroll-line count and pointer-precision settings; changes are global Windows settings. Reset uses pointer speed 10, three scroll lines and acceleration off.
- F8 remapping toggle, F9 window show/hide, close-to-tray, notification-area menu and single-instance restore.
- Original `logo.ico` retained and used for the V8 executable/window and tray icon; a PNG rendition is used in the sidebar.
- Settings remain at `%APPDATA%\CRUNE\profiles.ini`, preserving the V7 four-profile format. Malformed entries are skipped with a visible warning; file access problems are reported rather than silently ignored.

## Validation status

`dotnet test` covers settings round-trip, the legacy camera-flick action and keyboard mappings, invalid-entry reporting, angle snapping, movement distance and left/right direction. These tests do not send input to the desktop.

Use the checklist in [`Documentation/TESTING.md`](./Documentation/TESTING.md) for manual desktop, keyboard/mouse, tray, DPI and target-application testing. Do not treat compilation or unit tests as proof that physical input works in a game.

## Preserved V7 files

V7 `Program.cs`, `build.ps1`, `README.md`, icons, shortcuts and the original local executable were not edited by V8. A separate, hash-verified copy of the local V7 files and settings is stored outside the repository on the development machine. Machine-specific V7 shortcuts at the repository root are historical files; they are not V8 launchers.
