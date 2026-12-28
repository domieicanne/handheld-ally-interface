@echo off
rem Back to normal Windows: file names restored, Search allowed, Explorer on.
set "K=HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search"
set "D=%SystemRoot%\SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy"
set "CHANGED="
sc config WSearch start= delayed-auto >nul
sc start WSearch >nul 2>&1
call :show "%SystemRoot%" explorer.exe
call :show "%D%" SearchHost.exe
rem Backup plan: Windows repairs explorer.exe from its own stored copy.
if not exist "%SystemRoot%\explorer.exe" sfc /scanfile="%SystemRoot%\explorer.exe"
reg query "%K%" /v DisableSearch >nul 2>&1
if errorlevel 1 goto restart
set "CHANGED=1"
reg delete "%K%" /v DisableSearch /f >nul
:restart
if not defined CHANGED goto start
taskkill /f /im explorer.exe >nul 2>&1
ping -n 3 127.0.0.1 >nul
:start
if /i "%~1"=="nostart" exit /b
tasklist /fi "imagename eq explorer.exe" | find /i "explorer.exe" >nul
if errorlevel 1 start "" "%SystemRoot%\explorer.exe"
exit /b

:show
if not exist "%~1\%~2.off" exit /b
set "CHANGED=1"
call :unlock "%~1\%~2.off"
if exist "%~1\%~2" del /f /q "%~1\%~2.off"
if not exist "%~1\%~2" ren "%~1\%~2.off" "%~2"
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
