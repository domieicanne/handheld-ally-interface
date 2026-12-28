@echo off
rem Opens every shortcut in the "Startup apps" folder, but only while Explorer is switched off.
rem With Explorer on, Windows uses its own startup list instead.
if exist "%SystemRoot%\explorer.exe" exit /b
rem Icons of programs installed since the last time open them directly again.
if exist "%~dp0Get app.exe" start "" /wait "%~dp0Get app.exe" --refresh
for %%F in ("%~dp0Startup apps\*.lnk") do (
  start "" "%%F"
  ping -n 3 127.0.0.1 >nul
)
