@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Test
if errorlevel 1 (
  echo Build eller test mislykkedes.
  pause
  exit /b 1
)
echo Faerdig. Aabn sf-autoclicker.exe i denne mappe.
pause
