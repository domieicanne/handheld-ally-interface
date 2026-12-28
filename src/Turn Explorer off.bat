@echo off
rem Explorer and Windows Search off, also after restarts. Uninstalling the Handheld Ally Interface undoes it.
rem With "explorer" or "search" behind it: only that one.
set "K=HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search"
set "D=%SystemRoot%\SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy"
if /i "%~1"=="explorer" goto explorer
reg add "%K%" /v DisableSearch /t REG_DWORD /d 1 /f >nul
taskkill /f /t /im SearchHost.exe >nul 2>&1
rem The indexing service in the background too.
sc config WSearch start= disabled >nul
sc stop WSearch >nul 2>&1
call :hide "%D%" SearchHost.exe
if /i "%~1"=="search" exit /b
:explorer
taskkill /f /im explorer.exe >nul 2>&1
call :hide "%SystemRoot%" explorer.exe
exit /b

:hide
if not exist "%~1\%~2" exit /b
if not exist "%~1\%~2.off" goto rename
rem An update put a new file back: drop the older renamed copy first.
call :unlock "%~1\%~2.off"
del /f /q "%~1\%~2.off"
:rename
call :unlock "%~1\%~2"
ren "%~1\%~2" "%~2.off"
if exist "%~1\%~2" call :lock "%~1\%~2"
if exist "%~1\%~2.off" call :lock "%~1\%~2.off"
exit /b
:unlock
takeown /f "%~1" >nul 2>&1
icacls "%~1" /grant:r *S-1-5-32-544:F >nul 2>&1
exit /b

:lock
rem Puts Windows' own protection back.
icacls "%~1" /setowner "NT SERVICE\TrustedInstaller" >nul 2>&1
icacls "%~1" /grant:r *S-1-5-32-544:RX >nul 2>&1
exit /b
