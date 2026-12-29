# CRUNE V9 Progress

## Current status — 2026-12-29

**Milestone 3 implementation and verification are complete in the working tree. No commit or push was created; both await explicit approval.**

- Branch: `v9-ui-redesign` (HEAD `5ef780b5e3510a189b4b52847604eff01c40f6ed`).
- Current milestone: Milestone 3 — Theme system, Liquid Glass polish, and component parity (per `Documentation/V9_REDESIGN_PLAN.md`).
- Milestone 4 (page completion) and Milestone 5 (release verification/handoff) have not been started.
- Protected branches remain untouched: `v9-stable` (`56a76f2`), `v9-m3-wip-backup` (`5ef780b`), `v8-winui-migration` (`c0e6808`), `main` (`b668f55`), `v7-update`, and `backup/v7-before-v8`. Remote `origin/v9-ui-redesign` remains at `a0ec17b`.
- Earlier crash-investigation history and checkpoints are preserved in local/remote `v9-m3-wip-backup`; this file reports the current verified state.

## Resolved blockers

### Settings navigation crash — resolved

- Cause: a duplicate `CRUNE.App/Controls/SpeedPage.xaml` existed and conflicted with the real `CRUNE.App/Pages/SpeedPage.xaml`.
- Fix: removed the duplicate `CRUNE.App/Controls/SpeedPage.xaml`. No SegmentedControl or theme-resource workaround was needed.
- Result: Settings opens reliably; all five pages (Overview, Mouse, Keyboard, Profiles, Settings) navigate repeatedly in Debug and Release with no crash.

### XAML compiler failure on top-level `<Color>` resources — resolved

- `SystemAccentColor*` entries were moved inside the `Default`, `Light`, and `HighContrast` theme dictionaries in `Themes/Theme.xaml`, where they compile and apply the blue accent palette.

### Temporary crash diagnostics — removed

- Deleted `CRUNE.App/Services/CrashDiagnostic.cs`.
- Reverted diagnostic hooks in `CRUNE.App/App.xaml.cs`, `CRUNE.App/MainWindow.xaml.cs`, `CRUNE.App/Pages/SpeedPage.xaml.cs`, and `CRUNE.App/Services/ThemeService.cs`; app behavior is unchanged.
- Historical logs/dumps remain under `%LOCALAPPDATA%\CRUNE\diagnostic-archives\` and `%LOCALAPPDATA%\CrashDumps\`; no new crash dumps were produced during successful post-fix verification.

## Milestone 3 changes in working tree

### Theme system and shell

- `Themes/Theme.xaml`: Light/Dark/HighContrast dictionaries; blue accent `SystemAccentColor*` keys; glass gradient/palette resources; nav hover overlay with 140 ms `OpacityTransition`; `SegmentRadioButtonStyle` and `ActionChipStyle` replacing stock radio dots; increased `GlassSurfaceStrongBrush` opacity so the binding flyout no longer shows background-text bleed.
- `MainWindow.xaml`: root uses `AppBackdropBrush`.
- `Services/ThemePalette.cs`: resolves title-bar colors from merged theme dictionaries.
- `Services/ThemeService.cs`: immediate Light/Dark/System application, live System follow, safe unsubscription; diagnostic calls removed.
- `Pages/SpeedPage.xaml` / `SpeedPage.xaml.cs`: Appearance segmented selector and pointer controls; Settings crash fixed by removing the duplicate control XAML.

### BindingSelector / reusable glass picker

- `Controls/BindingSelector.xaml`: stretches to its column (375 px runtime width), uses `GlassFlyoutPresenterStyle`, inner border no longer duplicates background/border/radius, added flyout `Opened` handling.
- `Controls/BindingSelector.xaml.cs`: category switching, immediate two-way selection update, Enter/Space assign-and-close, Esc cancel, focus starts on the current option, option children released on close.

### Camera Flick controls

- `Pages/MousePage.xaml` / `MousePage.xaml.cs`: Flick angle and Mouse counts sliders expose 30-degree and 25-count `SmallChange`/`LargeChange`; `ValueChanged` snaps the slider and ViewModel values (angle 30-degree steps clamped 30-360; counts 25 steps clamped to range minimum 1 and maximum 10000). Controls remain under Mouse -> Advanced -> Mouse movement; Camera page remains removed while Camera Flick actions/fields are preserved.

### Interaction and default functionality retained

- `MainViewModel` binding updates, `profiles.ini` format, normalized Flick values, profile save/remove, keyboard capture, and input-service wiring are unchanged.
- No V7, V8, `main`, or protected branch modifications; no commit, push, reset, clean, revert, or force operation.

## Verification results (final state)

### Build and tests

- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore`: **passed, 0 warnings, 0 errors**.
- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`: **passed, 0 warnings, 0 errors**.
- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: **27 passed, 0 failed, 0 skipped**.
- Release executable unchanged: `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`.

### Runtime verification (UIAutomation against real running exe)

- **Navigation (Debug and Release):** Overview, Mouse, Keyboard, Profiles, Settings all render; Release completed two full navigation rounds; repeated Settings navigation no longer crashes.
- **Theme switching (Debug and Release):** Light/Dark/System apply immediately; `ui-settings.json` writes; restart persistence confirmed for Light; Release Light/System switching confirmed and app remained responding.
- **Theme fallback (Debug):** missing, invalid (`{"theme":"Sepia"}`), and malformed `ui-settings.json` all fall back to System.
- **Title bar colors:** Dark title bar sampled at `R16 G20 B27`; Light at `R247 G250 B253`.
- **System live-follow (Debug, before diagnostic removal):** toggling Windows `AppsUseLightTheme` 0->1->0 triggered live Dark->Light->Dark updates in the app and title-bar pixels; registry and preference backups restored. (ThemeService code is unchanged aside from removing diagnostic calls; Release live switching was re-verified after cleanup.)
- **BindingSelector mouse flow (Debug and Release):** flyout opens, category tabs switch (Mouse/Shortcuts/Macros), selecting Shortcuts->Copy writes `XButton1=Copy` immediately, Macros->Camera Flick Right writes `CameraFlickRight`, reopening reflects current action, selecting Default rewrites `XButton1=Default`; keyboard navigation Space-open, Arrow keys, Enter assign-and-close, and Esc cancel all verified; flyout ghosting fix confirmed in Release screenshot.
- **BindingSelector keyboard flow (Debug):** capture Q -> `Keyboard_81=Default`; assign Shortcuts->Paste -> `Keyboard_81=Paste`; restart reload shows Q/Paste; search filters matching/non-matching rows; selecting Default removes the binding; capture E -> Copy -> Remove deletes the entry; Esc capture cancel verified; Release capture R verified.
- **Camera Flick (Debug and Release):** defaults 180° / 1200; UIA ranges 30-360 and 1-10000; keyboard Right/Left increments 30° (180->210->240->210) and 25 counts (1200->1225->1200); unsnapped programmatic input snaps 200->210 and 1234->1225 in slider, readouts, and `profiles.ini`; bounds clamp at 30/360; 240°/1500 persisted across restart; restored 180°/1200. Release re-verified defaults, snapping, and INI writes.
- **Click timing (Debug):** Multi-click delay 42 and Rapid-click interval 77 persisted to `ClickDelayMs`/`FireDelayMs`; restored from backup.
- **Profiles (Debug and Release):** page controls present; Remove flow opened confirmation dialog ("Remove profile?"), confirmed removal wrote profile slot reset and status "Profile removed. Its slot is available for a new profile."; backup restored.
- **F8/F9 and tray behavior (Debug):** actual F8 key injection toggled `Enabled` false->true->false and updated footer UI; closing the window hid it to tray while process stayed alive, and F9 restored the window.
- **Keyboard capture/F8-F9 note:** F8/F9 are registered global hotkeys, so physical F8 while capture is active is delivered as the remap hotkey rather than the page's reserved-key branch. The reserved-key guard remains in `MainViewModel.HandleKeyCapture` for when hotkey registration is unavailable.

### User data protection

- Backups taken before testing in `C:\Users\DELL\AppData\Local\Temp\opencode\crune-pre-m3-verify-20261229\`.
- Restored after every runtime script: `%APPDATA%\CRUNE\profiles.ini` (ActiveProfileIndex=0, FlickAngleDegrees=180, FlickMouseCountsPer360=1200, XButton1=Default, ClickDelayMs=36, FireDelayMs=34) and `%LOCALAPPDATA%\CRUNE\ui-settings.json` (`{"theme":"System"}`).
- Windows `AppsUseLightTheme`/`SystemUsesLightTheme` restored to original `0/0`.
- Screenshots and scripts live in `C:\Users\DELL\AppData\Local\Temp\opencode\` (helpers: `crune-ui-helpers.ps1`; latest captures: `release-flyout-screen.png`, `release-theme-light.png`, `release-theme-system.png`, `m3-flick-advanced.png`).

## Remaining checks / not covered in this pass

- Profile creation/empty-name/full-slots validation and Reset active profile were not fully exercised (remove/confirm path was verified); verify in Milestone 4/5 manual checklist if required.
- Windows pointer speed/scroll/acceleration live edits and Reset were not changed deliberately to avoid altering global OS settings; controls are present and render on Settings.
- F8/F9 reserved-key status message cannot be reached while global hotkeys are registered; Hotkey registration-failure path remains untested.
- Keyboard focus traversal across every control, 150%/200% DPI scaling, minimum window size, tray Exit menu, single-instance restore, and input-hook runtime behavior (mouse/keyboard remapping injection) were not re-exercised in this pass.
- Milestone 4 page completion (Overview live assignment summary/quick navigation, device/storage placement decision, broader page polish) and Milestone 5 release checklist remain.

## Files changed vs HEAD (`5ef780b`)

**Modified:**
- `CRUNE.App/App.xaml.cs`
- `CRUNE.App/Controls/BindingSelector.xaml`
- `CRUNE.App/Controls/BindingSelector.xaml.cs`
- `CRUNE.App/MainWindow.xaml`
- `CRUNE.App/MainWindow.xaml.cs`
- `CRUNE.App/Pages/MousePage.xaml`
- `CRUNE.App/Pages/MousePage.xaml.cs`
- `CRUNE.App/Pages/SpeedPage.xaml.cs`
- `CRUNE.App/Services/ThemePalette.cs`
- `CRUNE.App/Services/ThemeService.cs`
- `CRUNE.App/Themes/Theme.xaml`
- `Documentation/V9_REDESIGN_PLAN.md`
- `Documentation/V9_PROGRESS.md`

**Deleted:**
- `CRUNE.App/Controls/SpeedPage.xaml` (duplicate; crash cause)
- `CRUNE.App/Services/CrashDiagnostic.cs` (temporary diagnostics)

## Next steps

1. Review the working-tree diff and screenshots; apply only evidence-backed fixes if desired.
2. Obtain explicit user approval before creating the Milestone 3 commit and non-force push to `origin/v9-ui-redesign`.
3. Proceed to Milestone 4 only after approval.
