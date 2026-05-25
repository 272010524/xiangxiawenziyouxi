# Archive release: git commit + annotated tag vX.Y.Z (local only, no push)

param(
    [Parameter(Mandatory = $true)]
    [string]$Version,
    [string]$Root = "",
    [switch]$SkipTagIfExists,
    [switch]$FullBaseline
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = Split-Path -Parent $PSScriptRoot
}
Set-Location $Root

function Test-GitAvailable {
    try {
        $null = Get-Command git -ErrorAction Stop
        git --version | Out-Null
        return $true
    } catch {
        return $false
    }
}

if (-not (Test-GitAvailable)) {
    Write-Host "==> Git not found; skip archive." -ForegroundColor Yellow
    exit 0
}

if (-not (Test-Path (Join-Path $Root ".git"))) {
    Write-Host "==> Not a git repo; skip archive." -ForegroundColor Yellow
    exit 0
}

$tag = "v$Version"
$summary = (Get-Content (Join-Path $Root "CHANGELOG.md") -Encoding UTF8 -TotalCount 12) -join "`n"
$baselineNote = if ($FullBaseline) { "`n`nFull baseline snapshot (git add -A, respects .gitignore)." } else { "" }
$commitMsg = @"
release: v$Version

$summary$baselineNote
"@.Trim()

if ($FullBaseline) {
    git add -A
    if ($LASTEXITCODE -ne 0) { exit 1 }
} else {
    $stagePaths = @(
        "VERSION",
        "CHANGELOG.md",
        "Directory.Build.props",
        "README.md",
        "Xiuxian.sln",
        ".gitignore",
        ".gitattributes",
        ".github",
        ".cursor/rules",
        ".cursor/skills",
        "src",
        "data/assets",
        "scripts",
        "tests",
        "docs",
        "releases/README.md",
        "releases/README-RUN.txt"
    )
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    foreach ($p in $stagePaths) {
        $full = Join-Path $Root $p
        if (Test-Path $full) {
            git add -A -- $p 2>&1 | Out-Null
        }
    }
    $ErrorActionPreference = $prevEap
}

$status = git status --porcelain 2>$null
if ($status) {
    git commit -m $commitMsg
    if ($LASTEXITCODE -ne 0) {
        Write-Host "==> Git commit FAILED" -ForegroundColor Red
        exit 1
    }
    Write-Host "==> Git commit OK: release v$Version" -ForegroundColor Green
} else {
    Write-Host "==> No changes to commit; tagging HEAD only" -ForegroundColor DarkGray
}

$tagExists = git rev-parse $tag 2>$null
if ($LASTEXITCODE -eq 0) {
    if ($SkipTagIfExists) {
        Write-Host "==> Tag $tag exists; skip" -ForegroundColor DarkGray
        exit 0
    }
    git tag -fa $tag -m "Xiuxian release v$Version"
} else {
    git tag -a $tag -m "Xiuxian release v$Version"
}

if ($LASTEXITCODE -ne 0) {
    Write-Host "==> Git tag FAILED" -ForegroundColor Red
    exit 1
}

$sha = (git rev-parse --short HEAD).Trim()
Write-Host "==> Git archive done: $tag @ $sha (not pushed)" -ForegroundColor Green
