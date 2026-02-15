# AURIC – The Science of Inner Light (Viewer)

미세한 손바닥 신호를 시각화/분석하기 위한 새 뷰어 프로그램입니다.

현재 상태:

- .NET 8 Windows Forms 기반 데스크톱 앱 골격
- 왼쪽 사이드바 + 오른쪽 콘텐츠 패널의 기본 레이아웃

향후 계획:

- `AuraComDB.mdb` 및 `Data` 폴더를 읽어 측정 세션 목록과 상세 데이터를 표시
- **AuraCom 폴더 사용**: 실행 파일 또는 프로젝트 하위에 `AuraCom`(또는 `AuraComInstalled`, `AuraComInstalled\AuraCom`) 폴더를 두고 그 안에 **Data** 폴더와 **AuraComDB.mdb**를 넣으면, 오라컴처럼 네비게이터에 **이름(고객)** → **세션(날짜/시간)** 으로 매핑되어 표시됩니다. (DB의 CUSTOMERS.NAME, AURADATA.FILENAME/CUSTNU 사용)
- 측정 이미지 및 시그널 그래프 시각화
- 미래지향 + 의료 느낌의 UI 테마 적용

## 실행 방법

**빌드로 진행:** Visual Studio에서 솔루션을 열고 **빌드**한 뒤 **F5**로 실행하면 됩니다.

1. **Visual Studio 2022 이상 (권장)**  
   - `AuraComNext.sln` 또는 `AuraComNext.csproj` 열기  
   - **빌드 → 솔루션 다시 빌드** (또는 Ctrl+Shift+B)  
   - **F5** 또는 메뉴 **실행 → 디버깅 시작**

2. **명령 프롬프트 / 터미널**  
   프로젝트 폴더에서:
   ```bash
   dotnet build
   dotnet run
   ```

3. **실행.bat (선택)**  
   프로젝트 폴더의 **`실행.bat`** 더블클릭 — 빌드 후 실행합니다. (실행 중인 앱이 있으면 자동 종료 후 실행)

실행 시 창이 안 뜨거나 바로 꺼지면: .NET 8 런타임이 설치되어 있는지 확인하세요.  
[https://dotnet.microsoft.com/download/dotnet/8.0](https://dotnet.microsoft.com/download/dotnet/8.0)

## 빌드 시 "파일이 잠겨 있습니다" 오류

빌드할 때 **AuraComNext.exe가 다른 프로세스에 의해 잠겨 있다**는 오류가 나오면, **실행 중인 AuraComNext를 먼저 종료**한 뒤 다시 빌드하세요.

- **방법 1:** AuraComNext 창을 닫은 뒤 Visual Studio에서 **빌드 → 솔루션 다시 빌드**
- **방법 2:** **`빌드.bat`** 더블클릭 — 실행 중인 AuraComNext를 자동으로 종료한 뒤 빌드합니다.

