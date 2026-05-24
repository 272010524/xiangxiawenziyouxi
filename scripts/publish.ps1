# 编译并发布到 releases/v{版本}/
param(
    [string]$Version = "",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot

Set-Location $Root

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = (Get-Content -Path (Join-Path $Root "VERSION") -Raw).Trim()
}

Write-Host "==> 仙途修真 发布 v$Version" -ForegroundColor Cyan

# 同步 VERSION 到 Directory.Build.props
$propsPath = Join-Path $Root "Directory.Build.props"
$props = Get-Content -Path $propsPath -Raw -Encoding UTF8
$props = $props -replace '<Version>[\d\.]+</Version>', "<Version>$Version</Version>"
$props = $props -replace '<AssemblyVersion>[\d\.]+</AssemblyVersion>', "<AssemblyVersion>$Version.0</AssemblyVersion>"
$props = $props -replace '<FileVersion>[\d\.]+</FileVersion>', "<FileVersion>$Version.0</FileVersion>"
$props = $props -replace '<InformationalVersion>[\d\.]+</InformationalVersion>', "<InformationalVersion>$Version</InformationalVersion>"
[System.IO.File]::WriteAllText($propsPath, $props, [System.Text.UTF8Encoding]::new($false))
Set-Content -Path (Join-Path $Root "VERSION") -Value $Version -Encoding UTF8 -NoNewline

dotnet restore Xiuxian.sln
dotnet build Xiuxian.sln -c $Configuration --no-restore
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$publishDir = Join-Path $Root "releases\v$Version"
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
New-Item -ItemType Directory -Path $publishDir | Out-Null

$outProject = Join-Path $Root "src\Xiuxian.Desktop\Xiuxian.Desktop.csproj"
dotnet publish $outProject -c $Configuration -o $publishDir --self-contained false -p:Version=$Version

# 确保 data 完整
$dataSrc = Join-Path $Root "data"
$dataDst = Join-Path $publishDir "data"
if (Test-Path $dataDst) { Remove-Item $dataDst -Recurse -Force }
Copy-Item $dataSrc $dataDst -Recurse -Force

# 构思原文归档（通过特征文件定位目录，避免脚本编码问题）
$gousiDst = Join-Path $dataDst "assets\source\gousi"
$gousiSrc = Get-ChildItem -Path $Root -Directory -ErrorAction SilentlyContinue |
    Where-Object { Test-Path (Join-Path $_.FullName '构思细节.txt') } |
    Select-Object -First 1
if ($gousiSrc) {
    New-Item -ItemType Directory -Path $gousiDst -Force | Out-Null
    Copy-Item -Path (Join-Path $gousiSrc.FullName '*') -Destination $gousiDst -Recurse -Force
}

# 版本清单
@{
    version = $Version
    publishedAt = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    configuration = $Configuration
    output = $publishDir
} | ConvertTo-Json | Set-Content (Join-Path $publishDir "build-info.json") -Encoding UTF8

# 快捷启动说明
@"
仙途修真 v$Version
================
1. 运行 Xiuxian.exe
2. 使用 inject 登录微信，回调 http://127.0.0.1:5000/api/recvMsg
3. 群内发送【注册】开始游戏

数据目录: data\
日志目录: data\ephemeral\logs\
"@ | Set-Content (Join-Path $publishDir "使用说明.txt") -Encoding UTF8

# 发布说明
$releaseNotesInPublish = Join-Path $publishDir "RELEASE_NOTES.md"
$releaseNotesSrc = Join-Path $Root "releases\v$Version\RELEASE_NOTES.md"
if (-not (Test-Path $releaseNotesInPublish)) {
    if (Test-Path $releaseNotesSrc) {
        Copy-Item -Path $releaseNotesSrc -Destination $releaseNotesInPublish -Force
    } else {
        "# v$Version`n`nSee CHANGELOG.md in repository root." | Set-Content $releaseNotesInPublish -Encoding UTF8
    }
}

Write-Host "==> Published: $publishDir" -ForegroundColor Green
Get-ChildItem $publishDir -Name | Select-Object -First 15
