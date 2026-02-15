@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo ========================================
echo  AuraCom_eng DB + Data 적용
echo ========================================
echo.

set "SRC=AuraCom_eng"
set "TGT=AuraCom"

if not exist "%SRC%\AuraComDB.mdb" (
    echo [오류] %SRC%\AuraComDB.mdb 가 없습니다.
    echo AuraCom_eng 폴더에 AuraComDB.mdb 와 Data 폴더를 두고 다시 실행하세요.
    pause
    exit /b 1
)

echo [1/4] 기존 AuraCom\Data 내용 삭제 중...
if exist "%TGT%\Data" (
    rd /s /q "%TGT%\Data"
    echo       - %TGT%\Data 삭제됨
)
if not exist "%TGT%" mkdir "%TGT%"
if not exist "%TGT%\Data" mkdir "%TGT%\Data"

echo [2/4] 기존 AuraCom\AuraComDB.mdb 삭제 중...
if exist "%TGT%\AuraComDB.mdb" (
    del /f /q "%TGT%\AuraComDB.mdb"
    echo       - %TGT%\AuraComDB.mdb 삭제됨
)

echo [3/4] AuraCom_eng\AuraComDB.mdb 복사 중...
copy /y "%SRC%\AuraComDB.mdb" "%TGT%\AuraComDB.mdb" >nul
if errorlevel 1 (
    echo [오류] DB 복사 실패
    pause
    exit /b 1
)
echo       - %TGT%\AuraComDB.mdb 적용됨

echo [4/4] AuraCom_eng\Data 폴더 복사 중...
if exist "%SRC%\Data" (
    xcopy /e /i /y "%SRC%\Data\*" "%TGT%\Data\" >nul
    echo       - %TGT%\Data 적용됨
) else (
    echo       - %SRC%\Data 없음, Data 폴더만 생성됨
)

echo.
echo [선택] 적용된 AuraCom 경로를 다음 실행 시 사용하려면
echo        DB 경로 저장 파일을 삭제하세요.
if exist "bin\Debug\net8.0-windows\AuraComNext_dbpath.txt" (
    del /q "bin\Debug\net8.0-windows\AuraComNext_dbpath.txt"
    echo        - bin\Debug\net8.0-windows\AuraComNext_dbpath.txt 삭제됨
)
if exist "bin\Release\net8.0-windows\AuraComNext_dbpath.txt" (
    del /q "bin\Release\net8.0-windows\AuraComNext_dbpath.txt"
    echo        - bin\Release\net8.0-windows\AuraComNext_dbpath.txt 삭제됨
)
echo.
echo 적용 완료. 실행 시 %TGT%\AuraComDB.mdb 와 %TGT%\Data 를 사용합니다.
echo.
pause
