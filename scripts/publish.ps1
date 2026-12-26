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
$projectPath = Join-Path $projectRoot "src\PowerRoute.App\PowerRoute.App.csproj"
$publishDirectory = Join-Path $projectRoot "artifacts\publish\$Runtime"
$selfContainedValue = $SelfContained.IsPresent.ToString().ToLowerInvariant()

New-Item -ItemType Directory -Force -Path (Split-Path $publishDirectory -Parent) | Out-Null
if (Test-Path -LiteralPath $publishDirectory) {
    Remove-Item -LiteralPath $publishDirectory -Recurse -Force
}

Write-Host "Publishing PowerRoute $Configuration for $Runtime"
dotnet publish $projectPath `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained $selfContainedValue `
    --output $publishDirectory `
    -p:PublishSingleFile=false `
    -p:DebugType=None

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "Published files: $publishDirectory"
