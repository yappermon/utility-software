# CRUNE V7

A native Windows utility for remapping mouse buttons and keyboard keys to mouse, shortcut, media, and camera-flick actions. Profiles and bindings are saved in `%APPDATA%\CRUNE\profiles.ini`.

## V7 features

- Assign existing actions to mouse buttons or keyboard keys from an action picker embedded in the main window, including multi-click, shortcuts, media controls, and hold-to-repeat clicks.
- Configure a straight left/right camera flick with an angle from 30° to 360° in 30° steps.
- Choose left or right independently for every mouse-button or keyboard binding.
- Tune mouse movement to approximate a 360° turn for the current game's sensitivity. Adjust it when switching games; raw-input behavior can affect the result.
- Search actions and keyboard bindings.
- Rounded, dark glass-style dashboard with blended neon orange and mint accents, an animated hamburger navigation drawer, rounded search fields, and subtle hover feedback.
- An 8 ms (120 FPS-class) animation target while the window is visible; actual frame rate depends on Windows scheduling and display refresh rate.
- Keeps four profiles, the system tray, and F8/F9 hotkeys. F8 toggles remapping once per press; resuming reinstalls the input hooks, and the tray tooltip/menu shows whether remapping is active or paused.
- Closing the window hides CRUNE to the system tray, so remapping continues. A tray notification explains this; use **Exit CRUNE** in the tray menu to stop the hooks and remapping.
- Hook installation failures and rejected simulated input are surfaced in the status panel. Some games ignore injected input or use raw input; elevated targets may also require CRUNE to run at the same integrity level.

Keyboard mappings use Windows input and work with the Cosmic Byte Vanth as a standard keyboard. Direct RGB or firmware control for the keyboard is not included.

## Build

```powershell
.\build.ps1
```

Then run `CRUNE.exe`.

The Desktop `CRUNE` shortcut should point to this V7 executable. V7 uses its own single-instance identity so an older CRUNE version cannot take over when V7 starts; opening the shortcut while V7 is in the tray restores the existing window.
