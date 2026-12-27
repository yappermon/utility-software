$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$src = Join-Path $PSScriptRoot "Program.cs"
$ico = Join-Path $PSScriptRoot "logo.ico"
$outExe = Join-Path $PSScriptRoot "CRUNE.exe"

Write-Host "Compiling CRUNE.exe with logo.ico..."
& $csc /target:winexe /optimize+ /win32icon:$ico /out:$outExe /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $src
if ($LASTEXITCODE -ne 0) { throw "Compilation failed." }

Write-Host "Build succeeded: $outExe"
