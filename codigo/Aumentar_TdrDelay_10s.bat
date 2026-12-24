@echo off
setlocal
title Vagenis580 - Ajuste Opcional de TdrDelay do Windows (Anti Device Removed)
echo ========================================================================
echo  Vagenis580 - Ajuste de Timeout do Driver de Video (TdrDelay / TdrDdiDelay)
echo ========================================================================
echo.
echo  Por padrao, o Windows reinicia a placa de video (DEVICE_REMOVED 0x887A0005)
echo  se qualquer quadro/shader demorar mais de 2 segundos na RX 580.
echo  Subir TdrDelay para 10 segundos evita quedas por picos passageiros.
echo.
echo  IMPORTANTE: Execute este arquivo com botao direito -^> Executar como Administrador.
echo  A mudanca so passa a valer apos REINICIAR o computador.
echo.

net session >nul 2>&1
if errorlevel 1 (
    echo [AVISO] Voce nao abriu como Administrador.
    echo Feche esta janela, clique com o botao direito neste arquivo e escolha:
    echo   "Executar como administrador"
    echo.
    pause
    exit /b 1
)

echo Valor atual no Registro (HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers):
reg query "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDelay 2>nul
if errorlevel 1 echo   TdrDelay    = padrao do Windows (2 segundos)
reg query "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDdiDelay 2>nul
if errorlevel 1 echo   TdrDdiDelay = padrao do Windows (5 segundos)
echo.
echo Escolha uma opcao:
echo   [1] Aplicar TdrDelay = 10s e TdrDdiDelay = 15s (Recomendado para RX 580)
echo   [2] Restaurar padrao original do Windows (remover chaves)
echo   [0] Sair sem alterar nada
echo.
set /p op="Opcao: "

if "%op%"=="1" (
    reg add "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDelay /t REG_DWORD /d 10 /f >nul
    reg add "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDdiDelay /t REG_DWORD /d 15 /f >nul
    echo.
    echo [OK] TdrDelay=10 e TdrDdiDelay=15 gravados com sucesso!
    echo      REINICIE O COMPUTADOR para que o Windows aplique o novo tempo.
    echo.
    pause
    exit /b 0
)

if "%op%"=="2" (
    reg delete "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDelay /f >nul 2>&1
    reg delete "HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" /v TdrDdiDelay /f >nul 2>&1
    echo.
    echo [OK] Chaves removidas - padrao original do Windows restaurado!
    echo      REINICIE O COMPUTADOR para aplicar.
    echo.
    pause
    exit /b 0
)

echo Nenhuma alteracao feita.
pause
exit /b 0
