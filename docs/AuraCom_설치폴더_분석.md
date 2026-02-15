# 오라컴(AuraCom) 설치 폴더 분석 요약

**목적**: D2~D5에서 우리 앱이 색을 “더 강하게” 보이는 문제와 맞추기 위해, 오라컴이 **이미지를 어떻게 표시하는지**(채도·감마 등)를 설치 폴더·바이너리에서 찾기 위함.

---

## 1. 폴더 구조 (재분석: AuraComInstalled — 새로 옮긴 설치 폴더)

현재 **AuraComInstalled** 아래 구조는 **한국어 설치 소스(AURA_KR)** 입니다.

| 경로 | 내용 |
|------|------|
| **AuraComInstalled/AURA_KR/** | 설치 메인: `Setup.exe`, `Setup.ini`, `setup.inx`, `data1.cab`, `data2.cab`, `layout.bin`, `autorun.inf`, `SetupHangul.bat` |
| **AURA_KR/Hangul/data/** | 설치 후 실행 파일·리소스: **`AuraCom.exe`**, **`Image/`** (BalBk.jpg, card1~8.jpg, form1/2.bmp, initial.jpg, wall1/2/4.jpg 등) |
| **AuraComInstalled/strings_*.txt** | 이전·현재 분석용 exe/dll에서 추출한 ASCII 문자열 |

- **Setup.ini** 내용: `[Startup] AppName=AuraCom 4.0`, `[Languages] Default=0x0012, count=1` — **표시/채도/감마 관련 항목 없음**.
- **autorun.inf**: `open=SetupHangul.bat`, `icon=AuraCom.ico` — 실행/아이콘만 정의.
- **실제 런타임**: `AURA_KR\Hangul\data\AuraCom.exe` (한국어 단일 실행 파일). `ijl15.dll`, `slvc32.dll`, DB 파일 등은 설치 시 cab에서 풀리거나 별도 경로에 설치되는 구조로 추정.

*(이전에 분석했던 구조: AuraComInstalled/AuraCom — RunAura.exe, AuraCom_English.exe, ijl15.dll, slvc32.dll, AuraComDB.mdb, Data/, Image/)*

---

## 2. 바이너리 문자열 분석 결과

- **설정 파일**: `Setup.ini`에는 AppName·Languages만 있음. `.xml`, `.config`, `.cfg` 등 **표시/채도/감마 관련 항목 없음**.
- **채도/감마 관련 문자열**: exe/dll 추출 문자열에서 **`saturation`, `gamma`, `brightness`, `contrast`, `opacity`, `blend`** 등 **전혀 없음**.
- **이미지 표시 관련 API** (AuraCom.exe KR, AuraCom_English.exe 공통):
  - `CreateBitmap`, `CreateCompatibleBitmap`, `BitBlt`
  - `DrawDibDraw`, `DrawDibOpen`, `DrawDibClose`
  - `LoadImageA`, `ImageList_Draw`, `DrawIconEx`, `DrawTextA`
  - `GetDIBColorTable`, `SetBkColor`, `SetTextColor`
- **시스템 디스플레이**: `ChangeDisplaySettingsA`, `EnumDisplaySettingsA`, 문자열 `Warnning... System Display Setting Change!` → **해상도/색 모드 변경**용이며, **이미지 채도/감마**와는 무관.
- **JPEG**: `ijl15.dll` 사용, `JPEG Data(*.JPG)|*.JPG|` → **이미지 파일을 그대로 읽어서** 표시하는 구조로 추정.
- **DB**: SQL에 `AURADATA (CUSTNUM, AINDEX, ADATA, AMEMO, ADATE, ATIME, COLOR, FILENAME, STATE)` → **COLOR는 숫자로 저장**, 표시용 채도/감마 값은 DB에도 없음.
- **레지스트리**: `Registry Write Fail`, `RegCreateKeyExA`, `RegQueryValueExA` 등 → 설정은 **레지스트리**에 저장될 가능성 있음. (표시 관련 키는 바이너리 문자열로는 확인 불가.)

**결론**: 오라컴 바이너리·설치 폴더만으로는 **이미지 표시용 채도/감마/스케일 값이 명시된 부분을 찾지 못함**. GDI로 비트맵을 그대로 그리는 구조로 보이며, **별도 후처리(채도/감마) 상수는 코드/설정에 노출되어 있지 않음**.

---

## 3. “색이 더 강하게” 보일 수 있는 원인 추정

| 원인 | 설명 |
|------|------|
| **렌더링 차이** | 오라컴: VB6 + GDI. 우리: .NET WinForms + GDI+. **스케일/보간/감마**가 다르면 같은 픽셀이라도 다르게 보일 수 있음. |
| **BackColor** | 우리 PictureBox `BackColor = (8,16,32)`. 오라컴이 더 밝은 배경이면 대비가 달라져 “덜 선명”하게 느껴질 수 있음. |
| **JPEG 디코딩** | 오라컴: ijl15.dll. 우리: .NET `Image.FromFile`/`Bitmap`. **색공간/감마** 해석이 다르면 약간 다르게 보일 수 있음. |

---

## 4. 사용자 측에서 추가로 확인할 것

1. **레지스트리**  
   - `HKEY_CURRENT_USER\Software\` 또는 `HKEY_LOCAL_MACHINE\Software\` 아래에 **AuraCom**, **AURA System** 등으로 키가 있는지 확인.  
   - 있으면 그 안에 **Display**, **Image**, **Color**, **Gamma**, **Saturation** 같은 이름의 값이 있는지 확인.

2. **동일 파일 비교**  
   - **같은 Data 파일**(예: `J000103_00000003`)을 오라컴과 우리 앱에서 동시에 열어서 비교.  
   - 두 쪽에서 **같이 “강하게”** 보이면 → **파일 자체**가 그렇게 저장된 것.  
   - **우리 앱만 강하게** 보이면 → **표시 파이프라인**(렌더링/BackColor/디코딩) 차이로 보는 것이 타당.

---

## 5. 우리 쪽 대응 (현재 구현)

- **문서**: `docs/색상_매핑_로직.md` §9 “이미지 표시 (D1 vs D2~D5) 분석” 참고.
- **코드**: `MainForm.cs`에 **`AuraDisplaySaturation`** 상수와 **`LoadAuraImageWithSaturation`** 훅이 있음.  
  - 오라컴에서 **숫자 값을 찾으면** → `AuraDisplaySaturation`에 넣어서 채도만 맞추면 됨.  
  - **찾지 못한 경우** → D1과 비슷하게 보이도록 **경험적으로** `0.85`~`0.9` 정도를 시험해 보고, 사용자 확인 후 문서에 “경험적 값”으로 기록하는 것을 권장.

---

## 6. 요약

- 오라컴 설치 폴더·exe/dll 문자열만으로는 **이미지 표시용 채도/감마 값은 확인되지 않음**.
- GDI 기반으로 **이미지 파일을 읽어 그대로 그리는** 구조로 보이며, **명시적 후처리 상수는 없음**.
- “색이 강하게” 보이는 차이는 **VB6 GDI vs .NET GDI+ 렌더링 차이** 또는 **배경색/디코더 차이** 가능성이 있으므로, **동일 파일 비교**와 **레지스트리 확인**을 권장하고, 필요 시 **`AuraDisplaySaturation` 경험값(예: 0.85~0.9)** 으로 시각을 맞추는 방안을 제안함.

---

## 7. 재분석 이력

- **최초**: AuraComInstalled/AuraCom (RunAura.exe, AuraCom_English.exe, ijl15.dll, slvc32.dll, AuraComDB.mdb 등) 기준으로 분석.
- **재분석**: 사용자가 설치 폴더를 다시 옮긴 뒤 **AuraComInstalled/AURA_KR** (한국어 설치 소스: Setup.ini, Hangul/data/AuraCom.exe, Image/) 기준으로 재분석. **Setup.ini** 확인, **AuraCom.exe(KR)** 에서 문자열 추출 후 동일 키워드 검색. **결론 동일**: 채도/감마 관련 문자열·설정 없음, GDI·ijl15.dll로 이미지 그대로 표시하는 구조로 추정.
