# AuraCom_eng 폴더 분석 및 AuraComNext 동일 로직 적용

## 1. AuraCom_eng 폴더 구조 (분석 결과)

경로: `D:\Delopment\AuraCom 4.0 (1)\AuraComNext\AuraCom_eng`

| 항목 | 설명 |
|------|------|
| **AuraComDB.mdb** | 고객·세션 DB. CUSTOMERS(고객), AURADATA(측정 세션) |
| **AuraCom_English.exe** | 영어 버전 실행 파일 |
| **Data/** | 측정 데이터 파일. J000101_00000001, J000102_00000001 등 (CUSTOMERS INDEX와 AURADATA로 연동) |
| **Image/** | BalBk.jpg, card1~8.jpg, initial.jpg, wall1/2/4.jpg 등 |
| **RunAura.exe, SetODBC.exe, ijl15.dll, slvc32.dll** | 런타임/ODBC/이미지 라이브러리 |

---

## 2. 영어 버전(AuraCom_English) 동작 정리

- **CUSTOMERS 테이블**: 고객 등록 시 이 테이블에 INSERT. **NAME** 컬럼 = 네비게이터에 표시되는 이름.
- **고객정보 패널**: 등록/검색된 고객의 CUSTOMERS 행 데이터가 그대로 노출.
- **네비게이터**: **CUSTOMERS 테이블의 모든 데이터의 NAME**이 1단계 노드로 표현됨.
- **CUSTOMERS INDEX(CUSTNU)** ↔ **AURADATA**: AURADATA의 CUSTNU = CUSTOMERS의 고객 번호. 해당 고객 이름 아래로 **측정 데이터(세션)**가 연결됨.
- **측정 데이터**: Data 폴더 파일명 = AURADATA.FILENAME, AURADATA.CUSTNU로 어떤 고객 이름 아래에 붙일지 결정.

즉, **형식·로직**은 다음과 같다.

1. **고객 등록** → CUSTOMERS에 INSERT → 고객정보에 해당 행 노출.
2. **네비게이터** = CUSTOMERS 전체를 읽어, 각 행의 **NAME**을 1단계 노드로 표시.
3. **CUSTOMERS INDEX(CUSTNU)** 와 **AURADATA(CUSTNU, FILENAME)** 연동 → 각 이름 아래에 해당 고객의 측정 세션(날짜/시간 등) 표시.

---

## 3. AuraComNext에 동일하게 적용된 사항

### 3.1 DB/폴더 인식

- **AuraCom_eng** 폴더를 DB 검색 후보에 포함: `InitDatabasePath()`에서 `AuraCom`, `AuraComInstalled`, **`AuraCom_eng`** 순으로 `AuraComDB.mdb` 검색.
- `AuraCom_eng\AuraComDB.mdb`, `AuraCom_eng\Data`가 있으면 해당 경로를 후보로 사용.

### 3.2 네비게이터 = CUSTOMERS 전체 NAME

- **EnsureAllCustomersInSessionMap()**: CUSTOMERS 테이블의 **모든** 프라이머리 키(CUSTNU 또는 CUSTNUM)를 읽어 `_customerToSessions`에 넣음. (CUSTNUM, CUSTNU 둘 다 시도.)
- **LoadNavigatorTree()**: `_customerToSessions`를 기준으로 트리 구성. 각 노드 텍스트는 **GetCustomerDisplayName(custNu)** = CUSTOMERS.NAME(또는 등록 직후 캐시된 이름).
- 결과: **CUSTOMERS의 모든 고객이 이름(NAME)으로 네비게이터 1단계에 표시**되며, 영어 버전과 동일한 형태.

### 3.3 고객 등록 → CUSTOMERS + 고객정보 노출

- **TryInsertCustomerInDatabase()** → CUSTOMERS에 INSERT (NAME, SEX, BIRTH, EMAIL, Phone 등).
- 등록 성공 시 **ApplyCustomerToUI(info)** 로 고객정보 패널에 등록된 데이터 노출.
- **GetCustomerDisplayName(custNu)** 에서 등록 직후에는 캐시, 이후에는 **TryLoadCustomerFromDatabase(custNu)** 로 CUSTOMERS.NAME 조회.

### 3.4 CUSTOMERS INDEX ↔ AURADATA 연동 (이름 아래 측정 데이터)

- **TryLoadSessionsFromDatabase()**: AURADATA에서 FILENAME, CUSTNU, INDATE, INTIME, INCOLOR 로드 → `_customerToSessions[custNu]`에 해당 고객의 세션 파일명 목록 저장.
- **LoadNavigatorTree()**: 각 고객 노드(NAME) 아래에 **kv.Value** (해당 CUSTNU의 AURADATA 세션 목록)를 2단계 노드로 표시. GetSessionDisplayText(날짜/시간) 등 사용.
- **Data 폴더**: `_dataDirectory` = DB 파일이 있는 폴더의 **Data** 하위. AURADATA.FILENAME과 1:1로 매칭.

→ **CUSTOMERS INDEX(CUSTNU)와 AURADATA가 연동되어, 각 이름 아래로 측정 데이터가 표시**되는 구조를 유지.

### 3.5 측정 시 해당 이름 아래로 데이터 쌓이게 하기

- 측정(촬영) 시 **현재 선택된 고객** `_currentCustomerNu`의 CUSTNU로 **AURADATA**에 새 행(FILENAME, CUSTNU, INDATE, INTIME, INCOLOR, STATE 등) INSERT.
- 파일은 Data 폴더에 저장.  
→ 회원 검색 또는 신규 등록 후 측정하면, **그 고객 이름 아래로만** 데이터가 쌓이도록 하는 로직은 촬영/타이머 구현에서 `_currentCustomerNu`를 사용하면 됨.

---

## 4. 요약: 영어 버전과 동일하게 유지되는 점

| 항목 | AuraCom English | AuraComNext 적용 |
|------|------------------|-------------------|
| 고객 등록 | CUSTOMERS에 등록 | CUSTOMERS INSERT (TryInsertCustomerInDatabase) |
| 등록 데이터 노출 | 고객정보에 노출 | ApplyCustomerToUI(info) |
| 네비게이터 1단계 | CUSTOMERS의 모든 NAME | EnsureAllCustomersInSessionMap + GetCustomerDisplayName(custNu) = CUSTOMERS.NAME |
| CUSTOMERS INDEX ↔ AURADATA | 이름 아래 측정 데이터 | _customerToSessions[custNu] = AURADATA 해당 CUSTNU의 FILENAME 목록, 트리 2단계에 표시 |
| DATA 폴더 | DB와 같은 폴더의 Data | _dataDirectory = DB 폴더의 Data |

**AuraCom_eng** 폴더를 두고 실행 시, 해당 폴더의 **AuraComDB.mdb**와 **Data**를 사용할 수 있으며, 위와 동일한 형식·로직으로 동작합니다.
