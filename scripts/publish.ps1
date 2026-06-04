# 编译并发布到固定目录 releases/（仅更新 exe/dll，保留 data 玩家数据）

param(
    [string]$Version = "",
    [string]$Configuration = "Release",
    [switch]$SelfContained,
    [switch]$FrameworkDependent,
    [string]$Runtime = "win-x64",
    [switch]$ForceGameConfig,
    [switch]$SkipGitArchive
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = (Get-Content -Path (Join-Path $Root "VERSION") -Raw).Trim()
}

$publishDir = Join-Path $Root "releases"
$stagingDir = Join-Path $Root "releases\_staging"

Write-Host "==> 仙途修真 发布 v$Version -> $publishDir" -ForegroundColor Cyan

if (-not $SkipGitArchive) {
    $ensureGit = Join-Path $Root "scripts\ensure-git.ps1"
    if (Test-Path $ensureGit) {
        & $ensureGit
        if ($LASTEXITCODE -ne 0) {
            Write-Host "==> WARN: Git not available; publish continues without archive" -ForegroundColor Yellow
        }
    }
}

# 同步 VERSION 到 Directory.Build.props
$propsPath = Join-Path $Root "Directory.Build.props"
$props = Get-Content -Path $propsPath -Raw -Encoding UTF8
$props = $props -replace '<Version>[\d\.]+</Version>', "<Version>$Version</Version>"
$props = $props -replace '<AssemblyVersion>[\d\.]+</AssemblyVersion>', "<AssemblyVersion>$Version.0</AssemblyVersion>"
$props = $props -replace '<FileVersion>[\d\.]+</FileVersion>', "<FileVersion>$Version.0</FileVersion>"
$props = $props -replace '<InformationalVersion>[\d\.]+</InformationalVersion>', "<InformationalVersion>$Version</InformationalVersion>"
[System.IO.File]::WriteAllText($propsPath, $props, [System.Text.UTF8Encoding]::new($false))
Set-Content -Path (Join-Path $Root "VERSION") -Value $Version -Encoding UTF8 -NoNewline

Write-Host "==> Sync commands.json from DI registry" -ForegroundColor Cyan
$syncProj = Join-Path $Root "scripts\CommandRegistrySync\CommandRegistrySync.csproj"
dotnet run --project $syncProj -c $Configuration -- $Root
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet restore Xiuxian.sln
dotnet build Xiuxian.sln -c $Configuration --no-restore
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (Test-Path $stagingDir) { Remove-Item $stagingDir -Recurse -Force }
New-Item -ItemType Directory -Path $stagingDir | Out-Null

$outProject = Join-Path $Root "src\Xiuxian.Desktop\Xiuxian.Desktop.csproj"
$publishArgs = @(
    "publish", $outProject,
    "-c", $Configuration,
    "-o", $stagingDir,
    "-p:Version=$Version"
)
# Default to single-file self-contained for distribution. Use -FrameworkDependent to opt out.
if ($FrameworkDependent) {
    $publishArgs += @("--self-contained", "false")
} else {
    $publishArgs += @("--self-contained", "true", "-r", $Runtime, "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true")
}
dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

New-Item -ItemType Directory -Path $publishDir -Force | Out-Null

# Single-file releases bundle Xiuxian assemblies into Xiuxian.exe. Remove stale
# project DLLs left by older framework-dependent builds so old timestamps do not
# confuse Hook/runtime diagnosis.
if (-not $FrameworkDependent) {
    Get-ChildItem -Path $publishDir -File -Filter "Xiuxian*.dll" -ErrorAction SilentlyContinue |
        Remove-Item -Force
}

# 仅覆盖程序文件，不删除 data/
Get-ChildItem -Path $stagingDir -File | ForEach-Object {
    Copy-Item -Path $_.FullName -Destination (Join-Path $publishDir $_.Name) -Force
}
foreach ($dirName in @("runtimes")) {
    $src = Join-Path $stagingDir $dirName
    if (Test-Path $src) {
        $dst = Join-Path $publishDir $dirName
        if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
        Copy-Item -Path $src -Destination $dst -Recurse -Force
    }
}

Remove-Item $stagingDir -Recurse -Force

# --- data：保留数据库、bot_settings、日志；同步玩法 JSON ---
$dataSrc = Join-Path $Root "data"
$dataDst = Join-Path $publishDir "data"

# 若从未发布过 data，尝试从最近一次版本子目录迁移
if (-not (Test-Path $dataDst)) {
    $legacyData = Get-ChildItem -Path $publishDir -Directory -Filter "v*" -ErrorAction SilentlyContinue |
        Where-Object { Test-Path (Join-Path $_.FullName "data") } |
        Sort-Object Name -Descending |
        Select-Object -First 1
    if ($legacyData) {
        Write-Host "==> 从 $($legacyData.Name) 迁移已有 data/" -ForegroundColor Yellow
        Copy-Item -Path (Join-Path $legacyData.FullName "data") -Destination $dataDst -Recurse -Force
    } else {
        Copy-Item -Path $dataSrc -Destination $dataDst -Recurse -Force
    }
}

# 始终更新 game/*.json（数值表），不覆盖 db / bot_settings / appsettings / logs
if (-not (Test-Path $dataDst)) {
    New-Item -ItemType Directory -Path $dataDst -Force | Out-Null
}
$gameSrc = Join-Path $dataSrc "assets\game"
$gameDst = Join-Path $dataDst "assets\game"
if (Test-Path $gameSrc) {
    New-Item -ItemType Directory -Path $gameDst -Force | Out-Null
    # By default keep runtime-tuned configs; release builds can pass -ForceGameConfig to sync all latest game JSON.
    $alwaysSyncGameFiles = @("commands.json")
    Get-ChildItem -Path $gameSrc -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($gameSrc.Length).TrimStart('\','/')
        $dst = Join-Path $gameDst $rel
        $fileName = Split-Path $rel -Leaf
        if ($ForceGameConfig -or -not (Test-Path $dst) -or ($alwaysSyncGameFiles -contains $fileName)) {
            New-Item -ItemType Directory -Path (Split-Path $dst -Parent) -Force | Out-Null
            Copy-Item -Path $_.FullName -Destination $dst -Force
        }
    }
}

# appsettings: copy template only when target missing
$cfgDst = Join-Path $dataDst "assets\config\appsettings.json"
$cfgSrc = Join-Path $dataSrc "assets\config\appsettings.json"
if ((Test-Path $dataSrc) -and (Test-Path $cfgSrc) -and -not (Test-Path $cfgDst)) {
    New-Item -ItemType Directory -Path (Split-Path $cfgDst -Parent) -Force | Out-Null
    Copy-Item -Path $cfgSrc -Destination $cfgDst -Force
}
elseif ((Test-Path $cfgSrc) -and (Test-Path $cfgDst)) {
    # Keep machine-specific paths, but sync safe Hook hot-path defaults that affect duplicate inbound load.
    try {
        $srcCfg = Get-Content $cfgSrc -Raw | ConvertFrom-Json
        $dstCfg = Get-Content $cfgDst -Raw | ConvertFrom-Json
        if ($srcCfg.Hook -and $dstCfg.Hook -and $srcCfg.Hook.ReceiveMode) {
            $dstCfg.Hook.ReceiveMode = $srcCfg.Hook.ReceiveMode
            foreach ($name in @(
                "TcpPort",
                "TcpFallbackPort",
                "TcpListenAddress",
                "EnableTcpListener",
                "TcpConnectWhenPortBusy",
                "TcpDualConnect",
                "HttpCallbackIncludeRecvPath",
                "EnableSessionRecovery",
                "SessionRecoveryMaxAttempts",
                "OrphanTcpRecoverySeconds",
                "EnableHookApiProbe",
                "PassiveStatusIntervalSeconds",
                "HealthCheckIntervalSeconds"
            )) {
                if ($srcCfg.Hook.PSObject.Properties.Name -contains $name) {
                    $value = $srcCfg.Hook.$name
                    if ($dstCfg.Hook.PSObject.Properties.Name -contains $name) {
                        $dstCfg.Hook.$name = $value
                    }
                    else {
                        $dstCfg.Hook | Add-Member -NotePropertyName $name -NotePropertyValue $value
                    }
                }
            }
            $dstCfg | ConvertTo-Json -Depth 20 | Set-Content $cfgDst -Encoding UTF8
        }
    }
    catch {
        Write-Warning "appsettings ReceiveMode sync skipped: $($_.Exception.Message)"
    }
}

# 确保 db、logs 目录存在
foreach ($sub in @("assets\db", "assets\config", "ephemeral\logs")) {
    New-Item -ItemType Directory -Path (Join-Path $dataDst $sub) -Force | Out-Null
}

# 构思原文归档
$gousiDst = Join-Path $dataDst "assets\source\gousi"
$gousiSrc = Get-ChildItem -Path $Root -Directory -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.FullName '构思细节.txt') } |
    Select-Object -First 1
if ($gousiSrc) {
    New-Item -ItemType Directory -Path $gousiDst -Force | Out-Null
    Copy-Item -Path (Join-Path $gousiSrc.FullName '*') -Destination $gousiDst -Recurse -Force
}

$gitCommit = ""
try {
    $gitCommit = (git -C $Root rev-parse --short HEAD 2>$null).Trim()
} catch { }

@{
    version = $Version
    publishedAt = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    gitCommit = $gitCommit
    configuration = $Configuration
    selfContained = -not [bool]$FrameworkDependent
    runtime = if ($FrameworkDependent) { "framework-dependent" } else { $Runtime }
    output = $publishDir
} | ConvertTo-Json | Set-Content (Join-Path $publishDir "build-info.json") -Encoding UTF8

$readmeLines = @(
    "Xiuxian v$Version",
    "================",
    "1. Run Xiuxian.exe in this folder (data\ is kept on upgrade)",
    "2. Manually inject WeChat Hook; callback http://127.0.0.1:5000/api/recvMsg",
    "3. Bind groups in UI, then send [register] in group chat",
    "",
    "DB: data\assets\db\xiuxian.db",
    "Logs: data/ephemeral/logs/",
    ""
)
if ($FrameworkDependent) {
    $readmeLines += "Runtime: requires .NET 8 Desktop"
} else {
    $readmeLines += "Runtime: self-contained (no .NET install needed on new PC)"
}
$readmeLines | Set-Content (Join-Path $publishDir "README-RUN.txt") -Encoding UTF8

Write-Host "==> Published: $publishDir" -ForegroundColor Green
Write-Host "==> Version $Version (data preserved)" -ForegroundColor Green
Get-ChildItem $publishDir -Name | Select-Object -First 12

if (-not $SkipGitArchive) {
    $archiveScript = Join-Path $Root "scripts\archive-release.ps1"
    if (Test-Path $archiveScript) {
        Write-Host "==> Git archive (commit + tag)..." -ForegroundColor Cyan
        & $archiveScript -Version $Version -Root $Root
        if ($LASTEXITCODE -ne 0) {
            Write-Host "==> Git archive FAILED (publish output is ready)" -ForegroundColor Red
            exit $LASTEXITCODE
        }
    }
}
