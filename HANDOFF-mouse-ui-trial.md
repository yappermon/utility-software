# Mouse Page Liquid-Glass Trial — Handoff

Branch: `v10-ui-trial`

## Scope

Trial restyle of the Mouse page only. WinUI 3 / C#. No input-engine changes, no `profiles.ini` format changes, no changes to other pages or shared styles. `v10-development` remains at `97ce0cd`.

## Files changed

- `CRUNE.App/App.xaml` — merges the new `MouseLiquidGlass.xaml` resource dictionary.
- `CRUNE.App/Themes/MouseLiquidGlass.xaml` — new mouse-specific brushes, styles, and Dark/Light/High Contrast theme resources.
- `CRUNE.App/Pages/MousePage.xaml` — new two-column Mouse page layout (five-button list plus fixed action picker), compact timing and Advanced sections.
- `CRUNE.App/Pages/MousePage.xaml.cs` — responsive layout, entrance animation, row/toggle hover motion, and existing timing/Advanced behavior.
- `CRUNE.App/Controls/MouseActionPicker.xaml` — fixed action picker layout.
- `CRUNE.App/Controls/MouseActionPicker.xaml.cs` — category tabs, action options, selection sync, and hover/transition motion.
- `CRUNE.App/Services/LiquidMotion.cs` — reusable 150–250 ms animation helper that respects the Windows animation preference.
- `HANDOFF-mouse-ui-trial.md` — this note.

## What works

- All five mouse buttons (`Side Button 1`, `Side Button 2`, `Middle Button`, `Right Button`, `Left Button`) and the fixed action picker are visible at the default 1240×800 window size.
- Selecting a button updates the picker header and active action.
- Category tabs switch the action list; choosing an action updates the button row and saves through the existing profile/input path (verified on an isolated temporary data directory).
- Click timing and the collapsible Advanced Camera Flick section remain available below the main panels.
- Light and Dark themes render; High Contrast resources are defined using the app's existing contrast palette.
- Hover and page entrance animations use 150–250 ms motion and fall back to immediate state changes when system animations are disabled.
- Other pages, including Keyboard, are visually unchanged.
- Release build: 0 warnings, 0 errors. Tests: 65/65 passed.

## Needs fixing

- **Thick orange-gold outlines** — panel and card rims read too heavy and gold/orange; should be thinner, brighter, and more glass-like.
- **Weak glass effect** — acrylic surfaces look flatter than intended in both themes; improve translucency, depth, and glow separation.
- **Clipped text under Left Button** — text beneath the Left Button row can clip at the current fixed panel height; needs layout/spacing cleanup and re-verification at default size and text scaling.

## Build and run

From the repository root:

```powershell
dotnet build .\CRUNE.App\CRUNE.App.csproj --configuration Release
dotnet test .\CRUNE.Tests\CRUNE.Tests.csproj --configuration Release
.\CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe
```

The built executable path above is relative to the repository root.
