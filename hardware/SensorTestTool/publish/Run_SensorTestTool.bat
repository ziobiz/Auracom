@echo off
cd /d "%~dp0"
echo [AuraSensorTestTool] Starting...
if not exist "AuraSensorTestTool.exe" (
  echo ERROR: AuraSensorTestTool.exe not found.
  pause
  exit /b 1
)
start "" "AuraSensorTestTool.exe"
