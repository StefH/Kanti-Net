@echo off
rem Fetches the Kanti engine sources and licence files from GitHub.
rem usage: update.cmd [branch, tag or full commit hash]     default: the latest commit of the default branch
setlocal
set "REPO=https://github.com/kantiai/kanti-tts"
set "REF=%~1"
if not defined REF set "REF=HEAD"
set "DEST=%~dp0"
set "TMPDIR=%TEMP%\kanti-update-%RANDOM%%RANDOM%"

git init -q "%TMPDIR%" || goto :fail
git -C "%TMPDIR%" fetch -q --depth 1 %REPO% "%REF%" || goto :fail
git -C "%TMPDIR%" checkout -q FETCH_HEAD || goto :fail

rem Check everything first, so that a changed repository layout does not leave a half updated folder.
for %%f in (engine\kt.c engine\kt.h engine\g2p.c engine\g2p.h LICENSE NOTICE CMUDICT-LICENSE) do (
	if not exist "%TMPDIR%\%%f" (
		echo error : %%f was not found in %REPO%
		goto :fail
	)
)

rem Not needed for the Windows build: a table generator with its own main, and code for ESP32 chips.
del /q "%TMPDIR%\engine\kt_tables.c" "%TMPDIR%\engine\kt_dual_freertos.c" "%TMPDIR%\engine\kt_p4.inc" 2>nul

rem Remove the old sources, so that files which were dropped upstream do not stay behind.
if exist "%DEST%engine" del /q "%DEST%engine\*.c" "%DEST%engine\*.h" "%DEST%engine\*.inc" 2>nul
if not exist "%DEST%engine" mkdir "%DEST%engine"

for %%e in (c h inc) do copy /y "%TMPDIR%\engine\*.%%e" "%DEST%engine\" >nul || goto :fail
for %%f in (LICENSE NOTICE CMUDICT-LICENSE) do copy /y "%TMPDIR%\%%f" "%DEST%%%f" >nul || goto :fail
git -C "%TMPDIR%" rev-parse HEAD > "%DEST%COMMIT" || goto :fail

set /p COMMIT=<"%DEST%COMMIT"
echo Updated to %REPO% commit %COMMIT%
rmdir /s /q "%TMPDIR%"
exit /b 0

:fail
echo error : the update failed.
if exist "%TMPDIR%" rmdir /s /q "%TMPDIR%"
exit /b 1
