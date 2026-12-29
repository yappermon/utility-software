# CRUNE V9 testing checklist

This checklist covers automated checks and the manual desktop checks that automated tests cannot replace. Use harmless actions in Notepad or another non-elevated application before testing any game.

## Automated tests

From the repository root in PowerShell:

```powershell
dotnet build .\CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore
dotnet build .\CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore
dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore
```

The unit tests cover:

- V7-compatible profile names, delays, mouse bindings, keyboard bindings, and global camera settings through an INI round-trip.
- Legacy `CameraFlick` and keyboard binding entries.
- Reporting malformed or invalid INI entries without discarding valid values.
- Camera-flick angle snapping, movement distance, direction, and input bounds.
- One activation per held input, release/re-press behavior, independent held inputs, and clearing held state on shutdown.
- UI preference storage and fallback behavior.

They do not install hooks or inject desktop input.

### UIAutomation and stability scripts

The scripts under `scripts/verification/` stop any running CRUNE process, exercise the real executable, back up `%APPDATA%\CRUNE\profiles.ini` and `%LOCALAPPDATA%\CRUNE\ui-settings.json` under `%TEMP%\crune-verify\backup`, and restore them afterward. Run them only when no CRUNE work is in progress.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m4-runtime-verify.ps1 -Label Debug
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m4-runtime-verify.ps1 -Label Release -Screenshots
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\verification\m5-stability-audit.ps1
```

- `m4-runtime-verify.ps1`: 78 checks across Overview, Mouse, Keyboard, Profiles, and Settings, including theme switching/persistence, binding actions, Camera Flick snapping/persistence, keyboard capture/search/remove, profile switch/remove/create/reset, narrow-window rendering, process survival, and crash-dump checks. Screenshots are written under `%TEMP%\crune-verify\screenshots`.
- `m5-stability-audit.ps1`: 19 checks covering missing and malformed configuration, invalid UI settings fallback, single-instance restore, close-to-tray, F8/F9 handler paths, rapid navigation/resizing/theme/profile switching, repeated startup/shutdown, user-data restoration, and crash dumps.

The F8/F9 audit posts `WM_HOTKEY` messages to the running window to exercise the registered-hotkey handler deterministically. It does not replace a physical key press check on your keyboard.

## Manual desktop validation

Record the Windows version, display scale, build configuration, and test target. Also record any accessibility tools or keyboard-layout differences that could affect key capture.

- [ ] Launch `CRUNE.exe`; verify the CRUNE V9 window, Warm Liquid Glass shell, five navigation destinations, and status footer.
- [ ] Resize and maximize the window; inspect wide and narrow layouts, and check 150% and 200% scaling if those displays are available.
- [ ] Collapse and expand the sidebar; verify content resizes without covering navigation.
- [ ] Switch System, Light, and Dark themes; restart to confirm persistence. Select System and confirm CRUNE follows a live Windows theme change.
- [ ] Configure each of the five mouse buttons; confirm Default keeps native behavior and Disable Button suppresses it.
- [ ] Assign keyboard bindings; verify key capture, Esc cancel, reserved F8/F9 rejection, search, action changes, Default/Remove removal, and persistence after restart.
- [ ] Verify double-, triple-, and four-click delays, plus the rapid-click interval.
- [ ] Hold the Rapid Click (Hold) binding and confirm clicks repeat only while held; release and confirm clicks stop immediately, then hold again to restart.
- [ ] Hold the binding long enough to generate keyboard repeat; verify it starts only one rapid-click activation.
- [ ] While holding the binding, change its action, switch profiles, pause remapping, and exit; verify each transition stops rapid clicks and a fresh press is required to restart.
- [ ] Repeat the hold/release test with two inputs and confirm they cancel independently.
- [ ] While rapid-click is active, navigate pages, resize the window, and use minimize, maximize, and close; verify the UI remains responsive.
- [ ] Under **Mouse → Advanced → Mouse movement**, verify Camera Flick left and right independently at multiple angles and counts per 360°. Note that raw-input games may ignore injected mouse movement.
- [ ] Change profiles; restart the app and verify mouse/key bindings, active profile, camera settings, and click delays persist.
- [ ] Create a profile in an empty slot; remove one with confirmation; verify the slot becomes available and the count updates.
- [ ] Reset the active profile; verify bindings clear and mouse click delays return to defaults while the profile name remains.
- [ ] Change pointer speed, scroll lines, and pointer precision in Settings; verify Windows reflects the changes and Reset restores speed 10, three scroll lines, and pointer acceleration off.
- [ ] Press F8 to pause/resume; confirm the tray tooltip/menu and status reflect the state and that it persists after restart.
- [ ] Press F9 and close the window; verify hide/show, tray restore, and that hooks remain active while hidden.
- [ ] Open the tray menu and choose **Open CRUNE V9** and **Exit CRUNE**; verify Exit removes the tray icon, stops hooks, and leaves no CRUNE process.
- [ ] Launch a second CRUNE process; verify it restores the existing V9 window without creating another instance.
- [ ] With CRUNE focused and with another app focused, verify releasing a held Rapid Click input always stops rapid clicks.
- [ ] Test injected input in each intended target. Record elevation, raw-input, and anti-cheat limitations; do not report success based only on compilation or UI automation.

## Final V9 verification record

- Debug build: 0 warnings, 0 errors.
- Release build: 0 warnings, 0 errors.
- Release unit tests: 27 passed, 0 failed, 0 skipped.
- UIAutomation suite: 78/78 Debug, 78/78 Release.
- Stability audit: 19/19.
- User data restored and hash-matched; no new CRUNE crash dumps; no CRUNE process left running.

Manual checks above remain the recommended environment-specific sign-off. In particular, the automated pass did not cover real physical input injection, target-game raw input, 150%/200% DPI visuals, live Windows pointer/scroll writes, or tray-menu clicks.
