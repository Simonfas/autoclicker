@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0package.ps1" %*
if errorlevel 1 (
  echo Packaging failed.
  pause
  exit /b 1
)
echo Complete. See dist and website.
pause
