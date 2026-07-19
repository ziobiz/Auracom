@echo off
setlocal EnableExtensions

REM Folder may be "AuraCom 4.0 (1)" - NEVER expand %CD%/%~dp0 inside "(...)" blocks.

cd /d "%~dp0"
if errorlevel 1 goto ERR_CD

echo [AuraComNext] Stopping previous instance...
taskkill /IM AuraComNext.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

where dotnet >nul 2>&1
if errorlevel 1 goto ERR_DOTNET

echo [AuraComNext] Building...
dotnet build -v q --nologo
if errorlevel 1 goto ERR_BUILD

if not exist "bin\Debug\net8.0-windows\AuraComNext.exe" goto ERR_EXE

echo [AuraComNext] Launching window...
pushd "bin\Debug\net8.0-windows"
if errorlevel 1 goto ERR_PUSHD
start "AURIC" .\AuraComNext.exe
popd

ping -n 3 127.0.0.1 >nul
tasklist /FI "IMAGENAME eq AuraComNext.exe" | find /I "AuraComNext.exe" >nul
if errorlevel 1 goto ERR_EXITED

echo.
echo [OK] AURIC is running.
echo     Find window: AURIC - The Science of Inner Light
echo     This console can be closed.
echo.
goto END

:ERR_CD
echo [ERROR] Cannot open script folder.
goto END

:ERR_DOTNET
echo [ERROR] dotnet not found. Install .NET 8 SDK:
echo https://dotnet.microsoft.com/download/dotnet/8.0
goto END

:ERR_BUILD
echo [ERROR] Build failed. Close AuraComNext if running, then try again.
goto END

:ERR_EXE
echo [ERROR] EXE not found after build. Expected:
echo bin\Debug\net8.0-windows\AuraComNext.exe
goto END

:ERR_PUSHD
echo [ERROR] Cannot open bin\Debug\net8.0-windows
goto END

:ERR_EXITED
echo [ERROR] App started then exited immediately.
if exist "bin\Debug\net8.0-windows\AuraComNext_error.log" type "bin\Debug\net8.0-windows\AuraComNext_error.log"
goto END

:END
echo.
pause
endlocal