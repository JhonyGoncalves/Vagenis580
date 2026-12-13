# Vagenis580 - Runner oficial da bateria de testes (Integridade + Desempenho + Fidelidade Grafica)
# Uso:
#   powershell -ExecutionPolicy Bypass -File tests\run_all.ps1
#   powershell -ExecutionPolicy Bypass -File tests\run_all.ps1 -LogsDir "C:\caminho\logs" -CapturesDir "C:\caminho\prints"
param(
    [string]$LogsDir = "",
    [string]$CapturesDir = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$failed = 0

Write-Host "============================================================"
Write-Host " Vagenis580 - Bateria de Testes (pre-release 1.0)"
Write-Host "============================================================"

Write-Host "`n[1/3] Integridade estrutural, patches e build do lancador..."
python "$PSScriptRoot\test_integrity.py"
if ($LASTEXITCODE -ne 0) { $failed++ }

Write-Host "`n[2/3] Fidelidade grafica e detector de artefatos..."
python "$PSScriptRoot\test_visual_fidelity.py" --self-test
if ($LASTEXITCODE -ne 0) { $failed++ }
if ($CapturesDir -and (Test-Path $CapturesDir)) {
    python "$PSScriptRoot\test_visual_fidelity.py" --dir "$CapturesDir" --json-out "$root\build\visual_report.json"
    if ($LASTEXITCODE -ne 0) { $failed++ }
}

Write-Host "`n[3/3] Analisador de desempenho e estabilidade (logs)..."
python "$PSScriptRoot\bench_performance.py" --self-test
if ($LASTEXITCODE -ne 0) { $failed++ }
if ($LogsDir -and (Test-Path $LogsDir)) {
    python "$PSScriptRoot\bench_performance.py" --logs "$LogsDir" --json-out "$root\build\perf_report.json"
    if ($LASTEXITCODE -ne 0) { $failed++ }
}

Write-Host "`n============================================================"
if ($failed -eq 0) {
    Write-Host " RESULTADO FINAL: TODOS OS TESTES PASSARAM" -ForegroundColor Green
    exit 0
} else {
    Write-Host " RESULTADO FINAL: $failed SUITE(S) FALHARAM" -ForegroundColor Red
    exit 1
}
