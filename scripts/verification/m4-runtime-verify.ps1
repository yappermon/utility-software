# CRUNE V9 runtime UIAutomation verification (78 checks).
# Stops any running CRUNE process, backs up the user's profiles.ini and
# ui-settings.json under %TEMP%\crune-verify\backup, and restores them afterward.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts\verification\m4-runtime-verify.ps1 [-Label Debug|Release] [-Screenshots]
param(
    [ValidateSet('Debug','Release')][string]$Label = 'Debug',
    [switch]$Screenshots
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Set-Location $repo
. (Join-Path $PSScriptRoot 'crune-ui-helpers.ps1')
Add-Type -AssemblyName System.Windows.Forms

Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class M4Win32 {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);
}
"@

$profilesPath = Join-Path $env:APPDATA 'CRUNE\profiles.ini'
$uiPath = Join-Path $env:LOCALAPPDATA 'CRUNE\ui-settings.json'
$workDir = Join-Path ([IO.Path]::GetTempPath()) 'crune-verify'
$backupDir = Join-Path $workDir 'backup'
$shotDir = Join-Path $workDir 'screenshots'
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

function Initialize-UserDataBackup {
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
    if (-not (Test-Path (Join-Path $backupDir 'profiles.ini'))) {
        Copy-Item $profilesPath (Join-Path $backupDir 'profiles.ini') -Force
    }
    if (-not (Test-Path (Join-Path $backupDir 'ui-settings.json'))) {
        Copy-Item $uiPath (Join-Path $backupDir 'ui-settings.json') -Force
    }
}

function Restore-UserData {
    Stop-Crune
    Copy-Item (Join-Path $backupDir 'profiles.ini') $profilesPath -Force
    Copy-Item (Join-Path $backupDir 'ui-settings.json') $uiPath -Force
}

function Get-AllByName($root, [string]$name) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond))
}

function Get-AllByType($root, [string]$type) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::$type)
    return @($root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond))
}

function Find-Named($root, [string]$name, [string]$type = '') {
    $nameCond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    if ([string]::IsNullOrEmpty($type)) {
        $cond = $nameCond
    } else {
        $typeCond = New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::$type)
        $cond = New-Object System.Windows.Automation.AndCondition($nameCond, $typeCond)
    }
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Wait-For([scriptblock]$Probe, [int]$TimeoutMs = 5000) {
    $deadline = (Get-Date).AddMilliseconds($TimeoutMs)
    do {
        if (& $Probe) { return $true }
        Start-Sleep -Milliseconds 150
    } while ((Get-Date) -lt $deadline)
    return $false
}

function Get-AllTextNames($root) {
    $names = New-Object System.Collections.Generic.List[string]
    foreach ($el in (Get-AllByType $root 'Text')) {
        $n = $el.Current.Name
        if (-not [string]::IsNullOrWhiteSpace($n) -and -not $names.Contains($n)) { $names.Add($n) }
    }
    return $names
}

function Has-Text($root, [string]$name) {
    return ((Get-AllTextNames $root) -contains $name)
}

function Has-Name([string]$name) {
    return ((Get-AllTextNames $script:root) -contains $name)
}

function Invoke-Control($el, [string]$what = '') {
    if ($null -eq $el) { throw "Cannot invoke missing control: $what" }
    $pattern = $null
    if ($el.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        $pattern.Invoke()
        return
    }
    if ($el.TryGetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern, [ref]$pattern)) {
        $pattern.Select()
        return
    }
    if ($el.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pattern)) {
        $pattern.Toggle()
        return
    }
    throw "No invokable pattern for '$($el.Current.Name)' ($what)"
}

function Select-NavPage([string]$name) {
    $radio = $null
    foreach ($candidate in (Get-AllByName $script:root $name)) {
        if ($candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) { $radio = $candidate; break }
    }
    if ($null -eq $radio) { throw "Navigation radio '$name' not found." }
    $pattern = $radio.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
    Start-Sleep -Milliseconds 650
    if (-not $pattern.Current.IsSelected) { throw "Navigation '$name' did not report selected." }
}

function Get-SelectedNavName {
    $selected = @()
    foreach ($r in (Get-AllByType $script:root 'RadioButton')) {
        try {
            $p = $r.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
            if ($p.Current.IsSelected) { $selected += $r.Current.Name }
        } catch { }
    }
    return ($selected -join ',')
}

function Get-ConfigText { return (Get-Content $profilesPath -Raw) }

function Get-ElByAutomationId([string]$id) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    return $script:root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Open-BindingFlyout($selector) {
    if ($null -eq $selector) { throw 'Binding selector button missing.' }
    $inv = $selector.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $inv.Invoke()
    $opened = Wait-For { Find-Named $script:root 'Assign action' 'Text' } 3000
    if (-not $opened) { throw 'Binding action flyout did not open.' }
    Start-Sleep -Milliseconds 350
}

function Select-Category([string]$name) {
    $radio = Find-Named $script:root $name 'RadioButton'
    if ($null -eq $radio) { throw "Category '$name' not found." }
    $radio.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 400
}

function Select-Option([string]$name) {
    $radio = $null
    foreach ($candidate in (Get-AllByName $script:root $name)) {
        if ($candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) { $radio = $candidate; break }
    }
    if ($null -eq $radio) { throw "Action option '$name' not found." }
    $radio.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 450
}

function Close-FlyoutWithEscape {
    [void](Bring-CruneFront $script:proc)
    [System.Windows.Forms.SendKeys]::SendWait('{ESC}')
    Start-Sleep -Milliseconds 350
    if ($null -ne (Find-Named $script:root 'Assign action' 'Text')) {
        # Selecting a category rebuilds the option list and can leave the flyout without a focused element.
        # A pointer press on the title bar light-dismisses it without activating any page control.
        $rect = New-Object M4Win32+RECT
        [M4Win32]::GetWindowRect($script:proc.MainWindowHandle, [ref]$rect) | Out-Null
        [M4Win32]::SetCursorPos($rect.Left + [int](($rect.Right - $rect.Left) / 2), $rect.Top + 20) | Out-Null
        Start-Sleep -Milliseconds 120
        [M4Win32]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
        [M4Win32]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 450
    }
    if ($null -ne (Find-Named $script:root 'Assign action' 'Text')) {
        throw 'Binding flyout did not close.'
    }
}

function Save-Shot([string]$name) {
    $path = Join-Path $shotDir "m4-$Label-$name.png"
    Save-ScreenScreenshot $script:proc $path | Out-Null
    return $path
}

try {
    Initialize-UserDataBackup
    Restore-UserData
    $dumpsDir = Join-Path $env:LOCALAPPDATA 'CrashDumps'
    $beforeDumps = @(Get-ChildItem $dumpsDir -Filter 'CRUNE*.dmp' -File -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName)

    $proc = Start-Crune $Label
    $root = Get-CruneRoot $proc
    [void](Bring-CruneFront $proc)
    Add-Result "Startup ($Label)" (-not $proc.HasExited -and $proc.Responding) "pid=$($proc.Id)"

    # ---------- Overview ----------
    Add-Result 'Overview: heading/content present' (Wait-For { Has-Text $root 'Current workspace' } 6000)
    Add-Result 'Overview: active profile and slot shown' ((Has-Name 'Profile 1 - Gaming') -and (Has-Name 'Slot 1 of 4') -and (Has-Name 'Active profile'))
    Add-Result 'Overview: paused remap state shown' ((Has-Name 'Paused') -and (Has-Name 'Remapping is paused. Use the switch or press F8 to resume.'))
    Add-Result 'Overview: status section shown' ((Has-Name 'Latest status') -and (Has-Name 'Ready'))
    $switches = @(Get-AllByName $root 'Enable remapping')
    Add-Result 'Overview: remap switch plus footer switch exposed' ($switches.Count -eq 2) "count=$($switches.Count)"
    $overviewSwitch = $null
    foreach ($s in $switches) { if ($s.Current.AutomationId -eq 'OverviewRemapSwitch') { $overviewSwitch = $s } }
    Add-Result 'Overview: overview switch identified' ($null -ne $overviewSwitch)
    if ($overviewSwitch) {
        $toggle = $overviewSwitch.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        $toggle.Toggle()
        [void](Wait-For { (Get-ConfigText) -match 'Enabled=True' } 4000)
        Start-Sleep -Milliseconds 400
        Add-Result 'Overview: toggle enables remapping' (((Get-ConfigText) -match 'Enabled=True') -and (Has-Name 'Active') -and (Has-Name 'Input hooks are active for the selected profile.')) "state=$($toggle.Current.ToggleState)"
        $toggle.Toggle()
        [void](Wait-For { (Get-ConfigText) -match 'Enabled=False' } 4000)
        Start-Sleep -Milliseconds 400
        Add-Result 'Overview: toggle pauses remapping again' (((Get-ConfigText) -match 'Enabled=False') -and (Has-Name 'Paused')) "state=$($toggle.Current.ToggleState)"
    }

    Add-Result 'Overview: assignment summary cards and 5 mouse rows shown' ((Has-Name 'Assignment summary') -and (Has-Name 'Mouse assignments') -and (Has-Name 'Keyboard bindings') -and (Has-Name 'Side Button 1') -and (Has-Name 'Side Button 2') -and (Has-Name 'Middle Button') -and (Has-Name 'Right Button') -and (Has-Name 'Left Button') -and (Has-Name '0 bindings'))
    Add-Result 'Overview: keyboard summary empty state shown' ((Has-Name 'No keyboard bindings in this profile.') -and (Has-Name 'Open Keyboard to capture a key and assign an action.'))

    $mouseCard = Find-Named $root 'Mouse assignments summary. Manage mouse buttons.' 'Button'
    Invoke-Control $mouseCard 'overview mouse card'
    Add-Result 'Overview quick nav: mouse card opens Mouse' ((Wait-For { Has-Text $root 'Button assignments' } 4000) -and ((Get-SelectedNavName) -eq 'Mouse')) "selected=$(Get-SelectedNavName)"
    Select-NavPage 'Overview'
    $keyboardCard = Find-Named $root 'Keyboard bindings summary. Manage keyboard bindings.' 'Button'
    Invoke-Control $keyboardCard 'overview keyboard card'
    Add-Result 'Overview quick nav: keyboard card opens Keyboard' ((Wait-For { Has-Text $root 'Capture a key' } 4000) -and ((Get-SelectedNavName) -eq 'Keyboard')) "selected=$(Get-SelectedNavName)"
    Select-NavPage 'Overview'
    $profilesBtn = Find-Named $root 'Open profiles' 'Button'
    Invoke-Control $profilesBtn 'open profiles'
    Add-Result 'Overview quick nav: Open profiles opens Profiles' ((Wait-For { Has-Text $root 'Saved profiles' } 4000) -and ((Get-SelectedNavName) -eq 'Profiles')) "selected=$(Get-SelectedNavName)"
    Select-NavPage 'Overview'

    # ---------- Mouse ----------
    Select-NavPage 'Mouse'
    Add-Result 'Mouse: page structure present' ((Has-Text $root 'Button assignments') -and (Has-Text $root 'Click timing') -and (Has-Text $root 'Multi-click delay') -and (Has-Text $root 'Rapid-click interval'))
    $selectors = @(Get-AllByName $root 'Assigned action: Default')
    Add-Result 'Mouse: five binding selectors present' ($selectors.Count -eq 5) "count=$($selectors.Count)"
    $clickSlider = Find-Named $root 'Multi-click delay' 'Slider'
    Add-Result 'Mouse: click timing sliders present' (($null -ne $clickSlider) -and ($null -ne (Find-Named $root 'Rapid-click interval' 'Slider')))

    if ($selectors.Count -ge 1) {
        Open-BindingFlyout $selectors[0]
        Select-Category 'Multi-Click'
        Select-Option 'Double Click'
        Close-FlyoutWithEscape
        $mouseUpdated = Wait-For { (($null -ne (Find-Named $root 'Assigned action: Double Click' 'Button')) -and ((Get-ConfigText) -match '(?m)^XButton1=DoubleClick\s*$')) } 3000
        Add-Result 'Mouse: BindingSelector updates first binding' $mouseUpdated "selectorFound=$($null -ne (Find-Named $root 'Assigned action: Double Click' 'Button')) fileMatch=$((Get-ConfigText) -match '(?m)^XButton1=DoubleClick\s*$')"

        $changed = Find-Named $root 'Assigned action: Double Click' 'Button'
        Open-BindingFlyout $changed
        Select-Category 'Mouse'
        Select-Option 'Default'
        Close-FlyoutWithEscape
        Add-Result 'Mouse: BindingSelector restores Default' ((Wait-For { $null -ne (Find-Named $root 'Assigned action: Default' 'Button') } 3000) -and ((Get-ConfigText) -match '(?m)^XButton1=Default\s*$'))
    }

    if ($clickSlider) {
        $range = $clickSlider.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern)
        $range.SetValue(42)
        [void](Wait-For { (Get-ConfigText) -match '(?m)^ClickDelayMs=42\s*$' } 3000)
        Add-Result 'Mouse: multi-click delay slider saves' ((Get-ConfigText) -match '(?m)^ClickDelayMs=42\s*$') "value=$($range.Current.Value)"
        $range.SetValue(36)
        [void](Wait-For { (Get-ConfigText) -match '(?m)^ClickDelayMs=36\s*$' } 3000)
        Add-Result 'Mouse: multi-click delay restored' ((Get-ConfigText) -match '(?m)^ClickDelayMs=36\s*$')
    }

    $advToggle = Get-ElByAutomationId 'AdvancedToggle'
    Add-Result 'Mouse: Advanced disclosure present' ($null -ne $advToggle)
    if ($advToggle) {
        $advPattern = $advToggle.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        $advPattern.Toggle()
        $flickSeen = Wait-For { (Has-Text $root 'Mouse movement') -and (Has-Text $root 'Flick angle') -and (Has-Text $root 'Mouse counts per 360 degrees') } 4000
        Start-Sleep -Milliseconds 500
        Add-Result 'Mouse: Advanced expands Camera Flick controls under Mouse movement' $flickSeen
        $angle = Find-Named $root 'Flick angle' 'Slider'
        $counts = Find-Named $root 'Mouse counts per 360 degrees' 'Slider'
        Add-Result 'Mouse: flick sliders present' (($null -ne $angle) -and ($null -ne $counts))
        if ($angle) {
            $angleRange = $angle.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern)
            $angleRange.SetValue(200)
            [void](Wait-For { (Get-ConfigText) -match '(?m)^FlickAngleDegrees=210\s*$' } 3000)
            Add-Result 'Mouse: flick angle snaps 200 -> 210 and saves' (((Get-ConfigText) -match '(?m)^FlickAngleDegrees=210\s*$') -and (Has-Name '210')) "file=$(if((Get-ConfigText) -match '(?m)^FlickAngleDegrees=(\d+)'){$Matches[1]})"
            $angleRange.SetValue(180)
            [void](Wait-For { (Get-ConfigText) -match '(?m)^FlickAngleDegrees=180\s*$' } 3000)
            Add-Result 'Mouse: flick angle restored to 180' ((Get-ConfigText) -match '(?m)^FlickAngleDegrees=180\s*$')
        }
        if ($counts) {
            $countsRange = $counts.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern)
            $countsRange.SetValue(1234)
            $countsSynced = Wait-For { ((Get-ConfigText) -match '(?m)^FlickMouseCountsPer360=1225\s*$') -and (Has-Name '1225') } 3000
            Add-Result 'Mouse: flick counts snap 1234 -> 1225 and save' ($countsSynced -and ((Get-ConfigText) -match '(?m)^FlickMouseCountsPer360=1225\s*$') -and (Has-Name '1225')) "file=$(if((Get-ConfigText) -match '(?m)^FlickMouseCountsPer360=(\d+)'){$Matches[1]}) readoutSeen=$(Has-Name '1225')"
            $countsRange.SetValue(1200)
            [void](Wait-For { (Get-ConfigText) -match '(?m)^FlickMouseCountsPer360=1200\s*$' } 3000)
            Add-Result 'Mouse: flick counts restored to 1200' ((Get-ConfigText) -match '(?m)^FlickMouseCountsPer360=1200\s*$')
        }
        $advPattern.Toggle()
        Start-Sleep -Milliseconds 500
        Add-Result 'Mouse: Advanced collapses without errors' (-not $proc.HasExited)
    }
    Add-Result 'Mouse: process responsive after page tests' (-not $proc.HasExited -and $proc.Responding)

    # ---------- Keyboard ----------
    Select-NavPage 'Keyboard'
    Add-Result 'Keyboard: page structure and empty state present' ((Has-Text $root 'Capture a key') -and (Has-Text $root 'Saved bindings') -and (Has-Text $root '0 bindings') -and (Has-Text $root 'No keyboard bindings yet') -and (Has-Text $root 'Choose Add key binding, then press the key you want to remap.'))
    $addBtn = Find-Named $root 'Add key binding' 'Button'
    Add-Result 'Keyboard: Add key binding button present' ($null -ne $addBtn)
    if ($addBtn) {
        Invoke-Control $addBtn 'add key binding'
        $promptShown = Wait-For { Has-Text $root 'Press a key to bind (Esc cancels).' } 3000
        Add-Result 'Keyboard: capture mode prompt appears' $promptShown
        [void](Bring-CruneFront $proc)
        Start-Sleep -Milliseconds 250
        [System.Windows.Forms.SendKeys]::SendWait('{ESC}')
        $cancelSeen = Wait-For { Has-Text $root 'F8 and F9 are reserved for CRUNE.' } 3000
        Add-Result 'Keyboard: Escape cancels capture' ($cancelSeen -and (Has-Name 'Key binding canceled.'))

        Invoke-Control (Find-Named $root 'Add key binding' 'Button') 'add key binding again'
        [void](Wait-For { Has-Text $root 'Press a key to bind (Esc cancels).' } 3000)
        [void](Bring-CruneFront $proc)
        Start-Sleep -Milliseconds 250
        [System.Windows.Forms.SendKeys]::SendWait('k')
        $added = Wait-For { (Has-Text $root '1 binding') -and (Has-Name 'K') } 4000
        Add-Result 'Keyboard: K capture adds a binding' ($added -and ((Get-ConfigText) -match '(?m)^Keyboard_75=')) "fileMatch=$((Get-ConfigText) -match '(?m)^Keyboard_75=')"
        if ($added) {
            $kbSelector = Find-Named $root 'Assigned action: Default' 'Button'
            Add-Result 'Keyboard: new binding row exposes BindingSelector' ($null -ne $kbSelector)
            if ($kbSelector) {
                Open-BindingFlyout $kbSelector
                Select-Category 'Shortcuts'
                Select-Option 'Copy'
                Close-FlyoutWithEscape
                $copySet = Wait-For { (($null -ne (Find-Named $root 'Assigned action: Copy' 'Button')) -and ((Get-ConfigText) -match '(?m)^Keyboard_75=Copy\s*$')) } 3000
                Add-Result 'Keyboard: BindingSelector assigns Copy' $copySet "selectorFound=$($null -ne (Find-Named $root 'Assigned action: Copy' 'Button')) fileMatch=$((Get-ConfigText) -match '(?m)^Keyboard_75=Copy\s*$')"
            }
            $search = Find-Named $root 'Search keyboard bindings' 'Edit'
            if ($null -eq $search) {
                foreach ($e in (Get-AllByType $root 'Edit')) {
                    if ($e.Current.Name -eq 'Search keyboard bindings') { $search = $e; break }
                }
            }
            Add-Result 'Keyboard: search box present' ($null -ne $search)
            if ($search) {
                $value = $search.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
                $value.SetValue('zzz')
                Start-Sleep -Milliseconds 450
                Add-Result 'Keyboard: no-match empty state shown' ((Has-Name 'No matching bindings') -and (Has-Name 'Try a different key name, action, or category in the search box.') -and -not (Has-Name 'No keyboard bindings yet'))
                $value.SetValue('copy')
                Start-Sleep -Milliseconds 450
                Add-Result 'Keyboard: action-name search matches binding' ((-not (Has-Name 'No matching bindings')) -and ($null -ne (Find-Named $root 'Assigned action: Copy' 'Button')))
                $value.SetValue('')
                Start-Sleep -Milliseconds 450
            }
            Select-NavPage 'Overview'
            $overviewLive = Wait-For { (Has-Text $root '1 binding') -and (Has-Name 'Copy') -and (Has-Name 'K') } 3000
            Add-Result 'Overview: live keyboard summary reflects new binding' ($overviewLive -and -not (Has-Name 'No keyboard bindings in this profile.'))
            Select-NavPage 'Keyboard'
            $removeBtn = Find-Named $root 'Remove' 'Button'
            Add-Result 'Keyboard: remove button present' ($null -ne $removeBtn)
            if ($removeBtn) {
                Invoke-Control $removeBtn 'remove binding'
                $removed = Wait-For { (Has-Text $root '0 bindings') -and (Has-Text $root 'No keyboard bindings yet') } 3000
                Add-Result 'Keyboard: remove restores empty state' ($removed -and ((Get-ConfigText) -notmatch '(?m)^Keyboard_75='))
            }
        }
    }
    Add-Result 'Keyboard: process responsive after page tests' (-not $proc.HasExited -and $proc.Responding)

    # ---------- Profiles ----------
    Select-NavPage 'Profiles'
    Add-Result 'Profiles: page structure present' ((Has-Text $root 'Saved profiles') -and (Has-Text $root '4 of 4 slots in use') -and (Has-Text $root 'Profile 1 - Gaming') -and (Has-Text $root 'Profile 4 - Custom') -and (Has-Text $root 'Create profile') -and (Has-Text $root 'Reset active profile'))
    Add-Result 'Profiles: status badges shown' ((Has-Text $root 'ACTIVE') -and (Has-Text $root 'SAVED') -and (Has-Text $root 'SLOT 1') -and (Has-Text $root 'SLOT 4'))
    Add-Result 'Profiles: device/storage card moved to Settings' ((-not (Has-Text $root 'Device & storage')) -and (-not (Has-Text $root 'Keyboard compatibility')) -and (-not (Has-Text $root 'Open Kreo Harpy software')))
    $useButtons = @(Get-AllByName $root 'Use profile')
    $enabledUse = @($useButtons | Where-Object { $_.Current.IsEnabled })
    $removeButtons = @(Get-AllByName $root 'Remove')
    Add-Result 'Profiles: one Use profile button per non-active saved slot' (($useButtons.Count -eq 4) -and ($enabledUse.Count -eq 3) -and ($removeButtons.Count -eq 4)) "use=$($useButtons.Count) enabled=$($enabledUse.Count) remove=$($removeButtons.Count)"

    if ($enabledUse.Count -ge 1) {
        Invoke-Control $enabledUse[0] 'use profile 2'
        $switched = Wait-For { ((Get-ConfigText) -match '(?m)^ActiveProfileIndex=1\s*$') -and (Has-Name 'Profile 2 - Work') } 3000
        Add-Result 'Profiles: switching to slot 2 saves active profile' $switched
        Select-NavPage 'Overview'
        $overviewProfile2 = Wait-For { (Has-Name 'Profile 2 - Work') -and (Has-Name 'Slot 2 of 4') -and (Has-Name 'Copy') -and (Has-Name 'Paste') } 3000
        Add-Result 'Overview: live active profile and mouse summary update to slot 2' $overviewProfile2
        Select-NavPage 'Profiles'
        $useNow = @(Get-AllByName $root 'Use profile' | Where-Object { $_.Current.IsEnabled })
        Invoke-Control $useNow[0] 'use profile 1'
        $back = Wait-For { (Get-ConfigText) -match '(?m)^ActiveProfileIndex=0\s*$' } 3000
        Add-Result 'Profiles: switching back to slot 1 saves active profile' $back
    }

    $nameBox = Find-Named $root 'New profile name' 'Edit'
    Add-Result 'Profiles: new profile name box present' ($null -ne $nameBox)
    if ($nameBox) {
        $nameValue = $nameBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
        $createBtn = Find-Named $root 'Create profile' 'Button'
        Add-Result 'Profiles: Create profile button present' ($null -ne $createBtn)
        if ($createBtn) {
            $nameValue.SetValue('M4 Test')
            Invoke-Control $createBtn 'create profile with full slots'
            $fullMsg = Wait-For { Has-Text $root 'All four V7-compatible profile slots are in use. Remove one before creating another.' } 3000
            Add-Result 'Profiles: full-slot create reports clear status' ($fullMsg -and ((Get-ConfigText) -notmatch 'M4 Test'))
            $nameValue.SetValue('')
            Start-Sleep -Milliseconds 250

            $removeAll = @(Get-AllByName $root 'Remove' | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
            if ($removeAll.Count -ge 4) {
                Invoke-Control $removeAll[3] 'remove slot 4'
                Start-Sleep -Milliseconds 700
                $dialogBtn = $null
                foreach ($candidate in (Get-AllByName $root 'Remove profile')) {
                    if ($candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button) { $dialogBtn = $candidate; break }
                }
                if ($null -eq $dialogBtn) {
                    $desktop = [System.Windows.Automation.AutomationElement]::RootElement
                    foreach ($candidate in (Get-AllByName $desktop 'Remove profile')) {
                        if ($candidate.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button) { $dialogBtn = $candidate; break }
                    }
                }
                Add-Result 'Profiles: remove confirmation dialog appears' ($null -ne $dialogBtn)
                if ($dialogBtn) {
                    Invoke-Control $dialogBtn 'confirm remove profile'
                    $removedProfile = Wait-For { ((Get-ConfigText) -match '(?m)^\[Profile3\][\s\S]*?Name=Empty Profile 4') -and (Has-Text $root '3 of 4 slots in use') } 4000
                    Start-Sleep -Milliseconds 300
                    Add-Result 'Profiles: remove clears slot and updates count' ($removedProfile -and (Has-Name 'Profile removed. Its slot is available for a new profile.') -and (Has-Name 'EMPTY')) "removeBtnEnabled=$(Find-Named $root 'Remove')"

                    $nameBox = Find-Named $root 'New profile name' 'Edit'
                    $nameValue = $nameBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)
                    $nameValue.SetValue('M4 Test')
                    Invoke-Control (Find-Named $root 'Create profile' 'Button') 'create M4 Test'
                    $created = Wait-For { ((Get-ConfigText) -match '(?m)^ActiveProfileIndex=3\s*$') -and (Has-Text $root '4 of 4 slots in use') -and (Has-Name 'M4 Test') } 4000
                    Add-Result 'Profiles: create reuses empty slot and activates it' $created "statusSeen=$(Has-Name 'Created profile')"
                    if ($created) {
                        Select-NavPage 'Overview'
                        $overviewNew = Wait-For { (Has-Name 'M4 Test') -and (Has-Name 'Slot 4 of 4') } 3000
                        Add-Result 'Overview: live active profile reflects created profile' $overviewNew
                        Select-NavPage 'Profiles'
                        $resetBtn = Find-Named $root 'Reset active profile' 'Button'
                        Add-Result 'Profiles: Reset active profile button present' ($null -ne $resetBtn)
                        if ($resetBtn) {
                            Invoke-Control $resetBtn 'reset active profile'
                            $resetSeen = Wait-For { Has-Name 'Active profile reset.' } 3000
                            Add-Result 'Profiles: reset reports status and stays alive' ($resetSeen -and -not $proc.HasExited)
                        }
                    }
                }
            }
        }
    }
    Add-Result 'Profiles: process responsive after page tests' (-not $proc.HasExited -and $proc.Responding)

    # ---------- Settings ----------
    Select-NavPage 'Settings'
    Add-Result 'Settings: page structure present' ((Has-Text $root 'Appearance') -and (Has-Text $root 'Pointer & scrolling') -and (Has-Text $root 'Device & storage'))
    Add-Result 'Settings: appearance options and summary present' (($null -ne (Find-Named $root 'System' 'RadioButton')) -and ($null -ne (Find-Named $root 'Light' 'RadioButton')) -and ($null -ne (Find-Named $root 'Dark' 'RadioButton')) -and (Has-Name 'Following the Windows app theme. Changes apply live.') -and (Has-Name 'Theme preference file:') -and (@((Get-AllTextNames $root) | Where-Object { $_ -match 'ui-settings\.json' }).Count -gt 0))
    Add-Result 'Settings: pointer controls present' ((Has-Name 'Windows-wide') -and (Has-Name 'Enhance pointer precision') -and ($null -ne (Find-Named $root 'Reset pointer and scroll' 'Button')) -and ($null -ne (Find-Named $root 'Pointer speed' 'Slider')) -and ($null -ne (Find-Named $root 'Scroll lines per notch' 'Slider')))
    Add-Result 'Settings: device/storage section present' ((Has-Name 'Keyboard compatibility') -and (Has-Name 'Mouse vendor software') -and ($null -ne (Find-Named $root 'Open Kreo Harpy software' 'Button')) -and (Has-Name 'Settings file') -and (@((Get-AllTextNames $root) | Where-Object { $_ -match 'profiles\.ini' }).Count -gt 0))
    $themeRadios = @{}
    foreach ($theme in @('System', 'Light', 'Dark')) {
        foreach ($r in (Get-AllByName $root $theme)) {
            if ($r.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton -and $r.Current.AutomationId -ne '') { $themeRadios[$theme] = $r; break }
            if ($r.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) {
                $rect = $r.Current.BoundingRectangle
                if ($rect.Width -gt 0 -and $rect.Height -gt 0 -and ($themeRadios[$theme] -eq $null)) { $themeRadios[$theme] = $r }
            }
        }
    }
    $themeOk = $true
    foreach ($theme in @('Light', 'Dark', 'System')) {
        $radio = $themeRadios[$theme]
        if ($null -eq $radio) {
            $themeOk = $false
            Add-Result "Settings: theme $theme radio found" $false
            continue
        }
        $selection = $radio.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
        $selection.Select()
        $fileOk = Wait-For { (Get-Content $uiPath -Raw) -match ('"theme"\s*:\s*"' + $theme + '"') } 3000
        Start-Sleep -Milliseconds 450
        $selectedOk = $selection.Current.IsSelected
        Add-Result "Settings: theme $theme selects, saves, and persists visually" ($fileOk -and $selectedOk) "json=$(Get-Content $uiPath -Raw)"
        if (-not ($fileOk -and $selectedOk)) { $themeOk = $false }
    }
    Add-Result 'Settings: process responsive after theme tests' (-not $proc.HasExited -and $proc.Responding)

    if ($Screenshots) {
        Select-NavPage 'Overview'
        [void](Save-Shot 'overview-system')
        Select-NavPage 'Mouse'
        [void](Save-Shot 'mouse')
        Select-NavPage 'Keyboard'
        [void](Save-Shot 'keyboard')
        Select-NavPage 'Profiles'
        [void](Save-Shot 'profiles')
        Select-NavPage 'Settings'
        [void](Save-Shot 'settings')
        foreach ($r in (Get-AllByName $root 'Light')) {
            if ($r.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) {
                $rect = $r.Current.BoundingRectangle
                if ($rect.Width -gt 0 -and $rect.Height -gt 0) {
                    $r.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
                    break
                }
            }
        }
        Start-Sleep -Milliseconds 800
        [void](Save-Shot 'settings-light')
        Select-NavPage 'Overview'
        [void](Save-Shot 'overview-light')
        Select-NavPage 'Settings'
        foreach ($r in (Get-AllByName $root 'System')) {
            if ($r.Current.ControlType -eq [System.Windows.Automation.ControlType]::RadioButton) {
                $rect = $r.Current.BoundingRectangle
                if ($rect.Width -gt 0 -and $rect.Height -gt 0) {
                    $r.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
                    break
                }
            }
        }
        Start-Sleep -Milliseconds 600
    }

    # ---------- Responsive (narrow window) ----------
    $windowRect = New-Object M4Win32+RECT
    [M4Win32]::GetWindowRect($proc.MainWindowHandle, [ref]$windowRect) | Out-Null
    $moved = [M4Win32]::SetWindowPos($proc.MainWindowHandle, [IntPtr]::Zero, $windowRect.Left, $windowRect.Top, 760, 900, 0x0004)
    Start-Sleep -Milliseconds 900
    Add-Result 'Responsive: window resizes to 760x900' ($moved -and -not $proc.HasExited)
    $narrowChecks = @(
        @('Overview', 'Current workspace'),
        @('Mouse', 'Button assignments'),
        @('Keyboard', 'Capture a key'),
        @('Profiles', 'Saved profiles'),
        @('Settings', 'Appearance')
    )
    foreach ($check in $narrowChecks) {
        if (-not $Screenshots) { [void](Bring-CruneFront $proc) }
        Select-NavPage $check[0]
        $seen = Wait-For { Has-Text $root $check[1] } 3000
        $alive = (-not $proc.HasExited) -and $proc.Responding
        Add-Result "Responsive: narrow $($check[0]) page renders" ($seen -and $alive) "alive=$alive"
        if ($Screenshots) { [void](Save-Shot ("narrow-" + $check[0].ToLower())) }
    }
    [M4Win32]::SetWindowPos($proc.MainWindowHandle, [IntPtr]::Zero, $windowRect.Left, $windowRect.Top, 1240, 800, 0x0004) | Out-Null
    Start-Sleep -Milliseconds 700
    Add-Result 'Responsive: window restores to 1240x800' (-not $proc.HasExited -and $proc.Responding)

    # Final state sanity
    Start-Sleep -Milliseconds 400
    Add-Result 'Process: survived full verification run' (-not $proc.HasExited -and $proc.Responding)

    $afterDumps = @(Get-ChildItem $dumpsDir -Filter 'CRUNE*.dmp' -File -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName)
    $newDumps = @($afterDumps | Where-Object { $_ -notin $beforeDumps })
    Add-Result 'Diagnostics: no new CRUNE crash dump' ($newDumps.Count -eq 0) ($newDumps -join ', ')
}
catch {
    Add-Result 'Unhandled test error' $false $_.Exception.Message
    Write-Output ('STACK: ' + $_.ScriptStackTrace)
}
finally {
    if ($proc -and -not $proc.HasExited) {
        try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch { }
    }
    Stop-Crune
    if (Test-Path (Join-Path $backupDir 'profiles.ini')) {
        Copy-Item (Join-Path $backupDir 'profiles.ini') $profilesPath -Force
        Copy-Item (Join-Path $backupDir 'ui-settings.json') $uiPath -Force
    }
    $logPath = Join-Path $workDir "m4-verify-$Label.txt"
    New-Item -ItemType Directory -Path $workDir -Force | Out-Null
    $results | Set-Content -Path $logPath -Encoding UTF8
    Write-Output "SUMMARY($Label): failures=$failures total=$($results.Count) log=$logPath"
    if ($failures -gt 0) { exit 1 }
}
