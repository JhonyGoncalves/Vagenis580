# Vagenis580 - Runner de Benchmark Automatizado na RX 580 8 GB
# Executa Scenova-Larp.exe em ambiente isolado (build\test-run), captura screenshots
# da janela do jogo e roda bench_performance.py + test_visual_fidelity.py automaticamente.
param(
    [string]$GameDir = "C:\Users\Jhony Estudos\Downloads\gta6\GTA6.Xbox.v1.0.2.1-CYBERLEEK",
    [string]$SourceDataDir = "C:\Users\Jhony Estudos\Downloads\gta6\LMScenova-Larp\data",
    [int]$RunSeconds = 180,
    [int]$CaptureIntervalSec = 25,
    [string]$MeshBankMb = "128",
    [string]$MeshBarrier = "default",
    [string]$StreamBudget = "default",
    [string]$GpuFaultDebug = "off"
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path $root "build\stage\LMScenova-Larp"
$coreExe = Join-Path $stage "bin\Scenova-Larp.exe"
$gameExe = Join-Path $GameDir "game_scarlett_master.exe"

if (-not (Test-Path $coreExe)) { throw "Core nao encontrado: $coreExe" }
if (-not (Test-Path $gameExe)) { throw "Jogo nao encontrado: $gameExe" }

$runDir = Join-Path $root "build\test-run"
$cacheDir = Join-Path $runDir "cache"
$dataDir = Join-Path $runDir "data"
$logsDir = Join-Path $runDir "logs"
$capDir = Join-Path $runDir "captures"

New-Item -ItemType Directory -Force -Path $cacheDir, $dataDir, $logsDir, $capDir | Out-Null
# Limpa logs e capturas anteriores desta sessao de teste
Get-ChildItem $logsDir -File -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem $capDir -File -ErrorAction SilentlyContinue | Remove-Item -Force

# Copia data (saves/settings) apenas se ainda nao existir no ambiente isolado
if ((Test-Path $SourceDataDir) -and -not (Test-Path (Join-Path $dataDir "7952987A"))) {
    Copy-Item -Path "$SourceDataDir\*" -Destination $dataDir -Recurse -Force
}
# Seed pipelines
$pipeDst = Join-Path $cacheDir "pipelines"
New-Item -ItemType Directory -Force -Path $pipeDst | Out-Null
foreach ($pf in @("drawn-pipelines.txt", "quad-pipelines.txt")) {
    $srcP = Join-Path $root "pipelines\$pf"
    if (Test-Path $srcP) { Copy-Item $srcP (Join-Path $pipeDst $pf) -Force }
}

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class WinUtil {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
"@

function Capture-WindowOrScreen([IntPtr]$hwnd, [string]$outFile) {
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $x = $bounds.X; $y = $bounds.Y; $w = $bounds.Width; $h = $bounds.Height
    if ($hwnd -ne [IntPtr]::Zero) {
        $rect = New-Object WinUtil+RECT
        if ([WinUtil]::GetWindowRect($hwnd, [ref]$rect)) {
            $rw = $rect.Right - $rect.Left
            $rh = $rect.Bottom - $rect.Top
            if ($rw -ge 320 -and $rh -ge 200) {
                $x = [Math]::Max(0, $rect.Left)
                $y = [Math]::Max(0, $rect.Top)
                $w = [Math]::Min($rw, $bounds.Width - $x)
                $h = [Math]::Min($rh, $bounds.Height - $y)
            }
        }
    }
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($x, $y, 0, 0, (New-Object System.Drawing.Size($w, $h)))
    $bmp.Save($outFile, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

# Limpa variaveis LARP_/VKD3D_/DXVK_ herdadas no processo atual (isolado neste script)
Get-ChildItem Env: | Where-Object { $_.Name -match "^(LARP_|VKD3D_|DXVK_|RX580_)" } | ForEach-Object { Remove-Item "Env:$($_.Name)" -ErrorAction SilentlyContinue }

$threads = [Math]::Max(4, [Math]::Min(12, [Environment]::ProcessorCount))
$envMap = @{
    "LARP_CACHE_DIR" = $cacheDir
    "LARP_DATA_DIR" = $dataDir
    "LARP_FRAME_RATE" = "30"
    "LARP_FSR_PATH" = (Join-Path $stage "bin\fsr")
    "LARP_DS_TRIGGERS" = "1"
    "LARP_PROMPTS" = "auto"
    "LARP_TRAINER" = "1"
    "LARP_CAPTION_NAME" = "Vagenis580 - Larp"
    "LARP_ALLOW_NO_RT" = "1"
    "VKD3D_SHADER_MODEL" = "6_6"
    "LARP_WINE_NO_SPARSE" = "1"
    "LARP_WORKER_STACK_MB" = "64"
    "LARP_GUARD_HOT" = "20"
    "LARP_MENU_HOLD_MAX_S" = "90"
    "LARP_INDIRECT_BUDGET" = "24"
    "LARP_INDIRECT_MOST_DRAW" = "20"
    "LARP_INDIRECT_DRAW_WORK" = "23"
    "LARP_PIPELINE_WAIT_MS" = "20"
    "LARP_PIPELINE_DROP_LATE" = "1"
    "LARP_COMPUTE_WAIT_MS" = "50"
    "LARP_AMBIENT" = "0.8"
    "LARP_AMBIENT_HOLD" = "0.25"
    "LARP_EXPOSURE" = "0.5"
    "LARP_RT_SKIP_DEAD" = "0"
    "LARP_MESH_BANK_MB" = $MeshBankMb
    "LARP_MESH_BATCH_GROUPS" = "704"
    "LARP_PRELOAD_THREADS" = "$threads"
    "VKD3D_DEBUG" = "err"
    "VKD3D_LOG_FILE" = (Join-Path $logsDir "vkd3d.log")
    "DXVK_LOG_PATH" = $logsDir
    "DXVK_LOG_LEVEL" = "error"
}
if ($MeshBarrier -eq "full") { $envMap["LARP_MESH_BARRIER"] = "full" }
if ($GpuFaultDebug -eq "on") { $envMap["VKD3D_CONFIG"] = "fault" }
foreach ($k in $envMap.Keys) { Set-Item "Env:$k" $envMap[$k] }

$argsList = @("run", "`"$gameExe`"", "--execute", "--console", "series-s")
if ($StreamBudget -ne "default") { $argsList += @("--stream-budget", $StreamBudget) }
$argsList += @("--", "-skipToIIS")
$playLog = Join-Path $logsDir "play.log"
$errLog = Join-Path $logsDir "play_err.log"

Write-Host "Iniciando Scenova-Larp.exe (RunSeconds=$RunSeconds, MeshBankMb=$MeshBankMb, Barrier=$MeshBarrier)..."
$proc = Start-Process -FilePath $coreExe -ArgumentList ($argsList -join " ") -WorkingDirectory (Join-Path $stage "bin") -RedirectStandardOutput $playLog -RedirectStandardError $errLog -PassThru

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$capIdx = 0
$nextCap = 30
$sentEnter = $false

while (-not $proc.HasExited -and $sw.Elapsed.TotalSeconds -lt $RunSeconds) {
    Start-Sleep -Seconds 2
    $proc.Refresh()
    $hwnd = $proc.MainWindowHandle
    $sec = [int]$sw.Elapsed.TotalSeconds

    # Envia Enter apos 45s para sair da tela cinza inicial automaticamente (nao-fatal se sessao nao-interativa)
    if ($hwnd -ne [IntPtr]::Zero -and -not $sentEnter -and $sec -ge 45) {
        try {
            [void][WinUtil]::SetForegroundWindow($hwnd)
            Start-Sleep -Milliseconds 300
            [System.Windows.Forms.SendKeys]::SendWait("{ENTER}")
            Write-Host "[${sec}s] Enviado ENTER para janela (Title: $($proc.MainWindowTitle))"
        } catch {
            Write-Host "[${sec}s] SendKeys indisponivel nesta sessao: $($_.Exception.Message)"
        }
        $sentEnter = $true
    }
    if ($sec -ge $nextCap -and $hwnd -ne [IntPtr]::Zero) {
        $capIdx++
        $capFile = Join-Path $capDir ("cap_{0:D2}_{1}s.png" -f $capIdx, $sec)
        try {
            Capture-WindowOrScreen $hwnd $capFile
            Write-Host "[${sec}s] Captura salva: $(Split-Path -Leaf $capFile) (Title: $($proc.MainWindowTitle))"
        } catch {
            Write-Host "[${sec}s] Falha na captura: $_"
        }
        $nextCap = $sec + $CaptureIntervalSec
    }
}

$exitedEarly = $proc.HasExited
$exitCode = if ($exitedEarly) { $proc.ExitCode } else { 0 }
if (-not $proc.HasExited) {
    Write-Host "Tempo de benchmark concluido ($RunSeconds s). Encerrando processo..."
    try { $proc.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 3 } catch {}
    if (-not $proc.HasExited) { $proc.Kill() }
}
$proc.WaitForExit(5000) | Out-Null
# Junta stderr no play.log para analise unificada
if (Test-Path $errLog) {
    $errContent = Get-Content $errLog -Raw -ErrorAction SilentlyContinue
    if ($errContent) { Add-Content -Path $playLog -Value "`r`n--- STDERR ---`r`n$errContent" }
}

Write-Host "Encerrado. ExitedEarly=$exitedEarly ExitCode=$exitCode Duracao=$([int]$sw.Elapsed.TotalSeconds)s Capturas=$capIdx"
Write-Host "`n=== ANALISE DE DESEMPENHO ==="
python "$PSScriptRoot\bench_performance.py" --logs "$logsDir" --json-out "$root\build\last_run_perf.json"
Write-Host "`n=== ANALISE DE FIDELIDADE GRAFICA ==="
python "$PSScriptRoot\test_visual_fidelity.py" --dir "$capDir" --json-out "$root\build\last_run_visual.json"
