@echo off
cd /d "%~dp0"

echo [AuraComNext] Stopping previous instance...
taskkill /IM AuraComNext.exe /F >nul 2>&1
timeout /t 1 /nobreak >nul

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] dotnet not found. Install .NET 8 SDK:
    echo https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo [AuraComNext] Building...
dotnet build
if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

echo [AuraComNext] Build OK.
pause