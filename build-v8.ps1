$ErrorActionPreference = "Stop"

$solution = Join-Path $PSScriptRoot "CRUNE.sln"
$testProject = Join-Path $PSScriptRoot "CRUNE.Tests\CRUNE.Tests.csproj"
$appProject = Join-Path $PSScriptRoot "CRUNE.App\CRUNE.App.csproj"

Write-Host "Restoring CRUNE V8..."
dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw "Restore failed." }

Write-Host "Running CRUNE Core tests..."
dotnet test $testProject --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Tests failed." }

Write-Host "Building CRUNE V8..."
dotnet build $appProject --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Build failed." }
