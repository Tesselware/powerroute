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
$publishScript = Join-Path $PSScriptRoot "publish.ps1"
$publishDirectory = Join-Path $projectRoot "artifacts\publish\$Runtime"
$artifactDirectory = Join-Path $projectRoot "artifacts"
$packageSuffix = if ($SelfContained.IsPresent) { "-self-contained" } else { "" }
$packageName = "PowerRoute-0.3.0-$Runtime$packageSuffix"
$stagingDirectory = Join-Path $artifactDirectory "staging\$packageName"
$zipPath = Join-Path $artifactDirectory "$packageName.zip"

& $publishScript -Configuration $Configuration -Runtime $Runtime -SelfContained:$SelfContained
if ($LASTEXITCODE -ne 0) {
    throw "Publish step failed with exit code $LASTEXITCODE"
}

if (Test-Path -LiteralPath $stagingDirectory) {
    Remove-Item -LiteralPath $stagingDirectory -Recurse -Force
}
if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
New-Item -ItemType Directory -Force -Path $stagingDirectory | Out-Null
Copy-Item -Path (Join-Path $publishDirectory "*") -Destination $stagingDirectory -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "README.md") -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "LICENSE") -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "PRIVACY.md") -Destination $stagingDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot "release\README.md") -Destination (Join-Path $stagingDirectory "RELEASE-README.md") -Force

New-Item -ItemType Directory -Force -Path $artifactDirectory | Out-Null
Compress-Archive -Path (Join-Path $stagingDirectory "*") -DestinationPath $zipPath -CompressionLevel Optimal -Force
Write-Host "Portable package: $zipPath"



