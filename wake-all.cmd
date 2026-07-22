@echo off
setlocal EnableExtensions

set "APPS_DIR=%~dp0apps"

if not exist "%APPS_DIR%" (
  mkdir "%APPS_DIR%"
  echo Created "%APPS_DIR%"
  echo Put .lnk shortcuts into that folder, then run this script again.
  pause
  exit /b 0
)

set "FOUND="
for /f "delims=" %%F in ('dir /b /a-d "%APPS_DIR%\*.lnk" 2^>nul') do (
  set "FOUND=1"
  start "" "%APPS_DIR%\%%F"
)

if not defined FOUND (
  echo No .lnk shortcuts found in "%APPS_DIR%"
  echo Copy the shortcuts you want to launch into that folder, then run again.
  pause
  exit /b 1
)

exit /b 0
