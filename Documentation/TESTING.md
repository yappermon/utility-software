# CRUNE V8 testing checklist

## Automated tests

Run `dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release`.

The unit tests cover:

- Existing V7 profile names, delays, mouse bindings, keyboard bindings and global camera settings through an INI round-trip.
- Legacy `CameraFlick` and keyboard binding entries.
- Reporting malformed or invalid INI entries without discarding valid values.
- Camera-flick angle snapping, movement distance, direction and input bounds.
- One activation per held input, release/re-press behavior, independent held inputs and clearing held state on shutdown.

They do not install hooks or inject desktop input.

## Manual desktop validation

Record the Windows version, display scale, build configuration and test target. Test with harmless actions in Notepad or another non-elevated application before using any game.

- [ ] Launch `CRUNE.exe`; verify the V8 window, original branding, five pages and status indicator.
- [ ] Resize and maximize the window; inspect at 100%, 150% and 200% scaling if those displays are available.
- [ ] Collapse and expand the sidebar; verify the content resizes without covering navigation.
- [ ] Configure each mouse button and confirm Default leaves native behavior intact.
- [ ] Assign keyboard bindings; verify key capture, reserved F8/F9, search, action changes and removal.
- [ ] Verify double-, triple- and four-click delays.
- [ ] Hold the configured Fire Key and confirm rapid clicks continue only while it is held; release it and verify clicks stop immediately, then hold it again to restart.
- [ ] Hold the Fire Key long enough to generate keyboard repeat; verify it starts only one rapid-click activation.
- [ ] While holding the Fire Key, change its action, switch profiles, pause remapping, and exit; verify each transition stops rapid clicks and a fresh press is required to restart.
- [ ] Repeat the hold/release test with two inputs and confirm they cancel independently.
- [ ] While rapid-click is active, navigate pages, change window size, and use minimize, maximize and close controls; verify the UI remains responsive.
- [ ] Verify left and right flick separately at multiple angle settings and counts per 360. Note that raw-input games may ignore injected mouse movement.
- [ ] Change profile; restart the app and verify mouse/key bindings, profile index, camera settings and macro delays persist.
- [ ] Create a profile in an empty slot; remove it with confirmation; verify the slot becomes available.
- [ ] Change pointer speed, scroll lines and pointer precision; verify Windows reflects the changes and the reset restores the documented baseline.
- [ ] Press F8 to pause/resume; record any hotkey registration failure.
- [ ] Press F9 and close the window; verify tray restore and that hooks remain active while hidden.
- [ ] Launch a second V8 process; verify it restores the first window without creating another tray icon.
- [ ] Exit from the tray; verify the icon disappears, hooks stop and no CRUNE process remains.
- [ ] With the window focused and with another app focused, verify releasing a held Fire Key always stops rapid clicks.
- [ ] Test `SendInput` in each intended target. Record elevation and raw-input limitations; do not report success based only on compilation.

## Current verification record

- Automated core tests: 12 passed in Release, including held-input repeat, release/re-press and cleanup behavior.
- Release build: passed with 0 warnings and 0 errors; output remains at the existing V8 Release path.
- Physical Fire Key hold/release, mode switching, UI/window responsiveness, tray lifecycle, hotkey lifecycle, resize and DPI: not yet manually verified on this run. Use the checklist above.
