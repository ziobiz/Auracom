@echo off
setlocal EnableExtensions
cd /d "%~dp0"
if errorlevel 1 goto ERR

rem Prefer x86 Debug (COM1~COM10 + BT fixes). Fallback to AnyCPU Debug.
set "EXE="
if exist "bin\x86\Debug\net8.0-windows10.0.17763.0\AuraComNext.exe" (
  set "EXEDIR=bin\x86\Debug\net8.0-windows10.0.17763.0"
  set "EXE=bin\x86\Debug\net8.0-windows10.0.17763.0\AuraComNext.exe"
) else if exist "bin\Debug\net8.0-windows10.0.17763.0\AuraComNext.exe" (
  set "EXEDIR=bin\Debug\net8.0-windows10.0.17763.0"
  set "EXE=bin\Debug\net8.0-windows10.0.17763.0\AuraComNext.exe"
) else if exist "bin\x86\Debug\net8.0-windows\AuraComNext.exe" (
  set "EXEDIR=bin\x86\Debug\net8.0-windows"
  set "EXE=bin\x86\Debug\net8.0-windows\AuraComNext.exe"
) else if exist "bin\Debug\net8.0-windows\AuraComNext.exe" (
  set "EXEDIR=bin\Debug\net8.0-windows"
  set "EXE=bin\Debug\net8.0-windows\AuraComNext.exe"
)

if not defined EXE goto ERR_EXE

taskkill /IM AuraComNext.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

pushd "%EXEDIR%"
if errorlevel 1 goto ERR
echo [RUN] %CD%\AuraComNext.exe
start "AURIC" .\AuraComNext.exe
popd

ping -n 3 127.0.0.1 >nul
tasklist /FI "IMAGENAME eq AuraComNext.exe" | find /I "AuraComNext.exe" >nul
if errorlevel 1 goto ERR_EXITED

echo [OK] AURIC is running. (Settings -^> Communication should list COM1~COM10)
goto END

:ERR_EXE
echo [ERROR] EXE not found. Build first:
echo   dotnet build AuraComNext.csproj -c Debug -p:Platform=x86
goto END

:ERR_EXITED
echo [ERROR] App exited immediately.
if exist "bin\x86\Debug\net8.0-windows10.0.17763.0\AuraComNext_error.log" type "bin\x86\Debug\net8.0-windows10.0.17763.0\AuraComNext_error.log"
if exist "bin\Debug\net8.0-windows10.0.17763.0\AuraComNext_error.log" type "bin\Debug\net8.0-windows10.0.17763.0\AuraComNext_error.log"
if exist "bin\x86\Debug\net8.0-windows\AuraComNext_error.log" type "bin\x86\Debug\net8.0-windows\AuraComNext_error.log"
if exist "bin\Debug\net8.0-windows\AuraComNext_error.log" type "bin\Debug\net8.0-windows\AuraComNext_error.log"
goto END

:ERR
echo [ERROR] Cannot open folder.
goto END

:END
echo.
pause
endlocal
