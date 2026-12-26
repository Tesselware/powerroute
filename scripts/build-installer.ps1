[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [ValidateSet("win-x64")]
    [string]$Runtime = "win-x64",
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$packageScript = Join-Path $PSScriptRoot "package.ps1"
$installerScript = Join-Path $projectRoot "installer\PowerRoute.iss"

& $packageScript -Configuration $Configuration -Runtime $Runtime -SelfContained:$SelfContained
if ($LASTEXITCODE -ne 0) {
    throw "Package step failed with exit code $LASTEXITCODE"
}

$iscc = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
if ($null -eq $iscc) {
    Write-Warning "Inno Setup compiler was not found. The portable ZIP is ready and installer\PowerRoute.iss remains available as the reproducible installer source."
    exit 0
}

& $iscc.Source $installerScript
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed with exit code $LASTEXITCODE"
}
Write-Host "Installer build completed."
