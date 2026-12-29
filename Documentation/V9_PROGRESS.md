# CRUNE V9 Progress

## Current status — 2026-12-29

**V9 is complete and released as `v9.0.0`. Milestones 3, 4, and 5 are committed, verified, and published.**

- M4/M5 implementation was committed as `1ba1431` ("Complete V9 M4/M5 redesign, Warm Liquid Glass polish, and stability") on top of the preserved M3 commit `9e2c504`.
- Final documentation is committed on the release line; `main`, `v9-stable`, and `v9-ui-redesign` contain the completed V9 history and the `v9.0.0` tag marks the release commit.
- `v9-m3-wip-backup` (`5ef780b`), `v8-winui-migration`, `v7-update`, and `backup/v7-before-v8` are preserved unchanged.
- Release notes and verification summary: `Documentation/V9_STABLE_RELEASE.md`. Historical handoffs: `Documentation/M4_HANDOFF.md` and `Documentation/M5_HANDOFF.md`.

## Milestone 3 — committed at `9e2c504`

- Theme system: Light/Dark/HighContrast dictionaries inside `Themes/Theme.xaml` (including `SystemAccentColor*` inside theme dictionaries), immediate Light/Dark/System switching, live System-follow via `ThemeService`, separate `ui-settings.json` persistence with fallback to System, and title-bar palette integration.
- Shared shell/components: custom title bar, cached five-destination navigation (Overview, Mouse, Keyboard, Profiles, Settings), Liquid Glass cards/buttons, `BindingSelector` flyout with category segments and keyboard support, Camera Flick calibration preserved under Mouse → Advanced → Mouse movement with verified snapping/persistence.
- Resolved blockers: removed duplicate `CRUNE.App/Controls/SpeedPage.xaml` that caused the Settings crash; removed temporary crash diagnostics (`CrashDiagnostic.cs` and hooks); historical archives remain under `%LOCALAPPDATA%\CRUNE\diagnostic-archives\` and `%LOCALAPPDATA%\CrashDumps\`.
- M3 verification (recorded at commit time): Debug/Release builds 0 warnings/0 errors; 27 Release tests passed; UIAutomation checks across five pages, themes, BindingSelector flows, Camera Flick snapping/INI writes, click timing, profiles remove, and F8/F9/tray behavior; user data restored.

## Milestone 4 — completed and committed in `1ba1431`

### Shared plumbing

- Added `CRUNE.App/Services/BooleanToVisibilityConverter.cs` and registered `BoolToVisibilityConverter` in `App.xaml`.
- Extended `Themes/Theme.xaml` with Light/Dark/HighContrast hero, card-hover overlay/border, button-hover, and status-success brushes; added styles for section icon badges, status pills, empty-state panels, primary/secondary/quiet/subtle/danger/danger-quiet/icon buttons, `BindingSelectorButtonStyle`, `DashboardCardButtonStyle`, and template-based `DisclosureToggleStyle`; filled missing HighContrast resources.
- Extended `MainViewModel`: `NavigationRequested`/`ToggleRemapRequested` events, `RequestNavigation`, `RequestToggleEnabled`, `OverviewKeyboardBindings`, computed Overview/Keyboard/Profile display properties (`ActiveProfileSlotText`, `SavedProfileCountText`, `HasKeyboardBindings`, `HasOverviewKeyboardBindings`, `KeyboardBindingCount*`, `KeyboardEmpty*`, `RemapStateDescription`, etc.), and mouse/keyboard/profile row display projections (`BadgeText`, `ActionTitle`, `ActionCategory`, `ActionTag`, `ActionMeta`, `IsDefault`, `IsSaved`, `CanUse`, `SlotLabel`, `Hint`).
- Wired `MainWindow.xaml.cs` to `NavigationRequested` and `ToggleRemapRequested`; added `AutomationProperties.LiveSetting="Polite"` to the footer status.

### Page completion and polish

- **Overview:** "Current workspace" hero with active profile card, remap status/switch, latest status panel, and clickable assignment-summary cards for Mouse and Keyboard; live mouse rows and keyboard bindings, keyboard empty state, quick navigation to Mouse/Keyboard/Profiles, and responsive reflow.
- **Mouse:** Button-assignment row cards with keycap badges and `BindingSelector`; click-timing cards with sliders/readouts; collapsible Advanced section preserving Camera Flick angle/counts controls, snapping, and persistence.
- **Keyboard:** Capture hero, saved-bindings card with count pill/search, keycap/`BindingSelector`/Remove rows, empty and no-match states; capture handlers and F8/F9 reservation unchanged.
- **Profiles:** Four slot cards with ACTIVE/SAVED/EMPTY badges and Use/Remove actions (existing `ContentDialog` confirmation), Create profile and Reset active profile cards, Enter-key create support, responsive slot grid; Device & storage moved off Profiles.
- **Settings (`SpeedPage`):** Appearance card with System/Light/Dark selector, live summary and theme-file path; Pointer & scrolling card with pointer/scroll sliders, precision toggle, and reset; Device & storage card with keyboard compatibility, Open Kreo Harpy software, and `profiles.ini` path/notes.
- **Responsive layout:** `AdaptiveTrigger` states did not activate in this desktop host, so deterministic code-behind width switching is used. Page grids/headers stack below 560 px content width; Mouse/Keyboard binding rows stack action selectors below 500 px. Default wide layout (1240×800) and narrow layout (760×900) verified.
- All existing backend, input hooks, `profiles.ini` format/path, ViewModel operations, executable identity, and five-destination navigation (no Camera page) remain intact.

## Milestone 5 — Warm Liquid Glass and release verification (completed and committed in `1ba1431`)

### Warm Liquid Glass visual identity

- Replaced the `Default` (Dark), `Light`, and `HighContrast` dictionaries in `Themes/Theme.xaml` with the Warm Liquid Glass palette. All colors remain centralized in this file; no page-level colors were added and page hierarchy/layout/functionality was not rebuilt.
- **Dark:** charcoal/near-black surfaces (`#101010`/`#151515`/`#202020`/`#292321`), warm translucent window/sidebar/footer/glass surfaces and warm strokes, warm-grey secondary text, orange/amber/gold accent family (`#FF6A1A`/`#FF861F`/`#FF9B35`/`#FFC36A`) for decorative accents (`AccentGradientBrush`, glow, strokes, readouts), deeper orange stops on filled warm-gradient controls (selected nav, primary buttons, selected segments) with white text, and orange `SystemAccentColor*` shades so stock WinUI controls (sliders, toggles, focus) match.
- **Light:** warm cream/vanilla paper surfaces, warm translucent cards/sidebar/footer, deep orange accent (`AccentBrush=#B4460C`) and white text on filled orange controls; all pages readable with the same warm identity.
- **HighContrast:** preserved system-contrast palette and filled the new keys (`HeroStrokeBrush` = `#FFFFFF`, ambient glow brushes = transparent).
- Added `HeroStrokeBrush`, `AmbientGlowPrimaryBrush`, and `AmbientGlowSecondaryBrush` (compiled `RadialGradientBrush` resources) to all three dictionaries.
- Added a non-hit-testable `AmbientBackdrop` layer behind the shell/content in `MainWindow.xaml` with three soft glow ellipses so the translucent warm charcoal/cream surfaces show restrained amber glow. Glow opacity was softened after the first preview pass (Dark primary `#59→#4A`, secondary `#33→#2A`; Light primary `#38→#2E`, secondary `#2E→#24`).
- Overview and Keyboard hero borders now use `HeroStrokeBrush`; Mouse, Profiles, and Settings inherit the shared style changes without layout changes.

### Stability audit and targeted fixes

No functional defects were found in the shell/input lifecycle, theme service, or configuration stores. Targeted hardening applied:

- `CRUNE.Core/Configuration/BindConfig.cs`: `ActionCatalog.Get` now uses a dictionary lookup instead of a linear scan.
- `CRUNE.App/ViewModels/MainViewModel.cs`: cached per-row commands (`KeyboardBindingViewModel.RemoveCommand`, `ProfileSlotViewModel.SelectCommand`) to avoid allocating a new command per binding; preserved the startup `profiles.ini` load warning (`_startupConfigNotice`) so the malformed-config notice shown at startup is not overwritten by `"Input hooks ready."` after hooks initialize.
- `CRUNE.App/Services/MotionHelper.cs`: caches a single `UISettings` instance instead of constructing one per animation check.
- `CRUNE.App/Pages/ProfilesPage.xaml.cs`: bounds guard (`index is < 0 or >= 4`) in the remove-profile click handler before indexing `ProfileSlots`.
- `CRUNE.App/Windows/WindowController.cs`: handles `WM_SHOWWINDOW` to keep `_visible` in sync when the window is shown/hidden externally (e.g., a second launch restoring the hidden window), so the next F9 press hides instead of re-showing.
- No changes were made to `InputRemappingService`, native hook logic, `profiles.ini` format/path, theme service behavior, or page layouts.

## Verification results (final V9 candidate and release tree)

### Builds and tests

- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore`: **passed, 0 warnings, 0 errors**.
- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`: **passed, 0 warnings, 0 errors**.
- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: **27 passed, 0 failed, 0 skipped**.
- Release executable unchanged: `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`.

### Runtime UIAutomation verification (real running exe)

Script: `scripts/verification/m4-runtime-verify.ps1` (unchanged checks; no assertions weakened).

- **Debug: 78/78 passed** — log `%TEMP%\crune-verify\m4-verify-Debug.txt`.
- **Release: 78/78 passed** (with screenshots) — log `%TEMP%\crune-verify\m4-verify-Release.txt`.
- Matches the M4 baseline of 78/78 in both configurations; all five pages, Light/Dark/System switching and persistence, binding flows, profiles, Camera Flick snapping, narrow-window rendering, process survival, and crash-dump checks still pass.
- M5 screenshots reviewed (`m4-Release-*.png`, Release run 22:48–22:49): Overview/Mouse/Keyboard/Profiles/Settings in Dark/System, Overview/Settings in Light, and all five narrow (760×900) pages. Warm charcoal + orange glow, warm translucent cards, light warm paper theme, and single-column narrow layouts are cohesive and readable.

### M5 stability / edge-case audit

Script: `scripts/verification/m5-stability-audit.ps1` — **19/19 passed**; log `%TEMP%\crune-verify\m5-stability-audit.txt`:

- Missing `profiles.ini`/`ui-settings.json`: launches with default profile, responsive.
- Single instance: second launch exits while first runs; second launch restores hidden window.
- Close-to-tray (`WM_CLOSE`) hides the window while the process remains alive.
- Global hotkeys: F8/F9 registered without error; F8 pause/resume persists `Enabled` both ways; F9 hides/restores the window (tested with `PostMessage(WM_HOTKEY)` to exercise the registered-hotkey handler deterministically in the non-interactive test session; synthetic `keybd_event` does not trigger OS hotkeys in this host).
- Malformed `profiles.ini` + malformed `ui-settings.json`: app starts and stays responsive; skipped-setting warning remains visible after hook startup; valid values kept and active index clamped; file not destructively rewritten; malformed UI theme falls back to System.
- Rapid navigation across all five pages with window resizing: responsive.
- Rapid Light/Dark/System switching (12 switches): responsive, ends persisted as System.
- Rapid profile switching (6 switches): responsive, valid `ActiveProfileIndex` persisted.
- Repeated startup/shutdown (3 cycles): all succeed; no leftover CRUNE process.
- No new CRUNE crash dump during the audit.
- Additional F8 stress check: 20/20 rapid pause/resume toggles persisted in 29–66 ms each. One earlier transient audit failure on the second F8 toggle was not reproducible in stress or reruns; subsequent full audit passed 19/19.

### User data protection

- Backup: `%TEMP%\crune-verify\backup\` (and M4 backup `%TEMP%\crune-verify\backup\`).
- Final state checked after verification: `%APPDATA%\CRUNE\profiles.ini` and `%LOCALAPPDATA%\CRUNE\ui-settings.json` match the baseline backup hashes; `AppsUseLightTheme`/`SystemUsesLightTheme` = `0/0`; no recent CRUNE crash dumps; 0 CRUNE processes running.

## Known limitations / not covered in this pass

- 150%/200% DPI visual pass and minimum-window-size audit beyond the 760×900 capture were not re-run on M5.
- Live OS pointer-speed/scroll-lines writes were not deliberately exercised against the real system values (controls verified present and unchanged backend).
- Real physical mouse/keyboard input-hook remapping injection was not exercised end-to-end; hook startup/stop was exercised via F8 pause/resume and repeated startup/shutdown with no crash dumps.
- Tray icon context-menu clicks and Exit menu were not automated; close-to-tray, single-instance restore, and F8/F9 hotkey messages were verified.
- F8/F9 were verified by posting `WM_HOTKEY` to the running window (the handler path Windows uses after `RegisterHotKey`), not by physical key presses; registration errors were confirmed absent.
- Live Windows theme flip while System is selected was not toggled externally during M5; System preference persistence and rendering against the current (dark) Windows theme were verified.
- The verification scripts are now tracked in `scripts/verification/`; their hardcoded development-machine paths were removed before committing.

## Files added or changed in the M4/M5 commit (`1ba1431`)

**Modified application files (18):**
- `CRUNE.App/App.xaml`
- `CRUNE.App/MainWindow.xaml`
- `CRUNE.App/MainWindow.xaml.cs`
- `CRUNE.App/Pages/KeyboardPage.xaml`
- `CRUNE.App/Pages/KeyboardPage.xaml.cs`
- `CRUNE.App/Pages/MousePage.xaml`
- `CRUNE.App/Pages/MousePage.xaml.cs`
- `CRUNE.App/Pages/OverviewPage.xaml`
- `CRUNE.App/Pages/OverviewPage.xaml.cs`
- `CRUNE.App/Pages/ProfilesPage.xaml`
- `CRUNE.App/Pages/ProfilesPage.xaml.cs`
- `CRUNE.App/Pages/SpeedPage.xaml`
- `CRUNE.App/Pages/SpeedPage.xaml.cs`
- `CRUNE.App/Services/MotionHelper.cs`
- `CRUNE.App/Themes/Theme.xaml`
- `CRUNE.App/ViewModels/MainViewModel.cs`
- `CRUNE.App/Windows/WindowController.cs`
- `CRUNE.Core/Configuration/BindConfig.cs`

**Added application file (1):**
- `CRUNE.App/Services/BooleanToVisibilityConverter.cs`

**Documentation and verification scripts added/updated for M4–M5:**
- `Documentation/V9_PROGRESS.md`
- `Documentation/V9_REDESIGN_PLAN.md`
- `Documentation/M4_HANDOFF.md` (new)
- `Documentation/M5_HANDOFF.md` (new)
- `scripts/verification/crune-ui-helpers.ps1` (new)
- `scripts/verification/m4-runtime-verify.ps1` (new)
- `scripts/verification/m5-stability-audit.ps1` (new)

## Release completion

1. M4/M5 changes were committed as `1ba1431`; M3 history was not rewritten.
2. Debug/Release builds, Release unit tests, the 78-check UIAutomation suite in both configurations, and the 19-check stability audit passed on the committed candidate.
3. `v9-ui-redesign` and `v9-stable` were fast-forward pushed without force; `v9-m3-wip-backup` and historical branches were left unchanged.
4. Final documentation was updated, and the release was merged into `main` through the pull-request process with a normal fast-forward merge.
5. Tag `v9.0.0` and the GitHub release were created only after `main` was verified.
6. Optional manual checks for a particular environment remain: 150%/200% DPI, live OS pointer/scroll writes, physical hook injection, and tray-menu clicks.
