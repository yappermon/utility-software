# CRUNE V9 Stable Release

**Selected stable source:** V9 Milestone 2 (`a0ec17bcb9233842992ea92d08910f0401e2e352`)

**Status:** verified fallback candidate; M3 remains unfinished and is excluded.

## Why M2 was selected

The M3 working tree received the confirmed `NavSelectedBrush` fix, but a one-time Debug runtime check later failed while constructing Settings (`SpeedPage.InitializeComponent`). Per the diagnostic rule, no further M3 fixes or launches were attempted. The most recent earlier V9 source was tested separately in an isolated worktree and passed Release build, tests, and one Release runtime navigation pass across all five destinations. It is the M2 commit, not the current M3 WIP tree.

## Confirmed M3 resource exception and fix

In the M3 worktree, `CRUNE.App/Themes/Theme.xaml` used `NavSelectedBrush` and `NavSelectedBorderBrush` in the checked navigation visual state without defining either key. Project-wide search found no alternate name or resource scope. `CRUNE.App/App.xaml` already merged `Themes/Theme.xaml` after `XamlControlsResources`, so merge order was not the cause.

The M3 WIP fix adds both resources to Default (Dark), Light, and HighContrast theme dictionaries. Dark and Light use the existing V9 blue gradient/accent palette; HighContrast uses a high-contrast solid selection. The navigation template and interaction were not replaced or removed. This change is preserved on `v9-m3-wip-backup`, not included in the selected M2 stable source.

## Stable candidate verification (M2 source)

Source commit: `a0ec17bcb9233842992ea92d08910f0401e2e352`.

- Debug build: passed, 0 warnings, 0 errors.
- Release build: passed, 0 warnings, 0 errors.
- Tests: 12 passed, 0 failed, 0 skipped.
- One Debug runtime attempt reached Overview, Mouse, and Keyboard without an app exception. The automation stopped because its assertion expected a keyboard action ComboBox when the profile had no keyboard bindings. This was an assertion failure, not an application crash; Debug Profiles/Settings were not reached in that run.
- One Release runtime attempt verified Overview, Mouse, Keyboard, Profiles, and Settings navigation.
- The Release runtime check found five Mouse action ComboBoxes and the Keyboard “Add key binding” control. It verified that the UI and controls were available, not end-to-end macro/input behavior.
- No new dump was created during either candidate runtime attempt.
- Runtime transcripts: `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\v9-m2-Debug-runtime-20261228-170205.txt` and `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\v9-m2-Release-runtime-20261228-170234.txt`.

This fallback keeps the committed M2 shell, navigation, Overview, Mouse, Keyboard, Profiles, and Windows pointer/scroll settings pages. It does not contain M3 theme persistence/live Light-Dark switching, BindingSelector, SegmentedControl, Camera Flick relocation, or M3 macro spacing. The Settings destination in this source is the existing Speed & scroll page.

## M3 blocker and preserved diagnostics

The M3 Debug launch reached initial Overview after the `NavSelectedBrush` addition, then failed on Settings construction:

- Type: `Microsoft.UI.Xaml.Markup.XamlParseException`
- Message: `XAML parsing failed.`
- HRESULT: `0x802B000A`
- Captured stage: `Settings/SpeedPage InitializeComponent failed`
- Log: `C:\Users\DELL\AppData\Local\CRUNE\diagnostic-archives\crune-diagnostic-Debug-20261228-165802.log`
- No new dump was created during that Settings navigation attempt; existing dump files were preserved.
- No M3 Release launch was performed after the Debug failure.
- Temporary exception hooks remain on the M3 WIP branch because successful M3 runtime verification has not completed. They are not in the M2 stable source.

## Branches and upload

- Stable branch: `v9-stable`, based on source commit `a0ec17bcb9233842992ea92d08910f0401e2e352`, with documentation-only commits after that source.
- M3 backup branch: `v9-m3-wip-backup`, containing the unfinished M3 work and diagnostics.
- Both branches were pushed non-force to `origin` and verified with `git ls-remote --heads`.
- Stable: https://github.com/yappermon/utility-software/tree/v9-stable
- M3 backup: https://github.com/yappermon/utility-software/tree/v9-m3-wip-backup
- M3 remains incomplete; no Milestone 4 work is included.

## Remaining limitations

- Full mouse and keyboard macro/input behavior was not exercised end-to-end in this release verification; only navigation and UI control availability were verified.
- M3 Settings construction still fails and requires exact exception recovery before another fix attempt.
- M3 Light/Dark/System runtime resolution, persistence, BindingSelector interaction, Camera Flick calibration/save/restore, and macro interaction remain unverified.
