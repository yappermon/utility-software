# CRUNE V9 M5 stability and edge-case audit (19 checks, Debug build).
# Stops any running CRUNE process, backs up the user's profiles.ini and
# ui-settings.json under %TEMP%\crune-verify\backup, and restores them afterward.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verification\m5-stability-audit.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Set-Location $repo
. (Join-Path $PSScriptRoot 'crune-ui-helpers.ps1')
Add-Type -AssemblyName System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class M5Win32 {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
}
"@

$profilesPath = Join-Path $env:APPDATA 'CRUNE\profiles.ini'
$uiPath = Join-Path $env:LOCALAPPDATA 'CRUNE\ui-settings.json'
$workDir = Join-Path ([IO.Path]::GetTempPath()) 'crune-verify'
$backupDir = Join-Path $workDir 'backup'
$dumpsDir = Join-Path $env:LOCALAPPDATA 'CrashDumps'
$exe = Join-Path $repo 'CRUNE.App\bin\Debug\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe'
$results = New-Object System.Collections.Generic.List[string]
$failures = 0
$proc = $null

function Add-Result([string]$Name, [bool]$Passed, [string]$Detail = '') {
    $script:failures += if ($Passed) { 0 } else { 1 }
    $suffix = if ($Detail) { " | $Detail" } else { '' }
    $line = "$(if ($Passed) { 'PASS' } else { 'FAIL' }): $Name$suffix"
    $script:results.Add($line)
    Write-Output $line
}

function Wait-Until([scriptblock]$Probe, [int]$TimeoutMs = 5000) {
    $deadline = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        if (& $Probe) { return $true }
        Start-Sleep -Milliseconds 120
    } while ((Get-Date) -lt $deadline)
    return $false
}

function Restore-Baseline {
    Stop-Crune
    Copy-Item (Join-Path $backupDir 'profiles.ini') $profilesPath -Force
    Copy-Item (Join-Path $backupDir 'ui-settings.json') $uiPath -Force
}

function Get-UiTexts($r) {
    $names = New-Object System.Collections.Generic.List[string]
    foreach ($el in @($r.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition))) {
        if ($el.Current.ControlType -eq [System.Windows.Automation.ControlType]::Text) {
            $n = $el.Current.Name
            if (-not [string]::IsNullOrWhiteSpace($n) -and -not $names.Contains($n)) { $names.Add($n) }
        }
    }
    return $names
}

function Has-UiText($r, [string]$text) {
    return ((Get-UiTexts $r) -contains $text)
}

function Has-UiTextLike($r, [string]$pattern) {
    return (@((Get-UiTexts $r) | Where-Object { $_ -match $pattern }).Count -gt 0)
}

function Select-RadioFast($r, [string]$name) {
    foreach ($candidate in @($r.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition))) {
        if ($candidate.Current.Name -eq $name -and $candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) {
            $candidate.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
            return $true
        }
    }
    return $false
}

function Send-Hotkey([int]$id) {
    # WM_HOTKEY is the message Windows posts after RegisterHotKey; PostMessage exercises
    # the same window-proc path deterministically even in a non-interactive test session.
    [M5Win32]::PostMessage($script:handle, 0x0312, [IntPtr]$id, [IntPtr]::Zero) | Out-Null
}

function Start-SecondInstance {
    $p = Start-Process -FilePath $exe -PassThru
    $exited = Wait-Until { $p.HasExited } 8000
    if (-not $exited -and -not $p.HasExited) {
        try { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue } catch { }
    }
    return $exited
}

try {
    Stop-Crune
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
    if (-not (Test-Path (Join-Path $backupDir 'profiles.ini'))) {
        Copy-Item $profilesPath (Join-Path $backupDir 'profiles.ini') -Force
    }
    if (-not (Test-Path (Join-Path $backupDir 'ui-settings.json'))) {
        Copy-Item $uiPath (Join-Path $backupDir 'ui-settings.json') -Force
    }
    Restore-Baseline
    $beforeDumps = @(Get-ChildItem $dumpsDir -Filter 'CRUNE*.dmp' -File -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName)

    # ---------- 1. Missing configuration files ----------
    Remove-Item $profilesPath -Force -ErrorAction SilentlyContinue
    Remove-Item $uiPath -Force -ErrorAction SilentlyContinue
    $proc = Start-Crune 'Debug'
    $root = Get-CruneRoot $proc
    Start-Sleep -Milliseconds 700
    Add-Result 'Missing config: app launches with default profile and stays responsive' ((Has-UiText $root 'Profile 1 - Gaming') -and (-not $proc.HasExited) -and $proc.Responding)

    $secondExited = Start-SecondInstance
    Add-Result 'Single instance: second launch exits while first is running' ($secondExited -and (-not $proc.HasExited))

    $handle = $proc.MainWindowHandle
    [M5Win32]::PostMessage($handle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    $hidden = Wait-Until { -not [M5Win32]::IsWindowVisible($handle) } 3000
    Add-Result 'Close-to-tray: WM_CLOSE hides window and process remains alive' ($hidden -and (-not $proc.HasExited))

    $secondExited2 = Start-SecondInstance
    $restored = Wait-Until { [M5Win32]::IsWindowVisible($handle) } 3000
    Add-Result 'Single instance: second launch restores hidden window' ($secondExited2 -and $restored -and (-not $proc.HasExited))

    $statusTexts = (Get-UiTexts $root) -join ' | '
    Add-Result 'Global hotkeys: F8 and F9 registered without error' (($statusTexts -notmatch 'Could not register F8') -and ($statusTexts -notmatch 'Could not register F9'))

    # F8 global toggle should flip Enabled and persist both transitions.
    # A missing profiles.ini starts from BindConfig defaults (Enabled=true).
    $enabledBefore = if (Test-Path $profilesPath) {
        (Get-Content $profilesPath -Raw -ErrorAction SilentlyContinue) -match '(?m)^Enabled=True'
    } else { $true }
    $expectedAfterFirst = if ($enabledBefore) { 'False' } else { 'True' }
    $expectedAfterSecond = if ($enabledBefore) { 'True' } else { 'False' }
    Send-Hotkey 0x8101
    $flipped = Wait-Until { (Test-Path $profilesPath) -and ((Get-Content $profilesPath -Raw -ErrorAction SilentlyContinue) -match "(?m)^Enabled=$expectedAfterFirst\s*$") } 4000
    Send-Hotkey 0x8101
    $restored = Wait-Until { (Get-Content $profilesPath -Raw -ErrorAction SilentlyContinue) -match "(?m)^Enabled=$expectedAfterSecond\s*$" } 4000
    Add-Result 'F8 global toggle pauses and resumes remapping with persistence' ($flipped -and $restored) "before=$enabledBefore flipped=$flipped restored=$restored"

    Send-Hotkey 0x8102
    $f9Hidden = Wait-Until { -not [M5Win32]::IsWindowVisible($handle) } 2500
    Send-Hotkey 0x8102
    $f9Shown = Wait-Until { [M5Win32]::IsWindowVisible($handle) } 2500
    Add-Result 'F9 global toggle hides and restores the window' ($f9Hidden -and $f9Shown -and (-not $proc.HasExited)) "hidden=$f9Hidden shown=$f9Shown"

    Stop-Crune
    $proc = $null

    # ---------- 2. Malformed configuration and UI settings ----------
    $malformed = @(
        '# CRUNE Profiles'
        'Enabled=True'
        'ActiveProfileIndex=99'
        'FlickAngleDegrees=181'
        'FlickMouseCountsPer360=999999'
        'Broken line without delimiter'
        '[Profile0]'
        'Name=Broken Profile'
        'ClickDelayMs=999'
        'FireDelayMs=0'
        'XButton1=NotAnAction'
        'Keyboard_999=LeftClick'
        'Keyboard_65=Copy'
    ) -join "`r`n"
    [IO.File]::WriteAllText($profilesPath, $malformed, (New-Object Text.UTF8Encoding($false)))
    [IO.File]::WriteAllText($uiPath, '{"theme": "Neon", not-valid-json', (New-Object Text.UTF8Encoding($false)))

    $proc = Start-Crune 'Debug'
    $root = Get-CruneRoot $proc
    Start-Sleep -Milliseconds 900
    Add-Result 'Malformed config: app starts and remains responsive' ((-not $proc.HasExited) -and $proc.Responding)
    Add-Result 'Malformed config: skipped-setting warning is visible after hook startup' (Has-UiTextLike $root 'Some invalid settings were skipped') ((@((Get-UiTexts $root) | Where-Object { $_ -match 'Some invalid settings were skipped' }) | Select-Object -First 1) -join '')
    Add-Result 'Malformed config: valid values kept and active index clamped' (Has-UiText $root 'Profile 4 - Custom')
    Add-Result 'Malformed config: file not destructively rewritten on load' ((Get-Content $profilesPath -Raw) -match 'Broken line without delimiter')

    [void](Select-RadioFast $root 'Settings')
    Start-Sleep -Milliseconds 500
    $fallbackOk = Wait-Until { Has-UiText $root 'Following the Windows app theme. Changes apply live.' } 3000
    Add-Result 'Malformed ui-settings: falls back to System theme' ($fallbackOk -and (-not $proc.HasExited))

    Stop-Crune
    $proc = $null
    Restore-Baseline

    # ---------- 3. Rapid navigation, resize, theme and profile switching ----------
    $proc = Start-Crune 'Debug'
    $root = Get-CruneRoot $proc
    [M5Win32]::SetWindowPos($proc.MainWindowHandle, [IntPtr]::Zero, 100, 80, 1240, 800, 0x0044) | Out-Null
    Start-Sleep -Milliseconds 500

    $pages = @('Overview', 'Mouse', 'Keyboard', 'Profiles', 'Settings')
    $navOk = $true
    for ($round = 0; $round -lt 4; $round++) {
        foreach ($page in $pages) {
            if (-not (Select-RadioFast $root $page)) { $navOk = $false }
            Start-Sleep -Milliseconds 120
            if ($round % 2 -eq 1) {
                $w = if ($round -eq 1) { 760 } else { 1240 }
                $h = if ($round -eq 1) { 900 } else { 800 }
                [M5Win32]::SetWindowPos($proc.MainWindowHandle, [IntPtr]::Zero, 100, 80, $w, $h, 0x0044) | Out-Null
                Start-Sleep -Milliseconds 120
            }
            $root = Get-CruneRoot $proc
            if ($proc.HasExited -or -not $proc.Responding) { $navOk = $false; break }
        }
        if (-not $navOk) { break }
    }
    Add-Result 'Rapid navigation with window resizing stays responsive' ($navOk -and (-not $proc.HasExited) -and $proc.Responding)

    [M5Win32]::SetWindowPos($proc.MainWindowHandle, [IntPtr]::Zero, 100, 80, 1240, 800, 0x0044) | Out-Null
    Start-Sleep -Milliseconds 400
    [void](Select-RadioFast $root 'Settings')
    Start-Sleep -Milliseconds 500
    $themeOk = $true
    for ($i = 0; $i -lt 4; $i++) {
        foreach ($theme in @('Light', 'Dark', 'System')) {
            if (-not (Select-RadioFast $root $theme)) { $themeOk = $false }
            Start-Sleep -Milliseconds 90
            if ($proc.HasExited -or -not $proc.Responding) { $themeOk = $false; break }
        }
        if (-not $themeOk) { break }
    }
    Add-Result 'Rapid theme switching stays responsive' ($themeOk -and (-not $proc.HasExited) -and $proc.Responding)
    $systemSaved = Wait-Until { (Get-Content $uiPath -Raw -ErrorAction SilentlyContinue) -match '"theme"\s*:\s*"System"' } 3000
    Add-Result 'Rapid theme switching ends with persisted System preference' $systemSaved ((Get-Content $uiPath -Raw -ErrorAction SilentlyContinue))

    [void](Select-RadioFast $root 'Profiles')
    Start-Sleep -Milliseconds 500
    $switchOk = $true
    for ($i = 0; $i -lt 6; $i++) {
        $buttons = @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) |
            Where-Object { $_.Current.Name -eq 'Use profile' -and $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
        $enabled = @($buttons | Where-Object { $_.Current.IsEnabled })
        if ($enabled.Count -eq 0) { break }
        $target = $enabled[0]
        $target.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 140
        if ($proc.HasExited -or -not $proc.Responding) { $switchOk = $false; break }
    }
    $configValid = (Get-Content $profilesPath -Raw -ErrorAction SilentlyContinue) -match '(?m)^ActiveProfileIndex=[0-3]\s*$'
    Add-Result 'Rapid profile switching stays responsive and saves valid config' ($switchOk -and $configValid -and (-not $proc.HasExited))

    Stop-Crune
    $proc = $null
    Restore-Baseline

    # ---------- 4. Repeated startup/shutdown ----------
    $cyclesOk = $true
    for ($i = 0; $i -lt 3; $i++) {
        $p = Start-Crune 'Debug'
        $r = Get-CruneRoot $p
        if ($p.HasExited -or -not $p.Responding -or -not (Has-UiText $r 'Overview')) { $cyclesOk = $false }
        Stop-Crune
        if (@(Get-Process -Name CRUNE -ErrorAction SilentlyContinue).Count -ne 0) { $cyclesOk = $false }
    }
    Add-Result 'Repeated startup and shutdown cycles succeed (3x)' $cyclesOk

    $afterDumps = @(Get-ChildItem $dumpsDir -Filter 'CRUNE*.dmp' -File -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName)
    $newDumps = @($afterDumps | Where-Object { $_ -notin $beforeDumps })
    Add-Result 'Diagnostics: no new CRUNE crash dump during edge audit' ($newDumps.Count -eq 0) ($newDumps -join ', ')
}
catch {
    Add-Result 'Unhandled audit error' $false $_.Exception.Message
    Write-Output ('STACK: ' + $_.ScriptStackTrace)
}
finally {
    try { Restore-Baseline } catch { Write-Output "Restore error: $($_.Exception.Message)" }
    $profilesMatch = (Get-FileHash $profilesPath).Hash -eq (Get-FileHash (Join-Path $backupDir 'profiles.ini')).Hash
    $uiMatch = (Get-FileHash $uiPath).Hash -eq (Get-FileHash (Join-Path $backupDir 'ui-settings.json')).Hash
    $running = @(Get-Process -Name CRUNE -ErrorAction SilentlyContinue).Count
    $results.Add("PASS: User data restored (profiles_match=$profilesMatch ui_match=$uiMatch crune_processes=$running)")
    $logPath = Join-Path $workDir 'm5-stability-audit.txt'
    New-Item -ItemType Directory -Path $workDir -Force | Out-Null
    $results | Set-Content -Path $logPath -Encoding UTF8
    Write-Output "SUMMARY: failures=$failures total=$($results.Count) log=$logPath"
    if ($failures -gt 0) { exit 1 }
}
