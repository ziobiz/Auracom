@echo off
setlocal EnableExtensions
cd /d "%~dp0"
if errorlevel 1 goto ERR

if not exist "bin\Debug\net8.0-windows\AuraComNext.exe" goto ERR_EXE

taskkill /IM AuraComNext.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

pushd "bin\Debug\net8.0-windows"
if errorlevel 1 goto ERR
start "AURIC" .\AuraComNext.exe
popd

ping -n 3 127.0.0.1 >nul
tasklist /FI "IMAGENAME eq AuraComNext.exe" | find /I "AuraComNext.exe" >nul
if errorlevel 1 goto ERR_EXITED

echo [OK] AURIC is running.
goto END

:ERR_EXE
echo [ERROR] EXE not found. Run run.bat once to build.
goto END

:ERR_EXITED
echo [ERROR] App exited immediately.
if exist "bin\Debug\net8.0-windows\AuraComNext_error.log" type "bin\Debug\net8.0-windows\AuraComNext_error.log"
goto END

:ERR
echo [ERROR] Cannot open folder.
goto END

:END
echo.
pause
endlocal