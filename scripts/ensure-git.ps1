# 检查本机 Git 是否可用（发布存档前置条件）

$ErrorActionPreference = "Stop"

try {
    $ver = git --version 2>&1
    Write-Host "OK $ver" -ForegroundColor Green
    if (-not (Test-Path (Join-Path (Split-Path -Parent $PSScriptRoot) ".git"))) {
        Write-Host "WARN 当前目录不是 Git 仓库" -ForegroundColor Yellow
        exit 1
    }
    exit 0
} catch {
    Write-Host "FAIL 未找到 git。请安装 Git for Windows: https://git-scm.com/download/win" -ForegroundColor Red
    exit 1
}
