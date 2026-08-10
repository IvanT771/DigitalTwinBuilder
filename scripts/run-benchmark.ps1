[CmdletBinding()]
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "unity"
$rawDirectory = Join-Path $repoRoot "results\raw"
$derivedDirectory = Join-Path $repoRoot "results\derived"
$logDirectory = Join-Path $repoRoot "results\logs"
$logPath = Join-Path $logDirectory "benchmarks.log"

New-Item -ItemType Directory -Force -Path $rawDirectory, $derivedDirectory, $logDirectory | Out-Null
& $UnityPath -batchmode -nographics -quit `
    -projectPath $projectPath `
    -executeMethod DigitalTwinBuilder.Benchmarks.Editor.ReproducibleBenchmarkRunner.RunAll `
    -logFile $logPath
$exitCode = $LASTEXITCODE
if ($exitCode -ne 0) {
    throw "Unity benchmarks failed with exit code $exitCode. See $logPath"
}

$unityResults = Join-Path $projectPath "BenchmarkResults"
Get-ChildItem -LiteralPath $unityResults -File | Where-Object {
    $_.Name -match '^(public_|drone_).*(raw|assignments|metadata|manual_action_protocol).*\.(csv|json)$'
} | Copy-Item -Destination $rawDirectory -Force

& python (Join-Path $PSScriptRoot "analyze-results.py") --raw $rawDirectory --output $derivedDirectory
if ($LASTEXITCODE -ne 0) {
    throw "Raw benchmark analysis failed."
}
Write-Host "Benchmark artifacts: $rawDirectory and $derivedDirectory"
