@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo AuraComNext 실행 중...
taskkill /IM AuraComNext.exe /F 2>nul
timeout /t 2 /nobreak >nul
taskkill /IM AuraComNext.exe /F 2>nul
timeout /t 2 /nobreak >nul

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [오류] dotnet이 설치되어 있지 않거나 PATH에 없습니다.
    echo .NET 8 SDK를 설치한 뒤 다시 시도하세요.
    echo https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo 빌드 중...
dotnet build
if errorlevel 1 (
    echo [오류] 빌드에 실패했습니다. 위 메시지를 확인하세요.
    echo 실행 중인 AuraComNext가 있다면 모두 종료한 뒤 다시 시도하세요.
    pause
    exit /b 1
)

echo 실행 중...
dotnet run
if errorlevel 1 (
    echo [오류] 실행 중 오류가 발생했습니다.
    echo AuraComNext_error.log 파일을 확인하세요.
)
pause
