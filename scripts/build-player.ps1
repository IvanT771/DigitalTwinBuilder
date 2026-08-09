[CmdletBinding()]
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "unity"
$logDirectory = Join-Path $repoRoot "results\logs"
$outputPath = Join-Path $repoRoot "build\StandaloneWindows64\DigitalTwinBuilder.exe"
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null

& $UnityPath -batchmode -nographics -quit `
    -projectPath $projectPath `
    -buildWindows64Player $outputPath `
    -logFile (Join-Path $logDirectory "player-build.log")
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $outputPath)) {
    throw "StandaloneWindows64 build failed. See results/logs/player-build.log"
}
Write-Host "Player build created: $outputPath"
