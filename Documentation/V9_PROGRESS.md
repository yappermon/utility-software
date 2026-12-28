# CRUNE V9 Progress

## MILESTONE 3 — BLOCKED — SETTINGS CRASH — NOT COMPLETE

**Checkpoint status:** BLOCKED — SETTINGS CRASH — NOT COMPLETE

No application source changes were made during this documentation-only pass. Existing Milestone 3 source changes are preserved. No commit or push was created.

## MILESTONE 3 — STOPPED AND CHECKPOINTED

**Checkpoint status:** STOPPED — WORK SAVED — FINAL COMPLETION NOT VERIFIED

**Verification update:** 2026-12-28. The three targeted startup fixes were applied and verified. CRUNE successfully launches in Debug and Release, remains responding, and no repeat `0xc000027b` crash was observed. Light, Dark, and System persisted startup preferences were tested. Overview, Mouse, Keyboard, and Profiles navigation rendered successfully; Mouse UIA confirmed the BindingSelector controls and expanded Camera Flick calibration with 180° / 1200 defaults. Debug and Release builds pass with 0 warnings and 0 errors, and all 27 tests pass. No commit or push was created.

### Resume context
- Branch: `v9-ui-redesign`
- Latest commit at checkpoint: `a0ec17bcb9233842992ea92d08910f0401e2e352` (`V9 Milestone 2: Implement main application shell and navigation`)
- Uncommitted changes: yes
- No checkpoint commit was created.
- No push was performed.
- No reset, clean of source, force-push, branch switch away from `v9-ui-redesign`, or modification of `v8-winui-migration`, `main`, or V7 backup occurred.

### Work completed
- Added `CRUNE.Core/Configuration/UiSettingsStore.cs`.
  - `UiTheme` values: `System`, `Light`, `Dark`.
  - Safe missing/invalid-load fallback to `System`.
  - Case-insensitive theme name parsing.
  - Atomic save behavior under the CRUNE local-app-data directory.
  - Default path: `%LOCALAPPDATA%\CRUNE\ui-settings.json`.
- Added `CRUNE.App/Services/MotionHelper.cs`.
- Added `CRUNE.App/Services/ThemePalette.cs`.
- Added `CRUNE.App/Services/ThemeService.cs`.
- Added theme preference ownership to `MainViewModel`:
  - `ThemePreference`
  - `ThemeIndex`
  - `ThemeOptions`
  - `ThemeSummary`
  - `ThemeSettingsPath`
  - `ThemePreferenceChanged`
- Added `CRUNE.App/Controls/SegmentedControl.xaml/.cs`.
- Added `CRUNE.App/Controls/BindingSelector.xaml/.cs`.
- Reworked `MainWindow.xaml` and `MainWindow.xaml.cs` shell/theme wiring.
- Reworked `OverviewPage`, `MousePage`, `KeyboardPage`, `ProfilesPage`, and `SpeedPage` XAML.
- Restored the Camera Flick controls from the legacy Camera page into `MousePage` under the custom Advanced disclosure.
- Removed legacy `CRUNE.App/Pages/CameraPage.xaml` and `CameraPage.xaml.cs`.
- Added `CRUNE.Tests/UiSettingsStoreTests.cs`.
- Added Light/Dark/System theme dictionaries and stock overlay/input resource keys to `Themes/Theme.xaml`, then replaced it with a compatibility-simplified version after isolating the original dictionary as the build blocker.

### Work partially completed
- Liquid Glass visual redesign exists in source as gradients, glass brushes, cards, pills, shell regions, and glass-style controls.
- Theme switching infrastructure exists in source and `MainViewModel`, but live behavior and restart persistence are not verified.
- `ThemeService` is present but build verification is incomplete.
- Binding selector source exists for mouse and keyboard rows, including two-way `BindAction` support, category tabs, option chips, focus names, flyout, and immediate update methods.
- Binding row integration exists in Mouse and Keyboard XAML.
- Advanced disclosure exists in the Mouse page and contains Flick Angle and Flick Counts sliders.
- Camera Flick controls include the intended ranges in source:
  - Flick angle: 30–360, step 30.
  - Flick counts: 1–10000, step 25.
  - Defaults are still controlled by existing `BindConfig` and have not been altered.
- Existing profile/INI behavior was left structurally intact.

### Work not completed
- Native runtime launch is failing; Release app build now passes but the executable crashes in `Microsoft.UI.Xaml.dll`.
- Native WinUI XAML compiler issue was resolved by incremental theme isolation; final theme completeness/runtime behavior still unverified.
- Application launch/screenshots/UIA verification not completed.
- Live Windows theme/System-follow verification not completed.
- Missing/invalid theme file behavior not verified in the actual app; unit tests pass.
- Binding selector actual interaction/persistence verification not completed.
- Camera Flick actual calibration, save, restore, and 30-degree snapping verification not completed.
- F8/F9/tray/footer regressions not verified.
- Documentation V9 progress entry not fully reviewed against implementation.
- No commit or push.

### Files changed
**Modified:**
- `CRUNE.App/MainWindow.xaml`
- `CRUNE.App/MainWindow.xaml.cs`
- `CRUNE.App/Pages/KeyboardPage.xaml`
- `CRUNE.App/Pages/MousePage.xaml`
- `CRUNE.App/Pages/MousePage.xaml.cs`
- `CRUNE.App/Pages/OverviewPage.xaml`
- `CRUNE.App/Pages/ProfilesPage.xaml`
- `CRUNE.App/Pages/SpeedPage.xaml`
- `CRUNE.App/Themes/Theme.xaml`
- `CRUNE.App/ViewModels/MainViewModel.cs`

**Deleted:**
- `CRUNE.App/Pages/CameraPage.xaml`
- `CRUNE.App/Pages/CameraPage.xaml.cs`

**Added:**
- `CRUNE.App/Controls/BindingSelector.xaml`
- `CRUNE.App/Controls/BindingSelector.xaml.cs`
- `CRUNE.App/Controls/SegmentedControl.xaml`
- `CRUNE.App/Controls/SegmentedControl.xaml.cs`
- `CRUNE.App/Services/MotionHelper.cs`
- `CRUNE.App/Services/ThemePalette.cs`
- `CRUNE.App/Services/ThemeService.cs`
- `CRUNE.Core/Configuration/UiSettingsStore.cs`
- `CRUNE.Tests/UiSettingsStoreTests.cs`
- `Documentation/V9_PROGRESS.md`

### Current UI state
- The source contains the intended Liquid Glass redesign, but its runtime rendering is not verified.
- A compatibility-simplified `Theme.xaml` is currently on disk.
- The app shell remains on the original five nav destinations: Overview, Mouse, Keyboard, Profiles, Settings.
- No separate Camera destination is present.
- Camera Flick is represented in source under Mouse → Advanced → Mouse movement.

### Liquid Glass implementation status
- `AppBackdropBrush`, title bar, sidebar, footer, glass cards, glass strokes, chips, segments, and control themes are present in the current theme dictionary.
- Native stock controls are also still used for several controls.
- Excessive glow/blur is not introduced; the implementation uses subtle translucent palettes and gradients.
- The final runtime appearance is not verified.

### Existing gradient preservation status
- The original V9 source did not contain an actual gradient brush, despite milestone-plan language mentioning a preserved gradient.
- The current implementation uses palette-derived backdrop and accent gradients for the documented V9 blue identity.
- This discrepancy should remain documented in final milestone reporting.

### Theme system status
- Source implementation: added and partially integrated.
- Persistence store: implemented and covered by passing tests.
- Default preference: `System`.
- Live System-theme service: implemented in source but unverified.
- Light/Dark/System selector: present in source in Settings.
- Invalid/missing file fallback: covered by unit tests, actual app behavior untested.

### Camera Flick restoration status
- Legacy Camera page removed.
- Calibration controls relocated into Mouse → Advanced → Mouse Movement.
- Flick Angle source range: 30–360, step 30.
- Flick Counts source range: 1–10000, step 25.
- 30-degree snapping: implemented through `StepFrequency="30"` in XAML.
- 30-degree increments: not independently verified at runtime.
- `FlickAngle` 180 and `FlickCounts` 1200 defaults remain in existing configuration source; no change was made to INI format.
- Camera Flick save/restore/actions are not runtime-verified.

### Binding selector status
- Reusable source controls exist.
- Segments and action options are dynamically constructed in code.
- Two-way `SelectedAction` property exists.
- Immediate binding update path exists by calling `SetValue(SelectedActionProperty, ...)` when a radio option is checked or clicked.
- Mouse and Keyboard XAML both reference `BindingSelector`.
- Keyboard selector and actual immediate persistence remain unverified.
- Reduced-motion checks exist via `MotionHelper.AnimationsEnabled`.

### Final verification update — 2026-12-28

#### Verified results
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Tests: 27 passed, 0 failed, 0 skipped.
- Debug startup: CRUNE successfully launched and remained responding before Settings navigation testing.
- Release startup: CRUNE successfully launched and remained responding.
- Overview, Mouse, Keyboard and Profiles navigation were rendered successfully during runtime verification.
- Light, Dark and System persisted startup preferences were tested; each produced a successful launch.
- Mouse UIA confirmed visible BindingSelector controls and the expanded Camera Flick Advanced panel with source defaults 180° / 1200.

#### Reproducible blocker
- Opening/navigating to Settings reproduces a real application crash.
- Crash code: `STATUS_STOWED_EXCEPTION` (`0xC000027B`).
- Faulting module: `Microsoft.UI.Xaml.dll`.
- Preserved dump: `C:\Users\DELL\AppData\Local\CrashDumps\CRUNE.exe.10292.dmp`.
- CDB stalled during analysis and did not recover an application stack or underlying exception message.
- No responsible CRUNE source line has been confirmed.

#### Investigation leads only — not confirmed root causes
- `CRUNE.App/Pages/SpeedPage.xaml` — introduces the Appearance card and SegmentedControl.
- `CRUNE.App/Controls/SegmentedControl.xaml` — dynamic track/indicator/segment construction.
- `CRUNE.App/Controls/SegmentedControl.xaml.cs` — ItemsSource, SelectedIndex, dynamic RadioButtons, Loaded/SizeChanged, and indicator animation.
- `CRUNE.App/ViewModels/MainViewModel.cs` — ThemeIndex and immediate ui-settings.json persistence.

#### Unverified items
- Live Light → Dark switching without restart.
- Live Dark → Light switching without restart.
- Live Windows System theme changes without restart.
- BindingSelector manual interaction and animations.
- BindingSelector persistence and reload behavior.
- Camera Flick manual calibration changes and 30-degree runtime increments.
- Camera Flick Flick Counts interaction and persistence after restart.
- Settings visual interaction/animation after the navigation crash is fixed.

### Dashboard and macro UI polish — 2026-12-28

#### Implemented
- Restored the M2-style navigation visual-state structure while removing the left SelectionIndicator/checkmark-like decoration.
- Nav selected state now uses the glass gradient/nav selected brush plus a subtle border.
- Nav PointerOver uses translucent NavHover feedback; Pressed uses SurfaceHover feedback and slight opacity; Disabled remains de-emphasized.
- Nav height increased from 38 to 40 px and radius softened to 9 px.
- Keyboard focus remains handled by `UseSystemFocusVisuals="True"` and the custom ControlTemplate foreground/background states.
- Macro/BindingSelector rows now use 16,14 row padding instead of 14,12.
- BindingSelector button height increased from 36 to 58 px and padding increased to 14,10.
- Mouse and Keyboard row margins increased from 8 to 10 px.
- Action chips increased from 48 to 54 px with 12,10 internal padding.
- Macro spacing and binding controls remain on the existing Card/RowCard/GlassSurface styles and V9 gradient.

#### Verification
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Automated tests: 27 passed, 0 failed, 0 skipped.
- Nav indicator markup was removed and no `SelectionIndicator` remains in the current nav template.
- Macro sizing and padding changes are source-verified and build successfully.
- Runtime UI verification is incomplete and blocked by the existing Settings crash.
- A Release launch after the polish changes reproduced `0xC000027B` in `Microsoft.UI.Xaml.dll`; preserve `CRUNE.exe.22620.dmp` and the existing `CRUNE.exe.10292.dmp`.
- No visual verification of hover animation, keyboard focus, macro clipping at all window sizes, or live page interaction has been declared complete until runtime stability is restored.

### Navigation template fix verification — 2026-12-28

#### Implemented permanent navigation change
- Replaced the PointerOver storyboard with declarative `VisualState.Setters` in `NavItemStyle`.
- Retained selected background and border visual states.
- Retained removal of `SelectionIndicator`.
- Retained nav height 40 px and `UseSystemFocusVisuals="True"`.
- Retained macro spacing and BindingSelector/ActionChip sizing changes.

#### Verification
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Tests: 27 passed, 0 failed, 0 skipped.
- The declarative PointerOver fix did not eliminate the startup crash.
- New Release crash dump: `C:\Users\DELL\AppData\Local\CrashDumps\CRUNE.exe.35348.dmp`.
- Existing related dumps remain preserved: `CRUNE.exe.22620.dmp` and `CRUNE.exe.10292.dmp`.
- Release navigation/runtime verification remains blocked by the unresolved `0xC000027B`/`Microsoft.UI.Xaml.dll` crash.
- Macro spacing source changes remain intact and were isolated from the crash in the earlier controlled test.

### Build and test results
- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: 27 passed, 0 failed, 0 skipped.
- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`: passes with 0 warnings and 0 errors after incremental theme isolation.
- The app executable is generated at `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`.
- Runtime launch: **not passing**. Repeated launches crash inside `Microsoft.UI.Xaml.dll` with exception `0xc000027b` (`combase.dll` also appears in WER bucket data). No process remains running.
- Isolation work was performed for theme, BindingSelector, SegmentedControl, and ThemeService, but the crash remains reproducible and no exact source-level runtime trigger was identified.
- Isolation test: removing `Themes/Theme.xaml` originally caused a Release build to succeed. The current incremental theme was then restored and now builds cleanly.

### Known problems
- Native WinUI XAML compilation is now passing in Debug and Release.
- Debug and Release startup can launch successfully outside the Settings navigation path.
- A reproducible crash occurs when navigating to Settings and constructing the M3 Appearance/SegmentedControl implementation.
- Preserved dump: `C:\Users\DELL\AppData\Local\CrashDumps\CRUNE.exe.10292.dmp`.
- CDB stalled; no application stack or underlying exception message was recovered.
- Live theme switching and binding/Camera-Flick interaction verification remain incomplete.
- No profile backup/restore test was completed.

### Git state
- Branch: `v9-ui-redesign`
- Latest commit: `a0ec17bcb9233842992ea92d08910f0401e2e352`
- Uncommitted: 13 modified files, 2 deleted files, 8 added files? (plus this progress report)
- Count at checkpoint: 13 modified, 8 added, 2 deleted entries reported by Git status, with `Documentation/V9_PROGRESS.md` added after the status inspection.
- No commit or push.

### Temporary startup crash diagnostics — 2026-12-28

**Status:** TEMPORARY DIAGNOSTIC ONLY — NO PERMANENT FIX IMPLEMENTED

A one-time Debug launch was used to capture the startup exception. It reproduced the crash and recovered the original exception through `Application.Current.UnhandledException`:

- Exception type: `Microsoft.UI.Xaml.Markup.XamlParseException`
- HRESULT: `0x802B000A`
- Message: `Cannot find a Resource with the Name/Key NavSelectedBrush`
- Failing location: `NavSelectedBrush [Line: 193 Position: 74]`
- Startup stage: `Initial navigation completed: Overview`, then the XAML parse exception was raised during startup handling.
- The exact exception capture is in the dedicated local diagnostic log below.
- No exception was marked handled and no exception was swallowed.

Temporary files and hooks:
- `CRUNE.App/Services/CrashDiagnostic.cs`
- `CRUNE.App/App.xaml.cs`
- `CRUNE.App/MainWindow.xaml.cs`
- `CRUNE.App/Services/ThemeService.cs`
- `CRUNE.App/Pages/SpeedPage.xaml.cs`

Captured log:
- `C:\Users\DELL\AppData\Local\CRUNE\crune-diagnostic.log`

Captured dump:
- `C:\Users\DELL\AppData\Local\CrashDumps\CRUNE.exe.26332.dmp`

Source-state evidence at the original failure:
- `NavSelectedBrush` and `NavSelectedBorderBrush` were referenced by `Themes/Theme.xaml` selected visual states but not declared in any theme dictionary.
- `App.xaml` already merged `Themes/Theme.xaml` after `XamlControlsResources`; this was a missing-key defect, not a merge-order defect.
- The confirmed missing-key exception was addressed by defining the selected-nav brush and border in the Default (Dark), Light, and HighContrast theme dictionaries. Dark and Light use the existing V9 accent gradient palette; the HighContrast entry uses a high-contrast solid selection.
- Temporary exception hooks remain in source because full runtime verification has not succeeded. They are not product crash reporting and have not been removed.

WER LocalDumps remains disabled:
- Full memory dumps can be hundreds of MB per crash and can consume substantially more disk than the existing 5–6 MB mini dumps.
- Existing crash dumps were not overwritten or deleted.
- A full-dump registry configuration was not enabled during this diagnostic pass.

Build and test evidence for temporary diagnostics:
- Debug build: passed with 0 warnings and 0 errors.
- Release build: passed with 0 warnings and 0 errors.
- Automated tests: 27 passed, 0 failed, 0 skipped.
- Exactly one diagnostic Debug launch was performed.

Git state at diagnostic checkpoint:
- Branch: `v9-ui-redesign`
- HEAD: `a0ec17bcb9233842992ea92d08910f0401e2e352`
- Existing source changes and dumps remain preserved.
- No commit, push, reset, clean, revert, branch switch, or deletion was performed.

### Exact next steps to resume
1. Stay on `v9-ui-redesign`; do not reset or discard source.
2. Diagnose the reproducible Settings navigation crash first using `C:\Users\DELL\AppData\Local\CrashDumps\CRUNE.exe.10292.dmp` and live Debug/XAML exception capture.
3. Investigate the SegmentedControl implementation, binding, and ThemeIndex as leads only; do not assume them confirmed causes.
4. Recover the underlying exception message or responsible source line before applying another fix.
3. If the theme file still fails, binary-isolate theme dictionaries and styles or restore known-working M2 XAML resources, then merge theme changes incrementally.
4. Resolve all C# warnings and XAML compiler issues until Release build succeeds with 0 warnings and 0 errors.
5. Run all tests and add UI settings tests if necessary.
6. Restore or preserve `%APPDATA%\CRUNE\profiles.ini` before launching; use a backup from `C:\Users\DELL\AppData\Local\Temp\opencode\profiles-before.ini` if available.
7. Launch `CRUNE.exe` from `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe` and verify all five pages.
8. Verify Light/Dark/System switching, live Windows theme following, restart persistence, missing/corrupt JSON fallback, and title-bar colors.
9. Verify Mouse → Advanced → Mouse Movement calibration, ranges, 30-degree increments, Flick Angle and Flick Counts save/restore.
10. Verify BindingSelector on mouse and keyboard, keyboard capture, immediate save, and restore.
11. Verify dialogs/flyouts, footer toggle, F8/F9, tray behavior, profiles, and narrower-window layout.
12. Restore profile data and remove test theme settings if appropriate.
13. Update this report with verified results and create/review the final diff.
14. Only after verification, create the exact Milestone 3 commit and push non-force to `origin/v9-ui-redesign`.

### Confirmed NavSelectedBrush fix and runtime check — 2026-12-28

**Status: M3 remains blocked; no stable release is verified.**

Exact resource fix:
- Project-wide inspection found `NavSelectedBrush` and `NavSelectedBorderBrush` referenced by the `NavItemStyle` Checked visual state in `CRUNE.App/Themes/Theme.xaml`, with no definitions under another name or scope.
- `CRUNE.App/App.xaml` merges `Themes/Theme.xaml` after `XamlControlsResources`; merge order was already correct.
- Added `NavSelectedBrush` and `NavSelectedBorderBrush` to the Default (Dark), Light, and HighContrast theme dictionaries. Dark and Light entries retain the V9 blue gradient/accent palette; HighContrast uses a high-contrast solid selection.
- No navigation template or interaction was removed or replaced.

Build/test results after the resource fix:
- Debug build: passed, 0 warnings, 0 errors.
- Release build: passed, 0 warnings, 0 errors.
- Tests: 27 passed, 0 failed, 0 skipped.

Runtime verification:
- One Debug process was launched. Startup completed through initial Overview navigation; the confirmed missing-`NavSelectedBrush` startup exception did not recur.
- UI Automation attempted to navigate to Settings. `SpeedPage.InitializeComponent` then failed with `Microsoft.UI.Xaml.Markup.XamlParseException`, message `XAML parsing failed.`, HRESULT `0x802B000A`. The preserved stack ends in `CRUNE.App.Pages.SpeedPage.InitializeComponent` / `SpeedPage..ctor`.
- The archived log is `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\crune-diagnostic-Debug-20261228-165802.log`.
- The pre-run log is preserved at `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\crune-diagnostic-before-Debug-20261228-165802.log`.
- No new dump was created by this UI Automation run. Existing dumps, including `CRUNE.exe.26332.dmp`, were preserved.
- No Release launch was made after the Debug Settings failure. Navigation to all five pages and Light/Dark runtime verification are therefore incomplete.
- The UI preference was restored to its pre-test `System` value. No profile contents were changed.
- Temporary diagnostics remain in source because runtime verification has not succeeded.

Branch/release status:
- Current branch at start: `v9-ui-redesign`; starting HEAD: `a0ec17bcb9233842992ea92d08910f0401e2e352`.
- `v9-stable` is not approved/verified by this run. Do not describe the current M3 working tree as stable.
- A stable fallback requires separately verified evidence from the candidate source; build success alone is insufficient.
- The current `v9-m3-wip-backup` branch/remote status must be recorded after Git preservation work.
