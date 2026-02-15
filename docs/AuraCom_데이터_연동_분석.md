# AuraCom 고객 데이터·네비게이터 연동 분석

## 0. AuraCom 폴더 내 데이터 위치 (실제 파일 위치)

AuraComNext 프로젝트 아래 **AuraCom** 폴더를 두면, 해당 폴더 안의 DB·Data를 우선 사용합니다.

| 위치 | 내용 |
|------|------|
| **AuraCom\AuraComDB.mdb** | 고객·세션 데이터베이스. CUSTOMERS(고객정보), AURADATA(세션 기록) 테이블. |
| **AuraCom\Data\** | 세션 파일 루트. 오라콤은 하위 폴더(예: `정상`) 안에 `J000101_00000001` 등 파일명으로 저장. |
| **AuraCom\Image\** | 첫 화면·카드 등 이미지 리소스. |

- **Search customers** 그리드·**고객정보 패널**·**네비게이터**에 나오는 데이터는 모두 **AuraComDB.mdb**의 CUSTOMERS + AURADATA에서 옵니다.
- AuraComNext는 실행 시 **AuraCom\AuraComDB.mdb**와 **AuraCom\Data**가 있으면 이 경로를 사용하고, 없으면 프로젝트 루트의 `AuraComDB.mdb`·`Data`를 찾습니다.
- 세션 파일은 Data 직하위가 아니라 **Data\정상\** 등 하위 폴더에 있을 수 있으므로, DB의 FILENAME(예: `J000101_00000001`)만 있어도 하위 폴더를 검색해 파일을 찾습니다.

---

## 1. 데이터 소스 (AuraComDB.mdb)

### CUSTOMERS 테이블
| 컬럼(추정) | 용도 |
|------------|------|
| CUSTNU | 고객 고유 번호 (PK). 네비게이터·Find·고객정보 연동의 핵심 키 |
| NAME | 고객 이름 (네비게이터 트리 1단계, Find 그리드, 고객정보 패널) |
| SEX | 성별 (M/F 또는 남/녀) |
| BIRTH | 생년월일 |
| Phone | 전화번호 |
| EMAIL | 이메일 |
| COUNTRY | 국가 |
| MEMO / NOTE | 메모 |
| (기타) | CALENDAR(양/음력), TEMPERAMENT, ZIPCODE, ADDRESS 등 |

### AURADATA 테이블
| 컬럼(추정) | 용도 |
|------------|------|
| INDF | 행 번호 |
| FILENAME | 세션 파일명 (Data 폴더 내 파일명과 1:1) |
| CUSTNU | 해당 세션이 속한 고객 번호 → CUSTOMERS.CUSTNU와 연결 |
| INDATE | 촬영일 (숫자 20250303 또는 날짜) |
| INTIME | 촬영 시간 |
| INCOLOR | 세션 색상 (Violet, Green, Blue 등) |
| STATE | '정상'인 행만 사용 |

---

## 2. UI 연동 구조 (오라콤 로직)

```
[메뉴: 고객(Find)] ──► Search customers 다이얼로그
       │                     │
       │                     ├─ 그리드: CUSTOMERS + AURADATA 조인
       │                     │   (No., Name, Sex, Birthday, Phone, First Register, Freque...)
       │                     │   First Register = MIN(AURADATA.INDATE), Freque... = COUNT(세션)
       │                     │
       │                     └─ 확인(Sure) 시 선택한 CUSTNU
       │                              │
       ▼                              ▼
[고객정보 패널] ◄──── CUSTNU로 CUSTOMERS 조회 ────► [네비게이터]
       │                     │
       │                     └─ 루트 "AuraCom"
       │                          └─ 고객 노드 (NAME, 아이콘: 파란/빨간 사람)
       │                               └─ 세션 노드 (날짜/시간, 색상 원 아이콘)
       │
       └─ 세션 리스트 선택 / 네비게이터 세션 클릭 시에도
          AURADATA.FILENAME → CUSTNU → CUSTOMERS 조회 → 고객정보 패널 갱신
```

- **Find(고객)**  
  - CUSTOMERS와 AURADATA를 조인해 이름·성별·생일·전화·최초등록일·촬영횟수를 그리드에 표시.  
  - 확인 시 선택한 행의 CUSTNU로 고객정보 패널을 채우고, 해당 고객의 최신 세션 이미지를 표시하며 네비게이터·세션 리스트 선택을 동기화.

- **네비게이터**  
  - 루트: "AuraCom".  
  - 1단계: 고객 이름(CUSTOMERS.NAME), CUSTNU로 식별.  
  - 2단계: 해당 고객의 세션(날짜/시간). AURADATA의 INDATE/INTIME 또는 파일 수정일시.  
  - 고객 노드 클릭 → 해당 CUSTNU의 고객정보 표시 + 최신 세션 이미지.  
  - 세션 노드 클릭 → 해당 파일 표시 + AURADATA.CUSTNU → CUSTOMERS로 고객정보 표시.

- **고객정보 패널**  
  - 항상 CUSTNU 기준 CUSTOMERS 한 행과 연동 (Find 선택, 네비게이터 고객/세션 선택, 세션 리스트 선택 시 갱신).

---

## 3. AuraComNext 구현 매핑

| 기능 | 구현 |
|------|------|
| Find(고객) 버튼 | `SearchCustomersForm` 오픈, `_dbPath` 전달 |
| Search customers 그리드 | CUSTOMERS + LEFT JOIN AURADATA, No./Name/Sex/Birthday/Phone/First Register/Freque... |
| 기간(Period) | First Register(또는 세션일) 기준 날짜 범위 필터 |
| 확인(Sure) | SelectedCustNu 반환 → MainForm에서 고객정보 로드, 최신 세션 표시, 네비게이터·세션 리스트 선택 |
| 네비게이터 루트 | "AuraCom", 아이콘 A |
| 네비게이터 고객 노드 | GetCustomerDisplayName(custNu) = CUSTOMERS.NAME, Tag = custNu, 아이콘(일반/경고) |
| 네비게이터 세션 노드 | GetSessionDisplayText = "YYYY/MM/DD HH:mm:ss", Tag = fileName, 색상 원 아이콘 |
| 고객정보 패널 | TryLoadCustomerFromDatabase(custNu) → ApplyCustomerToUI |

---

## 4. 데이터 흐름 요약

1. **세션 목록 로드**  
   DB 사용 시: AURADATA(STATE='정상') → _sessionList, _sessionToCustomerIndex, _customerToSessions, _sessionDisplayMap.  
   폴더만 있을 때: Data 폴더 파일 목록 → TryEnrichSessionMappingFromDatabase로 CUSTNU·날짜·시간 보강.

2. **네비게이터 구성**  
   _customerToSessions가 있으면 고객별 노드(이름) → 세션 노드(날짜/시간).  
   고객 이름은 GetCustomerDisplayName(custNu) = CUSTOMERS.NAME.

3. **Find → 고객정보·네비게이터**  
   Search customers에서 확인 시 CUSTNU → TryLoadCustomerFromDatabase → 고객정보 패널, _customerToSessions[custNu]의 최신 세션 표시, SelectSessionInList + SelectSessionInNavigator.

4. **네비게이터/세션 선택 → 고객정보**  
   세션 노드 클릭: Tag = fileName → LoadCustomerForSession(fileName) (AURADATA.CUSTNU → CUSTOMERS).  
   고객 노드 클릭: Tag = custNu → TryLoadCustomerFromDatabase(custNu) + 해당 고객 최신 세션 표시.

---

## 5. AuraComNext DB 연동 구현 (오라컴과 동일)

- **DB 파일**: `AuraComDB.mdb` (ACE.OLEDB.12.0 우선, 실패 시 Jet.OLEDB.4.0). 한글 경로 `AuraCom_kr\AuraComDB.mdb` 우선 탐색.
- **CUSTOMERS**
  - **조회**: `SELECT * FROM CUSTOMERS WHERE CUSTNU = {id}`. 컬럼 NAME, SEX, BIRTH, PHONE, MOBILE, EMAIL, ZIPCODE, ADDRESS, ADDRESS2/ADDRESS_DETAIL, COUNTRY, TEMPERAMENT, MEMO/NOTE, HEIGHT, WEIGHT, BLOODTYPE/BLOOD 등 읽기(없는 컬럼은 GetString catch로 "").
  - **INSERT**: `GetSchema("Columns", "CUSTOMERS")`로 실제 컬럼만 사용. CUSTNU 제외, 나머지 컬럼에 대해 CustomerInfo → valueByCol 매핑 후 리터럴 SQL로 INSERT. **STATE** 컬럼이 있으면 `'정상'` 저장.
  - **UPDATE**: 동일하게 스키마 조회 후, 있는 컬럼만 `SET [col]=리터럴` 로 동적 생성. CUSTNU로 WHERE.
- **AURADATA**
  - 모든 쿼리에서 `STATE = '정상'` 조건 사용. `SELECT FILENAME, CUSTNU, INDATE, INTIME, INCOLOR FROM AURADATA WHERE STATE = '정상' ORDER BY INDF` 등.
  - 세션 파일 경로: `Data` 루트 또는 `Data\정상\` 등 하위 폴더에서 FILENAME과 일치하는 파일 검색(`SearchOption.AllDirectories`).
- **고객탐색(Search customers)**: CUSTOMERS + LEFT JOIN AURADATA, 이름/기간 필터, 최초등록일(MIN(INDATE)), 촬영횟수(COUNT(INDF)). 리터럴 SQL만 사용(매개 변수 없음).
