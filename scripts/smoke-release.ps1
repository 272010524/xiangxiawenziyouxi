param(
    [string]$ReleaseDir = "releases"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root

$releasePath = Join-Path $root $ReleaseDir
if (-not (Test-Path $releasePath)) { throw "发布目录不存在: $releasePath" }

$exePath = Join-Path $releasePath "Xiuxian.exe"
if (-not (Test-Path $exePath)) { throw "主程序不存在: $exePath" }

$commandsPath = Join-Path $root "data\assets\game\commands.json"
if (-not (Test-Path $commandsPath)) { throw "commands.json 不存在: $commandsPath" }
$commands = Get-Content $commandsPath -Raw | ConvertFrom-Json
$cmdCount = @($commands.commands).Count
if ($cmdCount -lt 346) { throw "commands.json 数量异常: $cmdCount (期望 >=346)" }

$releaseCommands = Join-Path $releasePath "data\assets\game\commands.json"
if (-not (Test-Path $releaseCommands)) { throw "发布包 commands.json 缺失: $releaseCommands" }
$releaseCmdCount = @((Get-Content $releaseCommands -Raw | ConvertFrom-Json).commands).Count
if ($releaseCmdCount -lt 346) { throw "发布包 commands.json 数量异常: $releaseCmdCount (期望 >=346)" }

$doctorLastRun = Join-Path $releasePath "data\ephemeral\doctor-last-run.json"
if (Test-Path $doctorLastRun) { throw "发布包不应包含运行态 doctor-last-run.json" }

$configPath = Join-Path $root "data\assets\config\appsettings.json"
if (-not (Test-Path $configPath)) { throw "核心配置不存在: $configPath" }

$statsJson = Join-Path $root "docs\generated\project-stats.json"
$statsMd = Join-Path $root "docs\generated\project-stats.md"
if (-not (Test-Path $statsJson) -or -not (Test-Path $statsMd)) { throw "generated stats 缺失" }

$version = (Get-Content (Join-Path $root "VERSION") -Raw).Trim()
$buildInfoPath = Join-Path $releasePath "build-info.json"
if (-not (Test-Path $buildInfoPath)) { throw "build-info.json 缺失" }
$buildInfo = Get-Content $buildInfoPath -Raw | ConvertFrom-Json
if ($buildInfo.version -ne $version) { throw "版本不一致: VERSION=$version build-info=$($buildInfo.version)" }

$bad = Get-ChildItem $releasePath -Recurse -File | Where-Object {
    $_.Name -match '(\.copy|\.bak|backup|old)\.' -and
    $_.Name -ne "bot_settings.bak.json"
}
if ($bad.Count -gt 0) { throw "发布包包含可疑备份文件: $($bad[0].FullName)" }

dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -c Release -- stats
if ($LASTEXITCODE -ne 0) { throw "Doctor stats 未通过" }
dotnet run --project tools/Xiuxian.Tools.Doctor/Xiuxian.Tools.Doctor.csproj -c Release -- check
if ($LASTEXITCODE -ne 0) { throw "Doctor check 未通过" }

Write-Host "Smoke release passed: $releasePath (version $version, commands=$cmdCount)" -ForegroundColor Green
