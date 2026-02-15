@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo 실행 중인 AuraComNext를 종료한 후 빌드합니다...
taskkill /IM AuraComNext.exe /F 2>nul
timeout /t 2 /nobreak >nul
echo.
dotnet build
if errorlevel 1 (
    echo.
    echo 빌드 실패. Visual Studio에서 AuraComNext.sln을 열고 빌드해 보세요.
    pause
    exit /b 1
)
echo.
echo 빌드 완료.
pause
