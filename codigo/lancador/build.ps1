# Compiles Vagenis580.exe (WPF, .NET Framework 4.8, which Windows 10 1903+ and 11 have) with the
# Roslyn C# compiler of Visual Studio 2022 (Build Tools). Nothing is downloaded.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1 [-Out <folder>]
param([string]$Out = (Join-Path $PSScriptRoot 'out'))
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\2022\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'no Roslyn csc.exe (Visual Studio 2022 or its Build Tools)' }
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
New-Item -ItemType Directory -Force $Out | Out-Null
$refs = @(
    "$fw\System.dll", "$fw\System.Core.dll", "$fw\System.Xaml.dll", "$fw\System.Xml.dll", "$fw\System.Web.Extensions.dll", "$fw\System.IO.Compression.dll", "$fw\System.IO.Compression.FileSystem.dll",
    "$fw\WPF\WindowsBase.dll", "$fw\WPF\PresentationCore.dll", "$fw\WPF\PresentationFramework.dll"
) | ForEach-Object { "/reference:$_" }
& $csc.FullName /nologo /target:winexe /platform:anycpu /optimize+ /langversion:latest /nullable:disable `
    /win32icon:"$here\larp-rx580.ico" /win32manifest:"$here\app.manifest" `
    /resource:"$here\MainWindow.xaml,MainWindow.xaml" /resource:"$here\larp-rx580.ico,larp-rx580.ico" `
    @refs /out:"$Out\Vagenis580.exe" "$here\Launcher.cs" "$here\Saves.cs" "$here\Mods.cs"
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }
Get-Item "$Out\Vagenis580.exe" | Select-Object FullName, Length
