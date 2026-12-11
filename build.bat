@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Test
if errorlevel 1 (
  echo Build or tests failed.
  pause
  exit /b 1
)
echo Done. Open sf-autoclicker.exe in this folder.
pause
