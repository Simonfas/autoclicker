@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Test -UiTest
if errorlevel 1 (
  echo Build or tests failed.
  pause
  exit /b 1
)
echo All automated tests passed. See docs\TESTING.md for manual validation.
pause
