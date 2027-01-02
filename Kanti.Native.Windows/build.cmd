@echo off
rem Builds kanti.dll (x64) with MSVC.  usage: build.cmd <output folder>
setlocal
set "OUT=%~f1"
set "SRC=%~dp0..\native\engine"

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto :novs
for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSDIR=%%i"
if not defined VSDIR goto :novs

call "%VSDIR%\VC\Auxiliary\Build\vcvars64.bat" >nul
if errorlevel 1 exit /b 1

if not exist "%OUT%" mkdir "%OUT%"
pushd "%OUT%" || exit /b 1
cl /nologo /LD /O2 /MT /fp:precise /W0 /I"%~dp0." /I"%SRC%" /FIkanti_msvc.h "%SRC%\kt.c" "%SRC%\g2p.c" "%SRC%\..\kanti_version.c" /Fe:kanti.dll /link /EXPORT:kt_init /EXPORT:kt_say /EXPORT:kt_speed /EXPORT:kanti_net_version
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%

:novs
echo error : Stef.Kanti.Net needs the MSVC x64 C++ build tools (Visual Studio workload "Desktop development with C++").
exit /b 1
