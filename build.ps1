#Requires -Version 5.1
<#
.SYNOPSIS
  Builds Net Monitor into a self-contained (or framework-dependent) installer,
  creates a source archive, and stages both in releases\ (flat).

.PARAMETER Version
  Version to build (defaults to <Version> in NetMonitor.csproj).

.PARAMETER Arch
  Target architecture: x64 or arm64. Default x64.

.PARAMETER FrameworkDependent
  Build a small installer that needs the .NET 10 Desktop Runtime instead of
  bundling the runtime (single-file self-contained is the default).

.PARAMETER ISCCPath
  Path to ISCC.exe (Inno Setup 6). Auto-detects common locations.

.EXAMPLE
  .\build.ps1              # current version, self-contained x64
  .\build.ps1 -Version 1.2.5 -Arch x64
#>
[CmdletBinding()]
param(
    [string]$Version = "",
    [ValidateSet("x64", "arm64")][string]$Arch = "x64",
    [switch]$FrameworkDependent,
    [string]$ISCCPath = ""
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $repoRoot

# ---- Resolve version ----
if (-not $Version) {
    $csproj = Get-Content "NetMonitor.csproj" -Raw
    if ($csproj -match '<Version>([^<]+)</Version>') { $Version = $Matches[1] }
}
if (-not $Version) { throw "Version not found. Pass -Version or set <Version> in NetMonitor.csproj." }

Write-Host "Building Net Monitor v$Version ($Arch)..." -ForegroundColor Cyan

# ---- Stamp version into csproj + iss ----
$csprojText = Get-Content "NetMonitor.csproj" -Raw
$csprojText = $csprojText -replace '<Version>[^<]*</Version>', "<Version>$Version</Version>"
Set-Content -Path "NetMonitor.csproj" -Value $csprojText -NoNewline

$issPath = "NetMonitor.iss"
$issText = Get-Content $issPath -Raw
$issText = $issText -replace '#define MyAppVersion "[^"]*"', "#define MyAppVersion ""$Version"""
Set-Content -Path $issPath -Value $issText -NoNewline

# ---- Check prerequisites ----
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "dotnet SDK not found on PATH." }

if (-not $ISCCPath) {
    $candidates = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )
    $ISCCPath = $candidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (-not $ISCCPath) { throw "Inno Setup 6 (ISCC.exe) not found. Pass -ISCCPath or install Inno Setup 6." }

# ---- Publish ----
if (Test-Path "publish") { Remove-Item -Recurse -Force "publish" }
Write-Host "Publishing..." -ForegroundColor Cyan
if ($FrameworkDependent) {
    dotnet publish -c Release -r "win-$Arch" --self-contained false -o publish
}
else {
    dotnet publish -c Release -r "win-$Arch" --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:IncludeAllContentForSelfExtract=true `
        -o publish
}
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

# ---- Installer ----
Write-Host "Compiling installer..." -ForegroundColor Cyan
& $ISCCPath $issPath
if ($LASTEXITCODE -ne 0) { throw "Inno Setup compile failed." }

$exe = "dist\NetMonitorSetup-$Version.exe"
if (-not (Test-Path -LiteralPath $exe)) { throw "Installer not produced: $exe" }

# ---- Source archive ----
$srcZip = "dist\NetMonitor-$Version-src.zip"
$stage = Join-Path $env:TEMP "netmonitor-src-$Version"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Path $stage | Out-Null

$includeFiles = Get-ChildItem -LiteralPath $repoRoot -File | Where-Object {
    $_.Name -match '\.(cs|csproj|iss|ico|png|md)$' -or
    $_.Name -in @('LICENSE', '.gitignore', '.gitattributes', 'build.ps1')
}
foreach ($f in $includeFiles) { Copy-Item -LiteralPath $f.FullName -Destination $stage }
if (Test-Path ".github") { Copy-Item -Recurse ".github" -Destination $stage }

Compress-Archive -Path "$stage\*" -DestinationPath $srcZip -Force
Remove-Item -Recurse -Force $stage

# ---- Stage into releases\ (flat) ----
$relDir = Join-Path $repoRoot "releases"
if (-not (Test-Path $relDir)) { New-Item -ItemType Directory -Path $relDir | Out-Null }
Copy-Item -LiteralPath $exe -Destination (Join-Path $relDir (Split-Path $exe -Leaf))
Copy-Item -LiteralPath $srcZip -Destination (Join-Path $relDir (Split-Path $srcZip -Leaf))

# ---- Report ----
$exeHash = Get-FileHash -LiteralPath $exe -Algorithm SHA256
$zipHash = Get-FileHash -LiteralPath $srcZip -Algorithm SHA256
Write-Host ""
Write-Host "Build complete:" -ForegroundColor Green
Write-Host "  Installer : $exe"
Write-Host "  Source    : $srcZip"
Write-Host ""
Write-Host "SHA-256 (installer): $($exeHash.Hash)"
Write-Host "SHA-256 (source)  : $($zipHash.Hash)"