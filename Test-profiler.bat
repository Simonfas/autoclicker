@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Test -UiTest
if errorlevel 1 (
  echo Build eller test mislykkedes.
  pause
  exit /b 1
)
echo Alle automatiske tests bestod. Se docs\TESTING.md for manuel kontrol.
pause
