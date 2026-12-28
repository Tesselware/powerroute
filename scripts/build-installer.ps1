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
$installerProject = Join-Path $projectRoot "src\PowerRoute.Installer\PowerRoute.Installer.csproj"
$payloadPath = Join-Path $projectRoot "artifacts\PowerRoute-0.3.0-win-x64-self-contained.zip"
$payloadDirectory = Join-Path $projectRoot "src\PowerRoute.Installer\Payload"
$installerOutput = Join-Path $projectRoot "artifacts\installer"
$installerExe = Join-Path $installerOutput "PowerRoute-0.3.0-Setup.exe"

& $packageScript -Configuration $Configuration -Runtime $Runtime -SelfContained
if ($LASTEXITCODE -ne 0) {
    throw "Package step failed with exit code $LASTEXITCODE"
}
if (-not (Test-Path -LiteralPath $payloadPath)) {
    throw "Self-contained payload was not created: $payloadPath"
}

New-Item -ItemType Directory -Force -Path $payloadDirectory,$installerOutput | Out-Null
Copy-Item -LiteralPath $payloadPath -Destination (Join-Path $payloadDirectory (Split-Path $payloadPath -Leaf)) -Force

$publishDirectory = Join-Path $projectRoot "artifacts\installer-build"
if (Test-Path -LiteralPath $publishDirectory) {
    Remove-Item -LiteralPath $publishDirectory -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $publishDirectory | Out-Null

dotnet publish $installerProject `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    --output $publishDirectory `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None

if ($LASTEXITCODE -ne 0) {
    throw "Installer publish failed with exit code $LASTEXITCODE"
}

$publishedSetup = Join-Path $publishDirectory "PowerRouteSetup.exe"
if (-not (Test-Path -LiteralPath $publishedSetup)) {
    throw "Installer EXE was not produced: $publishedSetup"
}
Copy-Item -LiteralPath $publishedSetup -Destination $installerExe -Force
Write-Host "Installer EXE: $installerExe"
