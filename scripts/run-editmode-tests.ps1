[CmdletBinding()]
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "unity"
$reportDirectory = Join-Path $repoRoot "results\test-reports"
$reportPath = Join-Path $reportDirectory "editmode-results.xml"
$logPath = Join-Path $reportDirectory "editmode-tests.log"

if (-not (Test-Path -LiteralPath $UnityPath)) {
    throw "Unity Editor not found: $UnityPath"
}
if (-not (Test-Path -LiteralPath (Join-Path $projectPath "ProjectSettings\ProjectVersion.txt"))) {
    throw "Unity project not found: $projectPath"
}

New-Item -ItemType Directory -Force -Path $reportDirectory | Out-Null
& $UnityPath -batchmode -nographics -quit `
    -projectPath $projectPath `
    -runTests -testPlatform EditMode `
    -testResults $reportPath `
    -logFile $logPath
$exitCode = $LASTEXITCODE

if ($exitCode -ne 0) {
    throw "Unity EditMode tests failed with exit code $exitCode. See $logPath"
}
if (-not (Test-Path -LiteralPath $reportPath)) {
    throw "Unity finished without creating $reportPath"
}

[xml]$result = Get-Content -LiteralPath $reportPath
$run = $result.'test-run'
if ([int]$run.failed -ne 0 -or [int]$run.passed -eq 0) {
    throw "Unexpected test result: passed=$($run.passed), failed=$($run.failed)."
}
Write-Host "EditMode tests passed: $($run.passed). Report: $reportPath"
