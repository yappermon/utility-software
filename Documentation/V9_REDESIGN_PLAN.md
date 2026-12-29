# CRUNE V9 UI Redesign Plan

## 1. Verified Baseline

- Branch: `v9-ui-redesign`, created from `v8-winui-migration` commit `c0e6808`.
- Local and remote `v8-winui-migration`, `main`, `v7-update`, and `backup/v7-before-v8` remain unchanged.
- Baseline verification on this branch:
  - `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: **12 passed, 0 failed** at baseline; **27 passed, 0 failed** after Milestone 2/3 UI preference tests were added.
  - `dotnet build CRUNE.App\CRUNE.App.csproj --configuration Release --no-restore`: **0 warnings, 0 errors**.
- Output location is unchanged: `CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe`.
- V9 keeps the existing C#, .NET 10, WinUI 3 / Windows App SDK 1.8 and XAML stack.

## 2. Existing Application Inventory

| Area | What exists today | V9 destination |
| --- | --- | --- |
| Remap state | Sidebar toggle, active profile, status message, F8/F9 hints | Shell status area and Overview |
| Mouse buttons | Five bindings: Left, Right, Middle, Side 1, Side 2; full action catalog | Mouse |
| Click timing | Per-profile multi-click delay and rapid-click interval, 1-200 ms | Mouse |
| Mouse movement calibration | Flick angle (30-360 degrees, 30-degree steps) and counts per 360, with Left/Right actions assignable to mouse and keyboard inputs | Mouse, under an advanced mouse-movement section (see review item below) |
| Keyboard | Key capture (Esc cancels, F8/F9 reserved), search, action selection, remove; Default removes the binding | Keyboard |
| Profiles | Four fixed V7-compatible slots; select, create, remove with confirmation, reset active profile | Profiles |
| Windows pointer settings | Pointer speed 1-20, scroll lines 1-10, Enhance pointer precision, reset to 10/3/off | Settings |
| Device and storage | Compatibility note, optional Kreo Harpy launcher, `profiles.ini` path and format note | Settings (moved from Profiles and finalized in Milestone 4) |
| Appearance | No theme preference exists at baseline; UI is dark-only | New Appearance section in Settings |

### Baseline UI and implementation constraints

- At baseline, `Themes/Theme.xaml` was a single hard-coded dark palette with neon lime/orange accents. Some colours were also inline in `MainWindow.xaml`, and active navigation brushes were assigned in code-behind.
- At baseline, pages were recreated through `Frame.Navigate` on every navigation. The shell duplicated page titles in the top bar, used a 238 px sidebar that animated dependent layout width, and set active navigation colours imperatively.
- Controls relied mostly on default WinUI styling with only a few custom button/card styles. There was no shared typography, spacing, iconography, setting-row, status-badge, or empty-state system.
- `MainViewModel` owns loading, saving, input service updates, profile operations, keyboard capture, pointer settings, and navigation page data context. Profile removal uses an in-app `ContentDialog`.
- `CRUNE.Core` owns `BindConfig`, `ActionCatalog`, `IniConfigurationStore`, `CameraFlickCalculator`, `InputRemappingService`, and `WindowsSystemSettings`. These are backend/persistence contracts and will not be rewritten.
- `WindowController` owns tray integration, F8/F9 hotkeys, close-to-tray, and single-instance restore. `Program.cs` owns the single-instance mutex and WinUI startup.
- `profiles.ini` must remain V7/V8-compatible. Theme preference cannot be added to it without changing that format, so it uses a separate UI-preferences file.

### Review item: "camera" wording versus existing functionality

V8 does contain a `CameraPage` and tested `CameraFlick` actions, but they are **game mouse-look macros**, not webcam or camera-device settings. The two calibration values are real saved functionality used by the existing mouse and keyboard actions.

Resolution implemented in Milestone 3: the Camera navigation item and Camera page were removed from the V9 UI, the existing flick actions and saved fields/behaviour were preserved, and the two calibration controls were placed in the Mouse page under **Advanced -> Mouse movement**.

## 3. Design Direction

- **Character:** quiet, precise Windows desktop utility with a Warm Liquid Glass identity: layered warm translucent surfaces over a soft charcoal/amber ambient glow, clear hierarchy, moderate radii, generous but not empty spacing. *(Palette finalized in Milestone 5; supersedes the original blue-tinted direction.)*
- **Palette (final — Warm Liquid Glass):** charcoal/near-black Dark surfaces (`#101010`/`#151515`/`#202020`/`#292321`), translucent warm glass surfaces/strokes, warm-grey secondary text, orange/amber/gold accent family (`#FF6A1A`/`#FF861F`/`#FF9B35`/`#FFC36A`) for decorative accents (`AccentGradientBrush`, glow, hero stroke, readouts), deeper orange gradient stops with white text on filled warm-gradient controls (selected navigation, primary buttons, selected segments), and orange `SystemAccentColor*` shades so stock WinUI controls match. Light theme uses warm cream/vanilla paper surfaces with deep orange accents (`AccentBrush=#B4460C`). HighContrast keeps the system contrast palette. Restrained glow only; red remains reserved for destructive actions; accent/text pairs are checked for contrast in both Light and Dark.
- **Geometry and spacing:** 4/8 px spacing scale, 6-12 px control radii, 10-14 px cards/dialogs, 14-20 px card padding, 1 px glass strokes, shadows only on floating elements such as dialogs/flyouts.
- **Typography:** Windows-native Segoe UI family with a clear scale: page title 26, section title 16, body 13-14, secondary/caption 11-12; semibold used sparingly; no letter-spaced all-caps micro labels.
- **Icons:** one icon system (Segoe Fluent/MDL2 glyphs with Windows 10 fallback), consistent 16-20 px sizing.
- **Motion:** short 120-180 ms opacity/translation transitions for navigation hover/selection, flyouts, and dialogs (for example a 140 ms navigation hover fade); respect the system animation setting; no layout-thrashing dependent animations.
- **Layout:** content uses the available width with sensible maximums and responsive reflow; controls remain comfortable at 100%, 150%, and 200% DPI.

## 4. Shared Design System

Implemented and extended under `CRUNE.App`:

- `Themes/Theme.xaml`: Light, Dark (`Default`), and HighContrast theme dictionaries; shared warm glass surface/stroke/accent/navigation brushes; `HeroStrokeBrush`, `AmbientGlowPrimaryBrush`, and `AmbientGlowSecondaryBrush` (compiled radial gradients); typography, spacing, radius, and icon resources. Theme-dependent brushes use `ThemeResource`, not `StaticResource`. All app colors remain centralized here; pages do not carry inline palettes.
- Shell ambient layer: `MainWindow.xaml` adds a non-hit-testable `AmbientBackdrop` grid with three soft ellipses behind the translucent shell/content so the warm charcoal (Dark) or cream (Light) surfaces pick up restrained amber glow without affecting layout or input.
- Shell components: custom title bar with native-caption fallback, navigation item style with animated hover overlay, status/remap footer, page host.
- Reusable content components: page header, section header, glass card/row card, binding selector, segmented control, status pills, readout badges, buttons, flyout presenter.
- Shared button/control styles: primary, secondary, quiet/subtle, danger, icon-only, `ActionChipStyle`, `SegmentRadioButtonStyle`, `BindingSelectorButtonStyle`, `GlassFlyoutPresenterStyle`; consistent focus, hover, pressed, and disabled states.
- Controls remain standard WinUI controls (`RadioButton`, `Slider`, `ToggleSwitch`, `TextBox`, `ContentDialog`, `Flyout`) restyled through shared resources rather than reimplemented wholesale.

## 5. Theme System

- `System`, `Light`, and `Dark` preferences with **System** as the default; index order is System=0, Light=1, Dark=2.
- Theme is applied at the window root (`ElementTheme`) so changes take effect immediately without restarting. System mode follows Windows theme changes live through `ThemeService` / `UISettings`.
- Preference is stored in a separate UI file, `%LOCALAPPDATA%\CRUNE\ui-settings.json`, with safe load/save and fallback to System on missing or invalid/malformed data. `profiles.ini` is not touched.
- `ThemePalette` resolves merged-dictionary title-bar colors for Dark/Light so window caption colors follow the active theme.
- `SystemAccentColor*` keys live inside the theme dictionaries; top-level `<Color>` resources outside dictionaries break this project's XAML compiler and must be avoided.
- Do not duplicate page XAML under `Controls/`; a stray duplicate `CRUNE.App/Controls/SpeedPage.xaml` was the cause of the Milestone 3 Settings crash and has been removed.

## 6. Application Shell and Navigation

- Final navigation, in order: **Overview, Mouse, Keyboard, Profiles, Settings**.
- Compact expanded sidebar with a collapse toggle; selected, hover, pressed, focus, and disabled visual states are declared in `NavItemStyle` rather than assigned imperatively. Navigation hover uses an opacity transition on an overlay brush.
- Remap status, active profile, pause/resume toggle, and F8/F9 hints are visible in the shell footer; remap toggles use the existing gated `SetEnabledAsync` flow.
- Pages are cached with `NavigationCacheMode="Required"`; navigation remembers the selected page and avoids duplicate event subscriptions.
- Starts on **Overview**; preserves the existing window icon, product name, executable/project identity, single-instance behaviour, tray lifecycle, and F8/F9 handlers.
- `MainWindow` remains responsible for wiring `InputRemappingService` and `WindowController`; hook, tray, and hotkey logic stay out of pages.

## 7. Page Plans

### Overview

- Show real state only: active profile, remapping active/paused status, latest status/warning, and the remap toggle.
- Provide quick navigation to Mouse, Keyboard, and Profiles.
- Show a compact live summary of the five mouse-button assignments and the current keyboard bindings (derived from the active profile), plus keyboard shortcut hints.
- No invented statistics, charts, fake device data, or decorative cards.
- **Status:** refined in Milestone 4: current-workspace hero with real active-profile, remap, and latest-status state; clickable Mouse/Keyboard assignment summaries with live bindings and empty states; quick navigation to Mouse, Keyboard, and Profiles; responsive stacking below 560 px content width.

### Mouse

- Five clear binding rows/cards with mouse-button label, an accessible action picker from the existing `ActionCatalog`, and selection summaries.
- Dedicated **Click timing** section for multi-click delay and rapid-click interval, preserving existing ranges, 1 ms steps, bindings, and save behaviour.
- Existing mouse-movement calibration placed in an advanced/disclosed section, preserving angle snapping, counts bounds, and all CameraFlick action values.
- Show status/error feedback from the existing ViewModel; no invented test buttons or sensitivity features.
- **Status:** implemented in Milestone 3, including the reusable `BindingSelector` flyout, keyboard navigation, immediate `profiles.ini` persistence, and 30-degree/25-count normalization for Camera Flick controls. Refined in Milestone 4 with row cards/keycap badges, click-timing readout cards, and a template-based Advanced disclosure preserving Camera Flick under Mouse movement; binding rows stack selectors below 500 px row width.

### Keyboard

- Prominent **Add key binding** action with existing capture state text and Escape/F8/F9 rules.
- Search box bound to `KeyboardSearch`; clear result list showing key cap, action picker, and Remove; empty state for no bindings and no search matches.
- Preserve `Page_KeyDown` capture, focus handling, `Default` removing a binding, and all Fire Key press-hold/release behaviour in the unchanged input service.
- Keep the page keyboard-accessible and avoid triggering capture from unrelated navigation shortcuts.
- **Status:** implemented in Milestone 3 with `BindingSelector`, immediate persistence, reload, search filtering, Esc capture cancel, and Default/Remove removal verified. Refined in Milestone 4 with capture hero, saved-bindings count pill, search box, keycap/action rows, empty and no-match states, and responsive header/row stacking; capture handlers unchanged.

### Profiles

- Four fixed slot cards in a balanced responsive grid showing name, Active/Saved/Empty state, and Use/Remove actions. Remove continues to use the existing confirmation dialog.
- Create-profile field/button and Reset active profile with existing validation and status messages.
- Keep profile names, slot indices, INI format, active selection, and save calls unchanged.
- Device compatibility and optional software links were moved from Profiles to **Settings → Device & storage** in Milestone 4, leaving Profiles focused on profile management.
- **Status:** refined in Milestone 4 with four slot cards (ACTIVE/SAVED/EMPTY badges, Use profile and Remove actions using the existing confirmation dialog), Create/Reset cards with Enter-key create support, responsive 560 px stacking and 300 px minimum slot width, and verified full/empty slot flows.

### Settings

- **Appearance:** System / Light / Dark selection; applies immediately and persists in UI preferences.
- **Pointer and scrolling:** Windows pointer speed, scroll lines, Enhance pointer precision, and Reset to standard values, with a clear "changes Windows settings globally" note.
- **Device and storage:** keyboard compatibility note, optional Open Kreo Harpy software, and the existing `profiles.ini` path/format explanation (placement pending Milestone 4 decision above).
- No new settings without real implementations.
- **Status:** Appearance and pointer/scrolling controls are implemented and verified in Milestone 3. Refined in Milestone 4 with the Appearance summary/theme-file path, pointer/scroll slider cards, precision toggle and reset row, and the Device & storage card (keyboard compatibility, Open Kreo Harpy software, `profiles.ini` path/format notes); grids and headers stack below 560 px.

## 8. Architecture Guardrails

- **Unchanged:** `CRUNE.Core` input hooks, `SendInput`, `InputRemappingService`, action catalog, camera-flick calculator, Windows pointer APIs, `BindConfig`, `IniConfigurationStore`, `profiles.ini` format/path, executable output path, icon/logo, and single-instance/tray/hotkey lifecycle.
- **App-side additions:** UI theme resources, shell/navigation host, reusable controls, a theme preference service/store, small read-only ViewModel projections for Overview, and page-level view code.
- Preserve existing public ViewModel operations and their save/update order; add UI state without bypassing them.
- Unsubscribe window/page events and avoid holding references to navigated-away pages; no timers, expensive effects, or blocking calls on the UI thread.

## 9. Milestones

1. **Milestone 1 — Inspection and plan:** this document; no application/UI changes. **Status: complete.**
2. **Milestone 2 — Design system and shell:** shared tokens/styles/components, custom title bar, cached navigation shell with the five destinations, status footer, and base Liquid Glass shell. **Status: complete at `a0ec17b`; the original M2 stable fallback was superseded by the completed V9 release.**
3. **Milestone 3 — Theme system, Liquid Glass polish, and component parity:** Light/Dark/System theme dictionaries with immediate switching, live System-theme following, separate preference persistence, title-bar integration; reusable `BindingSelector` flyout with category segments and keyboard support; Camera Flick calibration relocated to Mouse -> Advanced -> Mouse movement with verified snapping and persistence; animated navigation/dashboard hover polish; resolution of the Settings crash (duplicate page XAML removed) and removal of temporary crash diagnostics. **Status: complete at `9e2c504`; preserved in the final V9 history without rewriting M3.**
4. **Milestone 4 — Page completion and remaining polish:** deeper page-level completion against Section 7, including Overview real-state assignment summaries/quick navigation, final device/storage placement decision (moved to Settings), keyboard/search and profile management polish, and page-level empty/error/responsive states. **Status: complete and committed in `1ba1431` as part of the final V9 release.** Debug/Release builds 0 warnings/0 errors; 27 Release tests passed; UIAutomation suite 78/78 passed in both Debug and Release. See `Documentation/V9_PROGRESS.md` and `Documentation/M4_HANDOFF.md`.
5. **Milestone 5 — Release verification and handoff:** Warm Liquid Glass visual pass (all three theme dictionaries + shell ambient glow + hero strokes), stability/edge-case audit with targeted fixes, clean Debug/Release builds, 27/27 Release tests, full 78/78 UIAutomation suite in Debug and Release, 19/19 stability audit, screenshot review, documentation review, and handoff. **Status: complete and committed in `1ba1431`; released as `v9.0.0` after verification of `main`.** See `Documentation/V9_PROGRESS.md`, `Documentation/M5_HANDOFF.md`, and `Documentation/V9_STABLE_RELEASE.md`.

Each milestone is built and tested before its own commit; commits are pushed only after verification and explicit approval. The final V9 release was verified on `v9-ui-redesign` and then fast-forwarded through `v9-stable` into `main` via a pull request. No milestone modified `v8-winui-migration` or V7/V8 backup branches.

## 10. Verification Strategy

- **Automated:** all 27 xUnit tests (12 baseline + 15 UI preference store tests) must pass; add focused tests only where new UI logic is isolated and testable without real input injection.
- **Build:** Debug and Release builds must complete with 0 errors and 0 warnings; verify the executable remains at the existing path.
- **Runtime UI verification:** use UIAutomation against the running app, backing up and restoring `%APPDATA%\CRUNE\profiles.ini` and `%LOCALAPPDATA%\CRUNE\ui-settings.json` around tests.
- **Manual desktop checks:**
  - All five navigation destinations, cached navigation, keyboard access, hover motion, and repeated switching.
  - Dark, Light, and System themes; live system-theme changes; immediate in-app switching; restart persistence; missing/invalid JSON fallback; dialogs/flyouts in both themes.
  - Every mouse button, action category, delay value, keyboard capture/search/remove rule, profile operation, pointer setting/reset, and status/error path.
  - Fire Key press/hold/release and rapid-click cancellation on the unchanged input service.
  - Tray restore, close-to-tray, F8/F9, single-instance restore, and clean Exit.
  - Layout at 100%, 150%, and 200% DPI and at the minimum window size.
  - `profiles.ini` round-trip unchanged; separate UI preference file created/updated without touching profiles.
- **M5 verification outcome:** Debug/Release builds 0 warnings/0 errors; 27/27 Release tests; 78/78 UIA checks in both Debug and Release; 19/19 M5 stability audit (missing config, single-instance restore, close-to-tray, F8/F9 handlers, malformed config/UI settings, rapid navigation/resize/theme/profile switching, repeated startup/shutdown, no crash dumps); Release screenshots reviewed for wide/narrow layouts and Light/Dark/System; user config/registry restored and hash-verified. Still open as optional manual sign-off: 150%/200% DPI visual pass, live OS pointer/scroll writes, physical input-hook injection, and tray-menu click automation.
