param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

Write-Host "== smoke-battlefield-combat: build ==" -ForegroundColor Cyan
dotnet build Xiuxian.sln -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "build failed" }

Write-Host "== smoke-battlefield-combat: tests ==" -ForegroundColor Cyan
dotnet test tests/Xiuxian.Game.Tests/Xiuxian.Game.Tests.csproj -c $Configuration --no-build `
    --filter "FullyQualifiedName~BattlefieldPhase17"
if ($LASTEXITCODE -ne 0) { throw "battlefield tests failed" }

Write-Host "Smoke battlefield combat passed." -ForegroundColor Green
