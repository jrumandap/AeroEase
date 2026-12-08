@echo off
cd /d "%~dp0"
call "%~dp0build.bat"
if errorlevel 1 (
  echo.
  echo The build did not finish.
  pause
  exit /b 1
)
start "" "%~dp0bin\Debug\AeroEase.exe"
