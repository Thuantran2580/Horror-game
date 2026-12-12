<#
.SYNOPSIS
    Huấn luyện cục bộ Bà Peake bằng ML-Agents PPO (headless, CPU 4 luồng, không cần Unity Editor).
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Tools\ML\rl\train_peake.ps1 -Minutes 30 -RunId peake_smoke
    powershell -ExecutionPolicy Bypass -File Tools\ML\rl\train_peake.ps1 -Steps 5000000 -Minutes 540 -RunId peake_ppo -Resume
#>
param(
    [int]$Steps = 0,
    [double]$Minutes = 600,
    [string]$RunId = "peake_ppo",
    [switch]$Resume
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = (Resolve-Path (Join-Path $ScriptDir "..\..\..")).Path
$VenvPy = Join-Path $RepoRoot "Tools\ML\.venv-rl\Scripts\python.exe"
$RunnerPy = Join-Path $ScriptDir "run_train.py"
$ConfigYaml = Join-Path $ScriptDir "peake_ppo.yaml"
$EnvExe = Join-Path $RepoRoot "Builds\RLArena\BW_RLArena.exe"
$ResultsDir = Join-Path $ScriptDir "results"
$OutDir = Join-Path $ScriptDir "out"

if (!(Test-Path $VenvPy)) {
    Write-Error "Không tìm thấy venv RL tại $VenvPy"
    exit 1
}
if (!(Test-Path $EnvExe)) {
    Write-Error "Không tìm thấy bản build môi trường tại $EnvExe. Hãy chạy BlackwoodBuildTools.BuildRLArena() trước."
    exit 1
}

$pyArgs = @(
    $RunnerPy,
    "--config", $ConfigYaml,
    "--env", $EnvExe,
    "--run-id", $RunId,
    "--results-dir", $ResultsDir,
    "--out-dir", $OutDir,
    "--minutes", $Minutes,
    "--num-envs", "4",
    "--time-scale", "20",
    "--threads", "4"
)
if ($Steps -gt 0) {
    $pyArgs += @("--steps", $Steps)
}
if ($Resume) {
    $pyArgs += "--resume"
}

& $VenvPy @pyArgs
exit $LASTEXITCODE
