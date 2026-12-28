# CRUNE V9 Stable Release Status

**Status: NOT RELEASED — STABILITY NOT VERIFIED**

No `v9-stable` branch is being designated from the M3 working tree. The confirmed `NavSelectedBrush` startup resource defect was addressed, but runtime verification did not pass all required destinations: navigating to Settings failed during `SpeedPage.InitializeComponent` with `Microsoft.UI.Xaml.Markup.XamlParseException`, `XAML parsing failed.`, HRESULT `0x802B000A`.

## Confirmed resource fix

`CRUNE.App/Themes/Theme.xaml` referenced `NavSelectedBrush` and `NavSelectedBorderBrush` in the checked state of `NavItemStyle` without defining them in any theme dictionary. `App.xaml` already merged `Themes/Theme.xaml` after `XamlControlsResources`, so the defect was missing resources rather than merge ordering.

The keys were added to the Default (Dark), Light, and HighContrast dictionaries. The Dark and Light selected backgrounds retain the existing V9 blue gradient palette; the HighContrast selection uses solid high-contrast brushes. The navigation template and navigation functionality were not replaced or removed.

## Verification evidence

- Debug build: passed, 0 warnings, 0 errors.
- Release build: passed, 0 warnings, 0 errors.
- Tests: 27 passed, 0 failed, 0 skipped.
- One Debug launch reached initial Overview navigation; the specific missing-`NavSelectedBrush` exception did not recur.
- Settings navigation failed while constructing `SpeedPage`. The diagnostic record is `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\crune-diagnostic-Debug-20261228-165802.log`.
- The Debug run did not verify all five destinations, and no Release launch was performed after the Settings failure.
- Light/Dark/System runtime theme switching was not verified. The UI preference was restored to `System` after the test attempt.
- No new dump was created during the Settings navigation attempt; all existing dumps were preserved.
- Temporary diagnostic instrumentation remains present because successful runtime verification has not completed.

## Release decision

This document is a blocked-release record, not a declaration that V9 is stable. Do not tag, announce, or push a `v9-stable` branch until a candidate source has passed Release build, tests, one-time Debug and Release runtime checks, all five navigation destinations, and the required mouse/keyboard functionality checks. If selecting an older V9 source as fallback, record its exact commit and independently verify it before designating it stable.

## Branch and upload status

At the start of the fix attempt:

- Active branch: `v9-ui-redesign`
- Starting commit: `a0ec17bcb9233842992ea92d08910f0401e2e352`
- Remote: `origin` (`https://github.com/yappermon/utility-software.git`)

Branch creation and upload status must be updated only after the actual Git commands and remote verification. No GitHub link is claimed by this blocked record.
