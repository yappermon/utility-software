# CRUNE V9 UI Redesign Plan

## 1. Verified Baseline

- Branch: `v9-ui-redesign`, created from `v8-winui-migration` commit `c0e6808`.
- Local and remote `v8-winui-migration`, `main`, `v7-update`, and `backup/v7-before-v8` remain unchanged.
- Baseline verification on this branch:
  - `dotnet test CRUNE.Tests\CRUNE.Tests.csproj --configuration Release --no-restore`: **12 passed, 0 failed**.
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
| Device and storage | Compatibility note, optional Kreo Harpy launcher, `profiles.ini` path and format note | Settings, under device and storage |
| Appearance | No theme preference exists; UI is dark-only | New Appearance section in Settings |

### Current UI and implementation constraints

- `Themes/Theme.xaml` is a single hard-coded dark palette with neon lime/orange accents. Some colours are also inline in `MainWindow.xaml`, and active navigation brushes are assigned in code-behind.
- Pages are recreated through `Frame.Navigate` on every navigation. The shell duplicates page titles in the top bar, uses a 238 px sidebar that animates dependent layout width, and sets active navigation colours imperatively.
- Controls rely mostly on default WinUI styling with only a few custom button/card styles. There is no shared typography, spacing, iconography, setting-row, status-badge, or empty-state system.
- `MainViewModel` owns loading, saving, input service updates, profile operations, keyboard capture, pointer settings, and navigation page data context. Profile removal uses an in-app `ContentDialog`.
- `CRUNE.Core` owns `BindConfig`, `ActionCatalog`, `IniConfigurationStore`, `CameraFlickCalculator`, `InputRemappingService`, and `WindowsSystemSettings`. These are backend/persistence contracts and will not be rewritten.
- `WindowController` owns tray integration, F8/F9 hotkeys, close-to-tray, and single-instance restore. `Program.cs` owns the single-instance mutex and WinUI startup.
- `profiles.ini` must remain V7/V8-compatible. Theme preference cannot be added to it without changing that format, so it will use a separate UI-preferences file.

### Review item: "camera" wording versus existing functionality

V8 does contain a `CameraPage` and tested `CameraFlick` actions, but they are **game mouse-look macros**, not webcam or camera-device settings. The two calibration values are real saved functionality used by the existing mouse and keyboard actions.

Recommended resolution: remove the Camera navigation item and Camera page from the V9 UI, preserve the existing flick actions and saved fields/behaviour, and place the two calibration controls in the Mouse page under **Mouse movement** (for example, "Turn angle" and "Counts per 360°"). If "no camera controls" is intended to remove this feature entirely, that would delete existing working functionality and is outside a UI-only redesign; please confirm before Milestone 5.

## 3. Design Direction

- **Character:** quiet, precise Windows desktop utility; neutral layered surfaces, restrained blue accent, clear hierarchy, moderate radii, generous but not empty spacing.
- **Palette:** neutral canvas/surface/raised/border/text/muted tokens; one blue accent family; red reserved for destructive actions. No gradients, neon, glow, or decorative charts. Accent and text pairs will be contrast-checked for AA in both themes.
- **Geometry and spacing:** 4/8 px spacing scale, 6-8 px control radii, 8-10 px cards/dialogs, 20-24 px card padding, 1 px borders, shadows only on floating elements such as dialogs/flyouts.
- **Typography:** Windows-native Segoe UI family with a clear scale: page title 26, section title 16, body 14, secondary/caption 12; semibold used sparingly; no letter-spaced all-caps micro labels.
- **Icons:** one icon system (Segoe Fluent/MDL2 glyphs with Windows 10 fallback), consistent 16-20 px sizing.
- **Motion:** short 120-180 ms opacity/translation transitions for page entry, nav selection, and dialogs; respect the system animation setting; no layout-thrashing dependent animations.
- **Layout:** content uses the available width with sensible maximums and responsive reflow; controls remain comfortable at 100%, 150%, and 200% DPI.

## 4. Shared Design System

Create reusable resources and controls under `CRUNE.App`:

- `Themes/` theme dictionaries for Light, Dark (WinUI `Default`), and HighContrast values; shared control styles, typography, spacing, radii, and icon resources. Theme-dependent brushes use `ThemeResource`, not `StaticResource`.
- Shell components: custom title bar with native-caption fallback, navigation item, status/remap card, page host.
- Reusable content components: page header, section header, setting card/row, action picker, numeric slider with value readout, status badge, empty state, dialog styling, tooltips.
- Shared button styles: primary, secondary, subtle/quiet, destructive, and icon-only; consistent focus, hover, pressed, and disabled states.
- Controls remain standard WinUI controls (`ComboBox`, `Slider`, `ToggleSwitch`, `TextBox`, `ContentDialog`) restyled through shared resources rather than reimplemented.

## 5. Theme System

- Add `System`, `Light`, and `Dark` preferences with **System** as the default.
- Apply the theme at the window root (`ElementTheme.Default/Light/Dark`) so changes take effect immediately without restarting. System mode follows Windows theme changes live.
- Store the preference in a separate UI file, `%LOCALAPPDATA%\CRUNE\ui-settings.json`, with safe load/save and fallback to System on missing or invalid data. Do not touch `profiles.ini`.
- Apply theme/root and title-bar caption colours together; ensure `ContentDialog`, flyouts, tooltips, toggles, inputs, scrollbars, and navigation all consume theme resources.
- Keep the existing Win32 tray menu and native message boxes OS-themed; XAML surfaces and in-app dialogs are app-themed. No custom unthemed popup styling is allowed in pages.
- Avoid theme leakage: pages and controls must not hold hard-coded hex colours or manually assigned brushes.

## 6. Application Shell and Navigation

- Final navigation, in order: **Overview, Mouse, Keyboard, Profiles, Settings**.
- Use a compact expanded sidebar and icon-only collapsed rail, with a visible selected state, tooltip labels, keyboard navigation, and no imperative brush swapping.
- Keep remap status, active profile, pause/resume, and F8/F9 hints visible in the shell footer; bind all remap toggles to the existing gated `SetEnabledAsync` flow.
- Host page instances with caching instead of recreating them on every navigation; remember the selected page and avoid duplicate event subscriptions.
- Start on **Overview**; keep the existing window icon, product name, executable/project identity, single-instance behaviour, tray lifecycle, and F8/F9 handlers. Version copy may read V9 while identity keys remain protected.
- Keep `MainWindow` responsible for wiring `InputRemappingService` and `WindowController`; do not move hook or tray logic into pages.

## 7. Page Plans

### Overview

- Show real state only: active profile, remapping active/paused status, latest status/warning, and the remap toggle.
- Provide quick navigation to Mouse, Keyboard, and Profiles.
- Show a compact live summary of the five mouse-button assignments and the current keyboard bindings (derived from the active profile), plus keyboard shortcut hints.
- No invented statistics, charts, fake device data, or decorative cards.

### Mouse

- Five clear binding rows/cards with mouse-button label, an accessible action picker from the existing `ActionCatalog`, and selection summaries.
- Dedicated **Click timing** section for multi-click delay and rapid-click interval, preserving existing ranges, 1 ms steps, bindings, and save behaviour.
- Existing mouse-movement calibration placed in an advanced/disclosed section (pending review item above), preserving angle snapping, counts bounds, and all CameraFlick action values.
- Show status/error feedback from the existing ViewModel; no invented test buttons or sensitivity features.

### Keyboard

- Prominent **Add key binding** action with existing capture state text and Escape/F8/F9 rules.
- Search box bound to `KeyboardSearch`; clear result list showing key cap, action picker, and Remove; empty state for no bindings and no search matches.
- Preserve `Page_KeyDown` capture, focus handling, `Default` removing a binding, and all Fire Key press-hold/release behaviour in the unchanged input service.
- Keep the page keyboard-accessible and avoid triggering capture from unrelated navigation shortcuts.

### Profiles

- Four fixed slot cards in a balanced responsive grid showing name, Active/Saved/Empty state, and Use/Remove actions. Remove continues to use the existing confirmation dialog.
- Create-profile field/button and Reset active profile with existing validation and status messages.
- Keep profile names, slot indices, INI format, active selection, and save calls unchanged.
- Device compatibility and optional software links move to Settings to keep Profiles focused.

### Settings

- **Appearance:** System / Light / Dark selection cards or radio options; applies immediately and persists in UI preferences.
- **Pointer and scrolling:** Windows pointer speed, scroll lines, Enhance pointer precision, and Reset to standard values, with a clear "changes Windows settings globally" note.
- **Device and storage:** keyboard compatibility note, optional Open Kreo Harpy software, and the existing `profiles.ini` path/format explanation.
- No new settings without real implementations.

## 8. Architecture Guardrails

- **Unchanged:** `CRUNE.Core` input hooks, `SendInput`, `InputRemappingService`, action catalog, camera-flick calculator, Windows pointer APIs, `BindConfig`, `IniConfigurationStore`, `profiles.ini` format/path, executable output path, icon/logo, and single-instance/tray/hotkey lifecycle.
- **App-side additions:** UI theme resources, shell/navigation host, reusable controls, a theme preference service/store, small read-only ViewModel projections for Overview, and page-level view code.
- Preserve existing public ViewModel operations and their save/update order; add UI state without bypassing them.
- Unsubscribe window/page events and avoid holding references to navigated-away pages; no timers, expensive effects, or blocking calls on the UI thread.

## 9. Milestones

1. **Milestone 1 — Inspection and plan:** this document; no application/UI changes.
2. **Milestone 2 — Design system and shell:** shared tokens/styles/components, custom title bar, cached navigation shell with the five destinations, status footer; existing feature pages remain wired while transitional placeholders are styled.
3. **Milestone 3 — Theme support:** light/dark/system dictionaries, immediate switching, separate preference persistence, title-bar/dialog integration.
4. **Milestone 4 — Overview:** real-state dashboard and quick actions.
5. **Milestone 5 — Mouse:** redesigned bindings, click timing, and flick calibration relocation once approved.
6. **Milestone 6 — Keyboard:** redesigned capture, search, binding rows, empty states.
7. **Milestone 7 — Profiles and Settings:** profiles redesign, Appearance, pointer settings, device/storage.
8. **Milestone 8 — Polish:** motion, responsive/DPI refinements, focus/keyboard accessibility, repeated navigation and theme-switch stability, resource cleanup.
9. **Milestone 9 — Release verification:** full Release build, all existing tests, updated manual checklist, final review.

Each milestone is built and tested before its own commit; commits are pushed only after verification on `v9-ui-redesign`. No milestone modifies `v8-winui-migration`, `main`, or V7 backups.

## 10. Verification Strategy

- **Automated:** existing 12 xUnit tests must continue to pass; add focused tests only where new UI-preference logic is isolated and testable without real input injection.
- **Build:** Release build must complete with 0 errors and 0 warnings; verify the executable remains at the existing path.
- **Manual desktop checks:**
  - All five navigation destinations, cached navigation, keyboard access, and repeated switching.
  - Dark, Light, and System themes; live system-theme changes; immediate in-app switching; restart persistence; dialogs/flyouts in both themes.
  - Every mouse button, action category, delay value, keyboard capture/search/remove rule, profile operation, pointer setting/reset, and status/error path.
  - Fire Key press/hold/release and rapid-click cancellation on the unchanged input service.
  - Tray restore, close-to-tray, F8/F9, single-instance restore, and clean Exit.
  - Layout at 100%, 150%, and 200% DPI and at the minimum window size.
  - `profiles.ini` round-trip unchanged; separate UI preference file created/updated without touching profiles.
