# Shared UIAutomation and window helpers for the CRUNE verification scripts.
# Run the verification scripts from the repository root or by absolute path.
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class Win32Capture {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
}
"@

[Win32Capture]::SetProcessDPIAware() | Out-Null

function Get-CruneExe([string]$configuration = 'Debug') {
    return (Join-Path (Get-Location).Path "CRUNE.App\bin\$configuration\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe")
}

function Stop-Crune {
    Get-Process CRUNE -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 600
}

function Start-Crune([string]$configuration = 'Debug') {
    $exe = Join-Path (Get-Location).Path "CRUNE.App\bin\$configuration\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe"
    $p = Start-Process -FilePath $exe -PassThru
    $deadline = (Get-Date).AddSeconds(12)
    do {
        Start-Sleep -Milliseconds 250
        $p.Refresh()
        if ($p.HasExited) { throw "CRUNE exited during startup." }
    } while ($p.MainWindowHandle -eq 0 -and (Get-Date) -lt $deadline)
    if ($p.MainWindowHandle -eq 0) { throw "CRUNE window handle was not available." }
    Start-Sleep -Seconds 2
    return $p
}

function Get-CruneRoot($p) {
    $p.Refresh()
    return [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
}

function Find-UiByName($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Find-UiByType($root, [string]$controlType, [string]$name = '') {
    $typeCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
        [System.Windows.Automation.ControlType]::$controlType)
    if ([string]::IsNullOrEmpty($name)) { return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $typeCondition) }
    $nameCondition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $both = New-Object System.Windows.Automation.AndCondition($typeCondition, $nameCondition)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $both)
}

function Find-AllUiByName($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Invoke-UiElement($element) {
    $pattern = $null
    if ($element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        $pattern.Invoke()
        return 'Invoke'
    }
    if ($element.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$pattern)) {
        $pattern.Select()
        return 'Select'
    }
    if ($element.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) {
        $pattern.Toggle()
        return 'Toggle'
    }
    throw "No invokable pattern for element '$($element.Current.Name)' ($($element.Current.ControlType.ProgrammaticName))"
}

function Select-Nav($root, [string]$name) {
    $element = Find-UiByName $root $name
    if ($null -eq $element) { throw "Navigation item '$name' not found." }
    $pattern = $element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
    Start-Sleep -Milliseconds 700
}

function Get-UiText($root, [int]$maxLength = 120) {
    $all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    $names = New-Object System.Collections.Generic.List[string]
    foreach ($element in $all) {
        $name = $element.Current.Name
        if (-not [string]::IsNullOrWhiteSpace($name) -and $name.Length -le $maxLength) {
            if (-not $names.Contains($name)) { $names.Add($name) }
        }
    }
    return $names
}

function Bring-CruneFront($p) {
    [Win32Capture]::ShowWindow($p.MainWindowHandle, 9) | Out-Null
    [Win32Capture]::SetWindowPos($p.MainWindowHandle, [IntPtr](-1), 0, 0, 0, 0, 0x0003) | Out-Null
    [Win32Capture]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
    return ([Win32Capture]::GetForegroundWindow() -eq $p.MainWindowHandle)
}

function Save-ScreenScreenshot($p, [string]$path) {
    $rect = New-Object Win32Capture+RECT
    [Win32Capture]::ShowWindow($p.MainWindowHandle, 9) | Out-Null
    [Win32Capture]::SetWindowPos($p.MainWindowHandle, [IntPtr](-1), 0, 0, 0, 0, 0x0003) | Out-Null
    [Win32Capture]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 250
    if (-not [Win32Capture]::GetWindowRect($p.MainWindowHandle, [ref]$rect)) {
        throw 'GetWindowRect failed.'
    }
    $width = [Math]::Max(1, $rect.Right - $rect.Left)
    $height = [Math]::Max(1, $rect.Bottom - $rect.Top)
    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
    $directory = Split-Path -Parent $path
    if (-not (Test-Path $directory)) { New-Item -ItemType Directory -Path $directory -Force | Out-Null }
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    return $path
}

function Save-WindowScreenshot($p, [string]$path) {
    $rect = New-Object Win32Capture+RECT
    [Win32Capture]::ShowWindow($p.MainWindowHandle, 9) | Out-Null
    [Win32Capture]::SetForegroundWindow($p.MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 350
    if (-not [Win32Capture]::GetWindowRect($p.MainWindowHandle, [ref]$rect)) {
        throw 'GetWindowRect failed.'
    }
    $width = [Math]::Max(1, $rect.Right - $rect.Left)
    $height = [Math]::Max(1, $rect.Bottom - $rect.Top)
    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $hdc = $graphics.GetHdc()
    try {
        $captured = [Win32Capture]::PrintWindow($p.MainWindowHandle, $hdc, 2)
    } finally {
        $graphics.ReleaseHdc($hdc)
    }
    if (-not $captured) {
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
    }
    $directory = Split-Path -Parent $path
    if (-not (Test-Path $directory)) { New-Item -ItemType Directory -Path $directory -Force | Out-Null }
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    return $path
}

function Move-WindowPointerTo($p, [int]$offsetX, [int]$offsetY) {
    $rect = New-Object Win32Capture+RECT
    if (-not [Win32Capture]::GetWindowRect($p.MainWindowHandle, [ref]$rect)) { throw 'GetWindowRect failed.' }
    [Win32Capture]::SetCursorPos($rect.Left + $offsetX, $rect.Top + $offsetY) | Out-Null
    Start-Sleep -Milliseconds 300
}
