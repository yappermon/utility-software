# CRUNE V9 Milestone 5 — Handoff Checkpoint

## Status

**Milestone 5 (Warm Liquid Glass identity, stability audit, release verification, and handoff) is complete. Historical checkpoint written before the combined M4/M5 commit; the final work was committed in `1ba1431` and released as `v9.0.0`. See `Documentation/V9_STABLE_RELEASE.md` for final release status.**

No commit, push, reset, revert, clean, or branch switch was performed during M5. No backend rewrite, new dependency, or new project was added.

## Git state

- Branch: `v9-ui-redesign`
- HEAD: `9e2c50490a6e2a6e30d22d2faba443f6e2dba8e4` (Milestone 3: "V9 Milestone 3: Complete theme system, Liquid Glass polish, and component parity")
- M4 and M5 work is saved in the working tree, unstaged and uncommitted.
- Local branches unchanged: `v9-stable` = `9e2c504`, `v9-ui-redesign` = `9e2c504`, `v9-m3-wip-backup` = `5ef780b`.
- Remote refs untouched (last confirmed `origin/v9-ui-redesign` = `a0ec17b`).
- `main`, V7/V8 branches, and `v8-winui-migration` were not touched.

## Implementation summary

### Visual changes — Warm Liquid Glass

All app colors were already centralized in `CRUNE.App/Themes/Theme.xaml`, so the visual identity was applied through the three theme dictionaries plus a shell ambient layer, without rebuilding pages or changing their hierarchy/layout/navigation/functionality.

- **Dark (`Default`):** charcoal/near-black surfaces (`#101010`/`#151515`/`#202020`/`#292321`), warm translucent window/sidebar/footer/glass surfaces and strokes, warm-grey secondary text, orange/amber/gold accent family (`#FF6A1A`/`#FF861F`/`#FF9B35`/`#FFC36A`) for decorative accents (`AccentGradientBrush`, glow, hero stroke, readout text), deeper orange gradient stops with white text on filled controls (selected nav, primary buttons, selected segments), and orange `SystemAccentColor*` shades so stock WinUI sliders/toggles/focus match.
- **Light:** warm cream/vanilla paper surfaces, warm translucent cards/sidebar/footer, deep orange accent (`AccentBrush=#B4460C`), white text on filled orange controls; all pages readable with the same warm identity.
- **HighContrast:** preserved system contrast palette and added all new keys (`HeroStrokeBrush` = `#FFFFFF`, ambient glow brushes transparent).
- Added compiled `RadialGradientBrush` resources `AmbientGlowPrimaryBrush`/`AmbientGlowSecondaryBrush` and `HeroStrokeBrush` to all three dictionaries.
- Added non-hit-testable `AmbientBackdrop` in `MainWindow.xaml` with three soft ellipses behind shell/content so translucent warm surfaces show restrained amber glow. Final opacity (softened after the first preview): Dark primary `#4A`, secondary `#2A`; Light primary `#2E`, secondary `#24`.
- Overview and Keyboard hero borders use `HeroStrokeBrush`; Mouse, Profiles, and Settings inherit the shared palette/styles with no layout changes.
- No page-specific colors were introduced; all theme references resolve through the shared dictionaries.

### Architecture and stability changes

- No architectural changes to backend, input hooks, `InputRemappingService`, `SendInput`, `profiles.ini` format/path, theme persistence, executable identity/path, or ViewModel operations. Stack remains C# / .NET 10 / WinUI 3 (Windows App SDK 1.8).
- **`CRUNE.Core/Configuration/BindConfig.cs`:** `ActionCatalog.Get` uses a dictionary lookup instead of a linear scan.
- **`CRUNE.App/ViewModels/MainViewModel.cs`:** cached per-row commands (`KeyboardBindingViewModel.RemoveCommand`, `ProfileSlotViewModel.SelectCommand`) to avoid per-binding command allocation; preserved the startup `profiles.ini` load warning (`_startupConfigNotice`) so malformed-config warnings are not overwritten by `"Input hooks ready."` after hooks initialize.
- **`CRUNE.App/Services/MotionHelper.cs`:** caches a single `UISettings` instance instead of constructing one per animation-preference check.
- **`CRUNE.App/Pages/ProfilesPage.xaml.cs`:** bounds guard (`index is < 0 or >= 4`) in the remove-profile click handler before indexing `ProfileSlots`.
- **`CRUNE.App/Windows/WindowController.cs`:** handles `WM_SHOWWINDOW` to keep `_visible` in sync when the window is shown/hidden externally (e.g., a second launch restoring the hidden window), so the next F9 press hides instead of re-showing.

### M5 files (delta on top of M4)

Visual:
- `CRUNE.App/Themes/Theme.xaml` — Warm Liquid Glass Dark/Light/HighContrast dictionaries, radial glow/hero brushes, orange `SystemAccentColor*` shades.
- `CRUNE.App/MainWindow.xaml` — `AmbientBackdrop` glow layer.
- `CRUNE.App/Pages/OverviewPage.xaml`, `CRUNE.App/Pages/KeyboardPage.xaml` — hero border uses `HeroStrokeBrush`.

Stability audit:
- `CRUNE.Core/Configuration/BindConfig.cs`
- `CRUNE.App/ViewModels/MainViewModel.cs`
- `CRUNE.App/Services/MotionHelper.cs`
- `CRUNE.App/Pages/ProfilesPage.xaml.cs`
- `CRUNE.App/Windows/WindowController.cs`

Documentation:
- `Documentation/V9_PROGRESS.md` (updated)
- `Documentation/V9_REDESIGN_PLAN.md` (updated)
- `Documentation/M5_HANDOFF.md` (new, this file)

The complete working tree also still carries the M4 changes listed in `Documentation/M4_HANDOFF.md` and `Documentation/V9_PROGRESS.md`.

## Functional, build, and test results (final M5 working-tree state)

### Builds

- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore` — **succeeded, 0 warnings, 0 errors**.
- `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore` — **succeeded, 0 warnings, 0 errors**.
- Release executable unchanged: `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`.

### Unit tests

- `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore` — **27 passed, 0 failed, 0 skipped** (unchanged from M4; no tests weakened or removed).

### UIAutomation suite (real running exe)

Script: `scripts/verification/m4-runtime-verify.ps1` (existing M4 78-check suite, unchanged assertions).

- **Debug: 78/78 passed** — log `%TEMP%\crune-verify\m4-verify-Debug.txt`.
- **Release: 78/78 passed** with screenshots — log `%TEMP%\crune-verify\m4-verify-Release.txt`.
- Matches the M4 baseline (78/78 Debug, 78/78 Release, 27/27 unit tests). Coverage includes all five destinations, Light/Dark/System switching and persistence, mouse BindingSelector/sliders/Camera Flick snapping, keyboard capture/search/assign/remove, profile switch/remove/create/reset, pointer/device content, narrow-window rendering on all five pages, process survival, and no new crash dumps.

### M5 stability / edge-case audit

Script: `scripts/verification/m5-stability-audit.ps1` — **19/19 passed**; log `%TEMP%\crune-verify\m5-stability-audit.txt`.

- Missing `profiles.ini`/`ui-settings.json`: launches with default profile, responsive.
- Single instance: second launch exits while first runs; second launch restores hidden window.
- Close-to-tray (`WM_CLOSE`): window hides while process stays alive.
- Global hotkeys: F8/F9 registered without error; F8 pause/resume persists `Enabled` both ways; F9 hides/restores window. Test posts `WM_HOTKEY` to the running window (the message Windows delivers after `RegisterHotKey`), because synthetic `keybd_event` does not trigger registered hotkeys in this background/non-interactive test session.
- Malformed `profiles.ini` + malformed `ui-settings.json`: app starts and stays responsive; skipped-setting warning remains visible after hook startup; valid values kept and active index clamped; file not destructively rewritten on load; malformed UI theme falls back to System.
- Rapid navigation across all five pages with window resizing: responsive.
- Rapid Light/Dark/System switching (12 switches): responsive; ends persisted as System.
- Rapid profile switching (6 switches): responsive; valid `ActiveProfileIndex` persisted.
- Repeated startup/shutdown (3 cycles): succeed; no leftover CRUNE process.
- No new CRUNE crash dump during audit.
- Additional ad-hoc F8 stress check: 20/20 rapid pause/resume toggles persisted in 29–66 ms each. One earlier transient audit failure on the second F8 toggle did not reproduce in stress or reruns; full audit passed 19/19.
- Test-script corrections made during the audit (the scripts are now tracked under `scripts/verification/`): use `PostMessage(WM_HOTKEY)` for hotkeys; treat missing `profiles.ini` as default `Enabled=true`; allow CRLF in `ActiveProfileIndex` regex. No app assertions were weakened.

### Screenshot review

Reviewed fresh Release captures from the final build (`%TEMP%\crune-verify\screenshots\m4-Release-*.png`, 22:48–22:49):

- Dark/System: Overview, Mouse, Keyboard, Profiles, Settings — charcoal surfaces, restrained warm amber glow, warm translucent cards, orange selected nav/sliders/toggles/CTA, readable secondary text.
- Light: Overview, Settings — warm cream/vanilla paper, light translucent cards, deep orange accents/controls, readable.
- Narrow (760×900): all five pages stack cleanly in single column; no clipped primary controls; responsive switching remains code-behind width-based (M4 behavior preserved).
- M5 preview captures also exist as `m5-preview-*.png`; final glow opacity was verified in the Release captures above.

### User data and environment state

- Backup/restore directory: `%TEMP%\crune-verify\backup\` (contains baseline `profiles.ini` and `ui-settings.json`). M4 backup remains at `%TEMP%\crune-verify\backup\`.
- Final checks after verification:
  - `%APPDATA%\CRUNE\profiles.ini` matches baseline backup hash.
  - `%LOCALAPPDATA%\CRUNE\ui-settings.json` matches baseline backup hash.
  - Registry `AppsUseLightTheme`/`SystemUsesLightTheme` = `0/0`.
  - No recent `CRUNE*.dmp` crash dumps in `%LOCALAPPDATA%\CrashDumps`.
  - 0 CRUNE processes running.

## Limitations / not covered in this pass

- 150%/200% DPI visual pass and minimum-window-size audit beyond the 760×900 capture were not re-run on M5.
- Live OS pointer-speed / scroll-lines writes were not exercised against real system values (controls verified present; backend unchanged).
- Real physical mouse/keyboard input-hook remapping injection was not exercised end-to-end; hook startup/stop was exercised via F8 pause/resume and repeated startup/shutdown with no crash dumps.
- Tray icon context-menu clicks and the Exit menu item were not automated; close-to-tray, single-instance restore, and F8/F9 handler messages were verified.
- F8/F9 were verified via `WM_HOTKEY` message posting (handler path) rather than physical key presses; registration failure messages were confirmed absent.
- Live external Windows theme flip while System is selected was not re-toggled in this pass; System persistence and rendering against the current dark Windows theme were verified.
- Previous M4 limitations still apply where not re-tested here (they are optional manual release checks, not regressions).

## Final git status (expected after this file is added)

```
 M CRUNE.App/App.xaml
 M CRUNE.App/MainWindow.xaml
 M CRUNE.App/MainWindow.xaml.cs
 M CRUNE.App/Pages/KeyboardPage.xaml
 M CRUNE.App/Pages/KeyboardPage.xaml.cs
 M CRUNE.App/Pages/MousePage.xaml
 M CRUNE.App/Pages/MousePage.xaml.cs
 M CRUNE.App/Pages/OverviewPage.xaml
 M CRUNE.App/Pages/OverviewPage.xaml.cs
 M CRUNE.App/Pages/ProfilesPage.xaml
 M CRUNE.App/Pages/ProfilesPage.xaml.cs
 M CRUNE.App/Pages/SpeedPage.xaml
 M CRUNE.App/Pages/SpeedPage.xaml.cs
 M CRUNE.App/Services/MotionHelper.cs
 M CRUNE.App/Themes/Theme.xaml
 M CRUNE.App/ViewModels/MainViewModel.cs
 M CRUNE.App/Windows/WindowController.cs
 M CRUNE.Core/Configuration/BindConfig.cs
 M Documentation/V9_PROGRESS.md
 M Documentation/V9_REDESIGN_PLAN.md
?? CRUNE.App/Services/BooleanToVisibilityConverter.cs
?? Documentation/M4_HANDOFF.md
?? Documentation/M5_HANDOFF.md
```

- Modified: 18 application/core files, 2 documentation files.
- Untracked: 1 application file (`BooleanToVisibilityConverter.cs`), 2 documentation files (`M4_HANDOFF.md`, `M5_HANDOFF.md`).
- No staged changes, no commits, no branch changes, no pushes.

## Exact next steps for release

1. **Review (no approval needed):** inspect `git status`, `git diff`, the M5 screenshots (`m4-Release-*.png`), `Documentation/V9_PROGRESS.md`, and this handoff.
2. **Obtain explicit approval** before any git write. Then, on branch `v9-ui-redesign`:
   - Stage the 18 modified app/core files, `CRUNE.App/Services/BooleanToVisibilityConverter.cs`, and the four documentation files (`V9_PROGRESS.md`, `V9_REDESIGN_PLAN.md`, `M4_HANDOFF.md`, `M5_HANDOFF.md`).
   - Create the M4/M5 local commit (single combined commit is simplest given the combined working tree; split only with explicit instruction), e.g. message: `V9 Milestones 4-5: complete pages, Warm Liquid Glass theme, stability audit, verification`.
   - Do **not** push unless push is separately/explicitly approved. If approved: `git push origin v9-ui-redesign`.
3. **Re-verify if anything changes** (optional, ~10 minutes total):
   - `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Debug --no-restore`
   - `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`
   - `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`
   - `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verification/m4-runtime-verify.ps1 -Label Release -Screenshots`
   - `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verification/m5-stability-audit.ps1`
   - Confirm user data hash-match and 0 CRUNE processes afterwards.
4. **Optional manual release sign-off** if required by the release owner: 150%/200% DPI visual check, live OS pointer/scroll change test, physical input-hook remap test, tray menu/Exit click test.
5. **Release artifact:** existing output path remains `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`; no packaging/publish step was changed in M5.
