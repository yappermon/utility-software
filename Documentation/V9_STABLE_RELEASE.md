# CRUNE V9.0.0 Release

**Tag:** `v9.0.0`

**Status:** final stable release

**Branches:** `main`, `v9-stable`, and `v9-ui-redesign` contain the completed V9 release history. `v9-m3-wip-backup` is preserved unchanged as the historical M3 diagnostic branch.

## Release summary

V9 completes the WinUI 3 redesign and release polish on top of the V6/V7/V8 history. It includes the completed M3 theme/component work, the M4 page completion and responsive layouts, and the M5 Warm Liquid Glass identity, stability hardening, and verification.

- **Warm Liquid Glass shell:** charcoal/amber translucent Dark theme, warm cream/orange Light theme, system HighContrast palette, non-hit-testing ambient glow layer, and shared glass cards, buttons, status pills, empty states, and focus/hover styles.
- **Five destinations:** Overview, Mouse, Keyboard, Profiles, and Settings. Pages are cached and reflow for narrow windows; the 1240×800 and 760×900 layouts were verified.
- **Appearance:** System (default), Light, and Dark preferences apply immediately and persist in `%LOCALAPPDATA%\CRUNE\ui-settings.json`; System follows Windows theme changes. Invalid JSON falls back to System.
- **Mouse and keyboard remapping:** Five mouse-button bindings and keyboard key capture with an action picker covering mouse, multi-click, rapid-click hold, shortcuts, media/app launchers, and camera-flick macros. Keyboard bindings support search, reassignment, and removal.
- **Click timing and Fire/Rapid Click:** per-profile multi-click delay and rapid-click interval (1–200 ms); rapid-click holds repeat only while held and cancel on release, profile/mode changes, or exit.
- **Camera Flick calibration:** angle 30°–360° in 30° steps and mouse counts per 360° from 1 to 10,000 in 25-count steps, with Left, Right, and saved-direction flick actions. Calibration is under **Mouse → Advanced → Mouse movement**.
- **Profiles:** four V7-compatible slots, switch/create/remove-with-confirmation/reset, and immediate `profiles.ini` persistence at `%APPDATA%\CRUNE\profiles.ini`.
- **Settings:** Windows pointer speed, scroll lines, and pointer precision are adjustable and resettable (speed 10, three scroll lines, acceleration off). Device/storage information and the optional Kreo Harpy software launcher are under **Device & storage**.
- **Tray and hotkeys:** close-to-tray, tray Open/Exit menu, single-instance restore, F8 remap pause/resume with persistence, and F9 window show/hide.
- **Stability hardening:** dictionary-based action lookup, cached row commands, cached `UISettings`, profile-removal bounds guard, preserved startup malformed-config warning, and `WM_SHOWWINDOW` visibility synchronization.

## Compatibility and upgrade notes

- Windows 10 version 1809 (build 17763) or later, x64. The project targets `net10.0-windows10.0.19041.0` / `10.0.17763.0`; release verification was performed on Windows 10 22H2. Other versions and architectures were not verified.
- The app is unpackaged, self-contained, x64, and built with .NET 10 and Windows App SDK 1.8. Distribute the complete Release output folder.
- `profiles.ini` keeps the V7/V8 path and format, so existing profiles and bindings are reused. Back up `%APPDATA%\CRUNE\profiles.ini` before upgrading if you want a separate copy. Theme preference is new and stored separately in `%LOCALAPPDATA%\CRUNE\ui-settings.json`.
- `profiles.ini` remains compatible with the V7 four-profile model; V9 adds no new profile slots.

## Release verification

Verified on the final V9 source before tagging `v9.0.0`:

| Check | Result |
| --- | --- |
| Debug build (`dotnet build CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore`) | Passed, 0 warnings, 0 errors |
| Release build (`dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`) | Passed, 0 warnings, 0 errors |
| Release unit tests (`dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`) | 27 passed, 0 failed, 0 skipped |
| UIAutomation runtime suite, Debug (`scripts\verification\m4-runtime-verify.ps1 -Label Debug`) | 78/78 passed |
| UIAutomation runtime suite, Release (`scripts\verification\m4-runtime-verify.ps1 -Label Release -Screenshots`) | 78/78 passed |
| M5 stability/edge audit (`scripts\verification\m5-stability-audit.ps1`) | 19/19 passed |
| User data and environment | `profiles.ini` and `ui-settings.json` hash-matched pre-test backups; no new CRUNE crash dumps; no CRUNE processes left running |

The UIAutomation suite exercises all five pages, light/dark/system switching and persistence, mouse action selection and click-timing sliders, Camera Flick snapping/persistence, keyboard capture/search/assignment/removal, profile switch/remove/create/reset, pointer/device/settings content, narrow-window layouts, process survival, and crash-dump checks. The stability audit covers missing and malformed configuration, single-instance restore, close-to-tray, F8/F9 handler paths, rapid navigation/resizing/theme/profile switching, repeated startup/shutdown, and crash dumps.

## Known limitations

- Injected input and low-level hooks may be ignored by raw-input games or blocked by anti-cheat/security software. Elevated targets may require CRUNE at the same integrity level. Automated tests do not prove physical input behavior in every target application.
- F8/F9 registration can fail if another program owns those keys; failures are surfaced in the status area. The automated audit exercises the registered-hotkey message path with posted `WM_HOTKEY` messages rather than physical key presses.
- The pre-release automated pass did not include a 150%/200% DPI visual sign-off beyond 1240×800 and 760×900, live OS pointer/scroll writes against real system values, or tray-menu click automation. These remain manual checks.
- Camera Flick is a mouse-look macro, not webcam/camera hardware control. Calibration may need retuning per game, sensitivity, and raw-input mode.
- Keyboard remapping uses standard Windows input; keyboard RGB/firmware control is not included.

## Branches and history

- `main`: V9 release line, containing the V6/V7/V8 ancestry.
- `v9-ui-redesign` and `v9-stable`: completed V9 release commits, including the M4/M5 commit `1ba1431` and final documentation updates.
- `v9-m3-wip-backup`: preserved backup of the earlier M3 work and diagnostics; not part of the final release tree.
- `v8-winui-migration`, `v7-update`, and `backup/v7-before-v8`: historical branches retained.
- No V6/V7/V8 release tags are created by this release.

## Release assets

- Source archives are generated automatically by GitHub for the `v9.0.0` tag.
- `CRUNE-v9.0.0-win-x64.zip` contains the complete unpackaged, self-contained x64 Release output folder. Extract the whole archive and run `CRUNE.exe`.
- The release page is https://github.com/yappermon/utility-software/releases/tag/v9.0.0.
