# CRUNE V10 M1 application-level baseline harness.
# Builds a temporary copy of CRUNE.App/CRUNE.Core with only two isolated-benchmark changes:
#   1. A distinct single-instance mutex so the benchmark can run beside a live installed CRUNE.
#   2. User-data paths redirected to a temporary directory via CRUNE_BENCH_DATA_DIR.
# It never modifies the repository's production sources or the real user profile files.
param(
    [string]$OutputPath = 'benchmarks\results\app-baseline-csharp.json',
    [int]$StartupRuns = 7,
    [int]$IdleSeconds = 5,
    [int]$NavCycles = 3
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class CruneBenchWin32 {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
}
"@

$repo = Split-Path -Parent $PSScriptRoot
$workRoot = Join-Path ([IO.Path]::GetTempPath()) 'crune-v10-app-baseline'
$srcRoot = Join-Path $workRoot 'src'
$dataRoot = Join-Path $workRoot 'data'

if (Test-Path $workRoot) { Remove-Item $workRoot -Recurse -Force }
New-Item -ItemType Directory -Path $srcRoot, $dataRoot -Force | Out-Null

function Copy-SourceTree([string]$name) {
    $src = Join-Path $repo $name
    $dst = Join-Path $srcRoot $name
    Get-ChildItem $src -Recurse -File | Where-Object {
        $_.FullName -notmatch '\\\\(bin|obj)\\\\'
    } | ForEach-Object {
        $relative = $_.FullName.Substring($src.Length).TrimStart('\')
        $target = Join-Path $dst $relative
        $dir = Split-Path -Parent $target
        if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        Copy-Item -LiteralPath $_.FullName -Destination $target -Force
    }
}
Copy-SourceTree 'CRUNE.App'
Copy-SourceTree 'CRUNE.Core'

# Isolate single-instance mutex.
$programPath = Join-Path $srcRoot 'CRUNE.App\Program.cs'
$program = [IO.File]::ReadAllText($programPath)
if (-not $program.Contains('"CRUNEV8SingleInstanceMutex"')) { throw 'Unexpected Program.cs mutex source.' }
$program = $program.Replace('"CRUNEV8SingleInstanceMutex"', '"CRUNEV10M1BaselineMutex"')
[IO.File]::WriteAllText($programPath, $program)

# Isolate persisted user data.
$bindPath = Join-Path $srcRoot 'CRUNE.Core\Configuration\BindConfig.cs'
$bind = [IO.File]::ReadAllText($bindPath)
$bindOld = 'Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CRUNE", "profiles.ini")'
if (-not $bind.Contains($bindOld)) { throw 'Unexpected BindConfig.cs default-path source.' }
$bind = $bind.Replace($bindOld, 'Path.Combine(Environment.GetEnvironmentVariable("CRUNE_BENCH_DATA_DIR") ?? throw new InvalidOperationException("CRUNE_BENCH_DATA_DIR is not set."), "profiles.ini")')
[IO.File]::WriteAllText($bindPath, $bind)

$uiPathSource = Join-Path $srcRoot 'CRUNE.Core\Configuration\UiSettingsStore.cs'
$uiText = [IO.File]::ReadAllText($uiPathSource)
$uiOld = 'System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CRUNE", "ui-settings.json")'
if (-not $uiText.Contains($uiOld)) { throw 'Unexpected UiSettingsStore.cs default-path source.' }
$uiText = $uiText.Replace($uiOld, 'System.IO.Path.Combine(Environment.GetEnvironmentVariable("CRUNE_BENCH_DATA_DIR") ?? throw new InvalidOperationException("CRUNE_BENCH_DATA_DIR is not set."), "ui-settings.json")')
[IO.File]::WriteAllText($uiPathSource, $uiText)

$project = Join-Path $srcRoot 'CRUNE.App\CRUNE.App.csproj'
Write-Output 'Building isolated baseline copy of CRUNE.App (Release)...'
& dotnet build $project --configuration Release --nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Baseline app build failed with exit code $LASTEXITCODE." }
$exe = Join-Path $srcRoot 'CRUNE.App\bin\Release\net10.0-windows10.0.19041.0\win-x64\CRUNE.exe'
if (-not (Test-Path $exe)) { throw "Baseline executable not found: $exe" }

$env:CRUNE_BENCH_DATA_DIR = $dataRoot
$profilePath = Join-Path $dataRoot 'profiles.ini'
$uiFile = Join-Path $dataRoot 'ui-settings.json'

function Find-ByName($root, [string]$name) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}
function Find-ByNameAndType($root, [string]$name, [string]$type) {
    $nameCond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $typeCond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::$type)
    $both = New-Object System.Windows.Automation.AndCondition($nameCond, $typeCond)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $both)
}
function Wait-ForUi([scriptblock]$Probe, [int]$TimeoutMs = 10000) {
    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMs)
    do {
        if (& $Probe) { return $true }
        Start-Sleep -Milliseconds 10
    } while ([DateTime]::UtcNow -lt $deadline)
    return $false
}
function Get-Summary([double[]]$values) {
    if ($values.Count -eq 0) { return $null }
    $sorted = @($values | Sort-Object)
    $p = {
        param([double]$q)
        $idx = [Math]::Ceiling($q / 100.0 * $sorted.Count) - 1
        if ($idx -lt 0) { $idx = 0 }
        if ($idx -ge $sorted.Count) { $idx = $sorted.Count - 1 }
        return $sorted[$idx]
    }
    $mean = ($sorted | Measure-Object -Average).Average
    return [ordered]@{
        count = $sorted.Count
        min = $sorted[0]
        p50 = (& $p 50)
        p95 = (& $p 95)
        p99 = (& $p 99)
        max = $sorted[$sorted.Count - 1]
        mean = $mean
    }
}

$results = [ordered]@{
    timestampUtc = [DateTime]::UtcNow.ToString('o')
    note = 'Measured from an isolated temporary build of CRUNE.App/CRUNE.Core with only the single-instance mutex and user-data directory redirected; no production source or real user data was modified.'
    machine = [ordered]@{
        os = [Environment]::OSVersion.VersionString
        processorCount = [Environment]::ProcessorCount
        clr = [Environment]::Version.ToString()
        exe = 'temporary isolated Release build from v10-development base 3b8d6d1'
    }
    startup = @()
    navigationMs = [ordered]@{}
    visibleIdle = $null
    hiddenIdle = $null
    memoryAfterNavigation = $null
}

$navPlan = @(
    @{ Nav = 'Mouse';    Wait = 'Click timing' },
    @{ Nav = 'Keyboard'; Wait = 'Capture a key' },
    @{ Nav = 'Profiles'; Wait = 'Create profile' },
    @{ Nav = 'Settings'; Wait = 'Appearance' },
    @{ Nav = 'Overview'; Wait = 'Current workspace' }
)

for ($run = 1; $run -le $StartupRuns; $run++) {
    if (Test-Path $profilePath) { Remove-Item $profilePath -Force }
    if (Test-Path $uiFile) { Remove-Item $uiFile -Force }
    $proc = $null
    try {
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $proc = Start-Process -FilePath $exe -PassThru
        $handle = [IntPtr]::Zero
        $deadline = [DateTime]::UtcNow.AddSeconds(15)
        while ([DateTime]::UtcNow -lt $deadline) {
            if ($proc.HasExited) { throw "Baseline process exited during startup with code $($proc.ExitCode)." }
            $proc.Refresh()
            if ($proc.MainWindowHandle -ne 0) { $handle = $proc.MainWindowHandle; break }
            Start-Sleep -Milliseconds 5
        }
        if ($handle -eq [IntPtr]::Zero) { throw 'Main window handle did not appear.' }
        $handleMs = $sw.Elapsed.TotalMilliseconds
        $root = [System.Windows.Automation.AutomationElement]::FromHandle($handle)
        $ready = Wait-ForUi { $null -ne (Find-ByName $root 'Current workspace') } 10000
        if (-not $ready) { throw 'Overview content did not become available.' }
        $readyMs = $sw.Elapsed.TotalMilliseconds
        $sw.Stop()

        Start-Sleep -Milliseconds 1500
        $proc.Refresh()
        $swIdle = [Diagnostics.Stopwatch]::StartNew()
        $cpuStart = $proc.TotalProcessorTime
        $wsStart = $proc.WorkingSet64
        $privStart = $proc.PrivateMemorySize64
        Start-Sleep -Seconds $IdleSeconds
        $proc.Refresh()
        $swIdle.Stop()
        $cpuDelta = $proc.TotalProcessorTime - $cpuStart
        $idle = [ordered]@{
            windowVisible = $true
            wallSeconds = $swIdle.Elapsed.TotalSeconds
            cpuSeconds = $cpuDelta.TotalSeconds
            cpuPercentOfOneCore = $cpuDelta.TotalSeconds / $swIdle.Elapsed.TotalSeconds * 100.0
            workingSetMB = $proc.WorkingSet64 / 1MB
            privateMB = $proc.PrivateMemorySize64 / 1MB
            workingSetDeltaMB = ($proc.WorkingSet64 - $wsStart) / 1MB
            privateDeltaMB = ($proc.PrivateMemorySize64 - $privStart) / 1MB
            threads = $proc.Threads.Count
            handles = $proc.HandleCount
            gcTotalMemoryMB = [GC]::GetTotalMemory($false) / 1MB
        }
        # GC.GetTotalMemory above describes the PowerShell host, not the target process; remove it.
        $idle.Remove('gcTotalMemoryMB')

        if ($run -eq 1) {
            $visibleIdle = $idle
            $results.visibleIdle = $visibleIdle
        }

        # Warm one pass through all pages, then record per-page navigation measurements.
        foreach ($step in $navPlan) {
            $el = Find-ByNameAndType $root $step.Nav 'RadioButton'
            if ($null -eq $el) { throw "Navigation item '$($step.Nav)' not found." }
            $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() | Out-Null
            if (-not (Wait-ForUi { $null -ne (Find-ByName $root $step.Wait) } 5000)) {
                throw "Page '$($step.Nav)' did not show '$($step.Wait)'."
            }
        }

        if ($run -eq 1) {
            for ($cycle = 1; $cycle -le $NavCycles; $cycle++) {
                foreach ($step in $navPlan) {
                    $el = Find-ByNameAndType $root $step.Nav 'RadioButton'
                    if ($null -eq $el) { throw "Navigation item '$($step.Nav)' not found." }
                    $navSw = [Diagnostics.Stopwatch]::StartNew()
                    $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() | Out-Null
                    $shown = Wait-ForUi { $null -ne (Find-ByName $root $step.Wait) } 5000
                    $navSw.Stop()
                    if (-not $shown) { throw "Page '$($step.Nav)' did not return." }
                    if (-not $results.navigationMs.Contains($step.Nav)) { $results.navigationMs[$step.Nav] = @() }
                    $results.navigationMs[$step.Nav] += $navSw.Elapsed.TotalMilliseconds
                }
            }
            $proc.Refresh()
            $results.memoryAfterNavigation = [ordered]@{
                workingSetMB = $proc.WorkingSet64 / 1MB
                privateMB = $proc.PrivateMemorySize64 / 1MB
                threads = $proc.Threads.Count
                handles = $proc.HandleCount
                cpuSecondsSinceStart = $proc.TotalProcessorTime.TotalSeconds
            }

            # Close-to-tray behavior: WM_CLOSE hides the window without exiting.
            [CruneBenchWin32]::PostMessage($handle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
            $hidden = Wait-ForUi { -not [CruneBenchWin32]::IsWindowVisible($handle) } 3000
            if ($hidden) {
                Start-Sleep -Milliseconds 700
                $proc.Refresh()
                $swH = [Diagnostics.Stopwatch]::StartNew()
                $cpuHStart = $proc.TotalProcessorTime
                Start-Sleep -Seconds $IdleSeconds
                $proc.Refresh()
                $swH.Stop()
                $cpuHDelta = $proc.TotalProcessorTime - $cpuHStart
                $results.hiddenIdle = [ordered]@{
                    windowVisible = $false
                    wallSeconds = $swH.Elapsed.TotalSeconds
                    cpuSeconds = $cpuHDelta.TotalSeconds
                    cpuPercentOfOneCore = $cpuHDelta.TotalSeconds / $swH.Elapsed.TotalSeconds * 100.0
                    workingSetMB = $proc.WorkingSet64 / 1MB
                    privateMB = $proc.PrivateMemorySize64 / 1MB
                    threads = $proc.Threads.Count
                    handles = $proc.HandleCount
                }
            }
        }

        $results.startup += [ordered]@{
            run = $run
            coldFirstRun = ($run -eq 1)
            windowHandleMs = $handleMs
            overviewReadyMs = $readyMs
            workingSetMBAtReady = $wsStart / 1MB
            privateMBAtReady = $privStart / 1MB
            visibleIdle = $idle
        }
        Write-Output ("run {0}: handle={1:N1}ms ready={2:N1}ms ws={3:N1}MB priv={4:N1}MB idleCPU={5:N3}%" -f $run, $handleMs, $readyMs, ($wsStart/1MB), ($privStart/1MB), $idle.cpuPercentOfOneCore)
    }
    finally {
        if ($proc -and -not $proc.HasExited) {
            try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch { }
            try { Wait-Process -Id $proc.Id -Timeout 5 -ErrorAction SilentlyContinue } catch { }
        }
        Start-Sleep -Milliseconds 250
    }
}

$warm = @($results.startup | Where-Object { -not $_.coldFirstRun })
$results.startupSummary = [ordered]@{
    allHandleMs = Get-Summary ([double[]]@($results.startup | ForEach-Object { $_.windowHandleMs }))
    allReadyMs = Get-Summary ([double[]]@($results.startup | ForEach-Object { $_.overviewReadyMs }))
    warmHandleMs = Get-Summary ([double[]]@($warm | ForEach-Object { $_.windowHandleMs }))
    warmReadyMs = Get-Summary ([double[]]@($warm | ForEach-Object { $_.overviewReadyMs }))
    warmWorkingSetMBAtReady = Get-Summary ([double[]]@($warm | ForEach-Object { $_.workingSetMBAtReady }))
    warmPrivateMBAtReady = Get-Summary ([double[]]@($warm | ForEach-Object { $_.privateMBAtReady }))
}
$navSummary = [ordered]@{}
foreach ($name in @('Mouse','Keyboard','Profiles','Settings','Overview')) {
    if ($results.navigationMs.Contains($name)) {
        $navSummary[$name] = Get-Summary ([double[]]@($results.navigationMs[$name]))
    }
}
$results.navigationSummary = $navSummary

$outFull = if ([IO.Path]::IsPathRooted($OutputPath)) { $OutputPath } else { Join-Path $repo $OutputPath }
$outDir = Split-Path -Parent $outFull
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
$json = $results | ConvertTo-Json -Depth 12
[IO.File]::WriteAllText($outFull, $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Results written to $outFull"

# Verify real user data was untouched by this harness (paths are isolated, but record hashes).
$realProfiles = Join-Path $env:APPDATA 'CRUNE\profiles.ini'
$realUi = Join-Path $env:LOCALAPPDATA 'CRUNE\ui-settings.json'
foreach ($p in @($realProfiles, $realUi)) {
    if (Test-Path $p) {
        $item = Get-Item $p
        $hash = (Get-FileHash $p -Algorithm SHA256).Hash
        Write-Output ("USERDATA {0}|{1}|{2}|{3}" -f $item.FullName, $item.Length, $item.LastWriteTimeUtc.ToString('o'), $hash)
    }
}
Remove-Item Env:\CRUNE_BENCH_DATA_DIR -ErrorAction SilentlyContinue
if (Test-Path $workRoot) { Remove-Item $workRoot -Recurse -Force -ErrorAction SilentlyContinue }
