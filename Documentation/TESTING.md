# CRUNE V8 testing checklist

## Automated tests

Run `dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release`.

The unit tests cover:

- Existing V7 profile names, delays, mouse bindings, keyboard bindings and global camera settings through an INI round-trip.
- Legacy `CameraFlick` and keyboard binding entries.
- Reporting malformed or invalid INI entries without discarding valid values.
- Camera-flick angle snapping, movement distance, direction and input bounds.

They do not install hooks or inject desktop input.

## Manual desktop validation

Record the Windows version, display scale, build configuration and test target. Test with harmless actions in Notepad or another non-elevated application before using any game.

- [ ] Launch `CRUNE.exe`; verify the V8 window, original branding, five pages and status indicator.
- [ ] Resize and maximize the window; inspect at 100%, 150% and 200% scaling if those displays are available.
- [ ] Collapse and expand the sidebar; verify the content resizes without covering navigation.
- [ ] Configure each mouse button and confirm Default leaves native behavior intact.
- [ ] Assign keyboard bindings; verify key capture, reserved F8/F9, search, action changes and removal.
- [ ] Verify double-, triple- and four-click delays.
- [ ] Hold and release rapid-click on one input; repeat with two inputs and confirm they cancel independently.
- [ ] Verify left and right flick separately at multiple angle settings and counts per 360. Note that raw-input games may ignore injected mouse movement.
- [ ] Change profile; restart the app and verify mouse/key bindings, profile index, camera settings and macro delays persist.
- [ ] Create a profile in an empty slot; remove it with confirmation; verify the slot becomes available.
- [ ] Change pointer speed, scroll lines and pointer precision; verify Windows reflects the changes and the reset restores the documented baseline.
- [ ] Press F8 to pause/resume; record any hotkey registration failure.
- [ ] Press F9 and close the window; verify tray restore and that hooks remain active while hidden.
- [ ] Launch a second V8 process; verify it restores the first window without creating another tray icon.
- [ ] Exit from the tray; verify the icon disappears, hooks stop and no CRUNE process remains.
- [ ] Test `SendInput` in each intended target. Record elevation and raw-input limitations; do not report success based only on compilation.

## Current verification record

- Automated core tests: passed (9 tests).
- Release restore, build and startup: passed on the development machine; WinUI build completed with 0 warnings and 0 errors. The app opened, and all five pages were navigable.
- Physical mouse/keyboard mappings, game input, tray lifecycle, hotkey lifecycle, resize and DPI: not yet manually verified.
