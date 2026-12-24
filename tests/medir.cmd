@echo off
rem Vagenis580: abre o jogo sozinho, mede o tempo da placa por efeito e guarda o resumo quando ele fecha.
rem Nada para apertar: jogue normalmente e feche o jogo. O Claude pode ficar fechado.
chcp 65001 >nul
setlocal
title Vagenis580 - Partida medida
set "JOGO=%~dp0..\build\stage\Vagenis580"
if not exist "%JOGO%\Vagenis580.exe" (
    echo Nao achei o jogo em "%JOGO%".
    pause
    exit /b 1
)
echo.
echo  O jogo vai abrir sozinho. Jogue normalmente por uns 10 minutos e feche o jogo.
echo  Se puder: ande pela cidade de dia e de noite, e abra e feche o mapa algumas vezes.
echo.
echo  A primeira abertura desta versao pode demorar um pouco mais que o normal.
echo.
start "" /wait /d "%JOGO%" "%JOGO%\Vagenis580.exe" --play --measure
set "PY=python"
where python >nul 2>nul || set "PY=py -3"
%PY% "%~dp0medir.py" "%JOGO%"
if errorlevel 1 echo  Os registros completos estao em "%JOGO%\logs".
echo.
echo  Pronto. Pode fechar esta janela.
pause >nul
