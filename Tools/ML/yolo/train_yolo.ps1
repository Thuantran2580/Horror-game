<#
.SYNOPSIS
    Huấn luyện YOLOv8n phát hiện Bà Peake, linh hồn, vật phẩm, chỗ trốn và cửa (không cần Unity Editor).
.EXAMPLE
    powershell -ExecutionPolicy Bypass -File Tools\ML\yolo\train_yolo.ps1 -Epochs 3 -RunName bw_smoke
    powershell -ExecutionPolicy Bypass -File Tools\ML\yolo\train_yolo.ps1 -Epochs 185 -Minutes 540 -RunName bw_yolo
.PARAMETER Resume
    Nạp checkpoint kèm optimizer của cùng RunName; Epochs là tổng số epoch mong muốn.
#>
param(
    [ValidateRange(1, [int]::MaxValue)]
    [int]$Epochs = 185,
    [ValidateScript({ $_ -gt 0 -and -not [double]::IsInfinity($_) })]
    [double]$Minutes = 540,
    [ValidatePattern('^[A-Za-z0-9_-]+$')]
    [string]$RunName = "bw_yolo",
    [switch]$Resume
)

$ErrorActionPreference = "Stop"

$ScriptDir = $PSScriptRoot
$RepoRoot = (Resolve-Path (Join-Path $ScriptDir "..\..\..")).Path
$VenvPy = Join-Path $RepoRoot "Tools\ML\.venv-yolo\Scripts\python.exe"
$RunnerPy = Join-Path $ScriptDir "run_train.py"
$DataYaml = Join-Path $ScriptDir "bw_dataset.yaml"
$RunsDir = Join-Path $ScriptDir "runs"
$OutDir = Join-Path $ScriptDir "out"
$ModelOutDir = $OutDir
if ($RunName -eq "bw_smoke") {
    # KAGGLE_WAIT dùng sự hiện diện của BW_YOLO.onnx trong out/ để nhận mô hình chính thức.
    $ModelOutDir = Join-Path $RunsDir "$RunName\out"
}

if (!(Test-Path $VenvPy)) {
    Write-Error "Không tìm thấy venv YOLO tại $VenvPy"
    exit 1
}
if (!(Test-Path $DataYaml)) {
    Write-Error "Không tìm thấy cấu hình dữ liệu tại $DataYaml"
    exit 1
}

$pyArgs = @(
    $RunnerPy,
    "--data", $DataYaml,
    "--epochs", $Epochs,
    "--minutes", $Minutes.ToString([Globalization.CultureInfo]::InvariantCulture),
    "--run-name", $RunName,
    "--runs-dir", $RunsDir,
    "--out-dir", $OutDir,
    "--model-out-dir", $ModelOutDir
)
if ($Resume) {
    $pyArgs += "--resume"
}

# PyTorch CUDA 12.4 trên Windows đã gặp lỗi stream với API cuDNN v8.
# Giữ tùy chọn của máy gọi nếu đã cấu hình và chỉ áp dụng cho tiến trình huấn luyện.
$previousCudnnApi = $env:TORCH_CUDNN_V8_API_DISABLED
try {
    if ([string]::IsNullOrEmpty($previousCudnnApi)) {
        $env:TORCH_CUDNN_V8_API_DISABLED = '1'
    }
    & $VenvPy @pyArgs
    $trainingExit = $LASTEXITCODE
} finally {
    $env:TORCH_CUDNN_V8_API_DISABLED = $previousCudnnApi
}
if ($trainingExit -ne 0) {
    exit $trainingExit
}

$OnnxPath = Join-Path $ModelOutDir "BW_YOLO.onnx"
if (!(Test-Path $OnnxPath)) {
    Write-Error "Không tìm thấy $OnnxPath sau khi huấn luyện."
    exit 1
}
exit 0
