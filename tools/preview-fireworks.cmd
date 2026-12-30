@echo off
setlocal
cd /d "%~dp0.."
if not exist JuleHygge.exe (
  echo Build the Windows app first.
  pause
  exit /b 1
)
tasklist /FI "IMAGENAME eq JuleHygge.exe" | find /I "JuleHygge.exe" >nul
if not errorlevel 1 (
  echo Close the running app from its tray menu before starting the preview.
  pause
  exit /b 1
)
set "JULE_SETTINGS=%TEMP%\JuleHygge-Fireworks-%RANDOM%-%RANDOM%.ini"
set "JULE_STORE=1"
set "JULE_DATE=2026-12-31"
> "%JULE_SETTINGS%" echo Theme=4
>> "%JULE_SETTINGS%" echo AutoUpdate=0
>> "%JULE_SETTINGS%" echo Sound=0
start "" /wait "%CD%\JuleHygge.exe" --julemand
del "%JULE_SETTINGS%"
