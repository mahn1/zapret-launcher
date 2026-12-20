@echo off
setlocal
if "%~2"=="" (
  echo Usage: %~nx0 zapret-discord-youtube-1.10.4.zip zapret-discord-youtube-2.0.0.zip
  exit /b 1
)
set "V1=%~f1"
set "V2=%~f2"
cd /d "%~dp0.."
if not exist dist mkdir dist
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /out:dist\Compatibility.exe ^
  /r:System.ServiceProcess.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  src\Zapret.cs tests\Compatibility.cs
if errorlevel 1 exit /b 1
dist\Compatibility.exe "%V1%" "%V2%"
exit /b %errorlevel%
