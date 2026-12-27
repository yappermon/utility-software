# MouseBind

A lightweight, native Windows mouse button remapper built with C# WinForms (zero external dependencies, ~20 KB `.exe`, minimal RAM/CPU usage).

## Features
- Rebind **Side Button 1 (Back)**, **Side Button 2 (Forward)**, **Middle Click**, **Right Click**, or **Left Click** to:
  - **Double Left Click** *(default for Side Button 1)*
  - **Triple Left Click**
  - **Left / Right / Middle Click**
  - **Copy (`Ctrl+C`)**, **Paste (`Ctrl+V`)**, **Undo (`Ctrl+Z`)**
  - **Disable Button**
- Adjustable **Double / Triple Click Delay** (`10–150 ms`).
- Global **`F8`** hotkey to instantly pause/resume remapping anytime.
- **Minimize to System Tray** support.
- Settings automatically saved to `%APPDATA%\MouseBind\config.ini`.

## Build
```powershell
.\build.ps1
```
Then run `MouseBind.exe` or use the **MouseBind** shortcut on your Desktop.
