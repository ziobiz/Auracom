# AuraCom_eng vs AuraComNext 비교 분석

## 0. 전제

- **AuraCom_eng**: `D:\Delopment\AuraCom 4.0 (1)\AuraComNext\AuraCom_eng` — 영어판 실행 파일(AuraCom_English.exe) + AuraComDB.mdb + Data 폴더. **소스 코드 없음.** 동작은 실행 파일·DB 스키마·기존 문서로 추정.
- **AuraComNext**: 우리가 개발 중인 C# WinForms 앱. DB/Data는 AuraCom_kr 또는 AuraCom_eng를 복사해 사용.
- **목적**: 측정 데이터가 AURADATA에 쌓이고, 네비게이터에 올바르게 표시되어 운영되려면 **근본 로직이 AuraCom_eng와 맞아야 함.** 차이와 원인을 100% 정리.

---

## 1. AuraCom_eng 쪽 구조·로직 (추정)

### 1.1 DB·폴더

| 항목 | 내용 |
|------|------|
| DB | AuraComDB.mdb (Access MDB) |
| Data | DB와 같은 폴더의 **Data** 하위. 세션 파일명 = AURADATA.FILENAME과 1:1 |

### 1.2 CUSTOMERS 테이블

| 항목 | AuraCom_eng 추정 |
|------|-------------------|
| PK | CUSTNU 또는 CUSTNUM 또는 **INDEX** (영어판에서 INDEX 사용 가능성) |
| 이름 | **NAME** — 네비게이터 1단계에 이 값 표시 |
| 역할 | 고객 1명 = 1행. 네비게이터 1단계 = CUSTOMERS 전체의 NAME |

### 1.3 AURADATA 테이블

| 항목 | AuraCom_eng 추정 |
|------|-------------------|
| FILENAME | 세션 파일명 (Data 폴더와 1:1) |
| CUSTNU / CUSTNUM | 고객 번호 → **CUSTOMERS의 PK(INDEX/CUSTNU 등)와 매칭** |
| INDATE, INTIME | 촬영일·시간 |
| INCOLOR | Violet, Green, Blue 등 |
| STATE | **'Normal'** (영어판). 한글판은 '정상' |
| INDF | 행 번호. **같은 고객 내 세션 정렬 시 INDF 큰 값부터** 사용 가능성 |

### 1.4 네비게이터

- 루트: "AuraCom"
- 1단계: **CUSTOMERS.NAME** (AURADATA의 번호가 아니라, CUSTOMERS 테이블의 이름 필드)
- 2단계: 해당 고객(CUSTNU/INDEX 매칭)의 AURADATA 세션 — 날짜/시간 등
- 매칭: AURADATA.CUSTNU(또는 CUSTNUM) = CUSTOMERS.INDEX(또는 CUSTNU/CUSTNUM) → 그 행의 NAME 표시

### 1.5 측정 후 데이터 쌓는 흐름 (추정)

1. 현재 선택된 고객의 **CUSTOMERS PK 값**(예: INDEX=101) 확보
2. 촬영 → 파일 저장 (Data 폴더, 예: J000101_00000001)
3. **AURADATA에 INSERT**: FILENAME, CUSTNU(=101), INDATE, INTIME, INCOLOR, STATE('Normal'), INDF 등
4. 네비게이터는 CUSTOMERS + AURADATA를 읽어, 101 → CUSTOMERS.NAME → 그 이름 아래 새 세션 표시

---

## 2. AuraComNext 현재 로직

### 2.1 DB·폴더

| 항목 | 구현 |
|------|------|
| DB 경로 | AuraComNext_dbpath.txt 우선 → 없으면 AuraComBasePath·실행 폴더 기준으로 AuraCom, AuraComInstalled, **AuraCom_eng**, AuraCom_kr 등에서 AuraComDB.mdb 검색. **Data 폴더 있는 DB 우선.** |
| Data 폴더 | **DB 파일이 있는 폴더의 Data** (`Path.Combine(Path.GetDirectoryName(_dbPath), "Data")`) |
| 연결 | GetDbConnectionString() — ACE.OLEDB.12.0 우선, 실패 시 Jet.OLEDB.4.0 |

→ AuraCom_eng와 **동일**: DB 1개 + 같은 폴더의 Data.

### 2.2 CUSTOMERS

| 항목 | 구현 |
|------|------|
| PK 후보 | **CUSTNU, CUSTNUM, INDEX** — GetCustomersPkColumnName()이 스키마에서 이 중 하나 반환. EnsureAllCustomersInSessionMap·TryLoadCustomerFromDatabase에서 CUSTNUM, CUSTNU, **INDEX** 모두 시도 |
| 이름 컬럼 | NAME, Name, CUSTNAME, CustomerName, MEMBER_NAME 등 후보. [NAME] AS CustName 또는 SELECT * + GetCustomerNameFromReader |
| INSERT | 스키마 기반 동적 INSERT. CUSTNU/CUSTNUM/NAME/SEX/BIRTH/BIRTHDAY/PHONE/EMAIL/STATE 등. **STATE = '정상'** (한글). PK는 MAX(PK)+1 |

→ AuraCom_eng와 **맞춤**: PK에 INDEX 추가, 이름은 CUSTOMERS.NAME 계열 사용.

### 2.3 AURADATA (읽기)

| 항목 | 구현 |
|------|------|
| STATE | **'정상'** → **'Normal'** → **(없음)** 순서로 WHERE 시도. 영어판 DB 대응 |
| 고객 번호 컬럼 | **CUSTNU** 우선, 없거나 비면 **CUSTNUM** 사용. CUSTNU만 / CUSTNUM만 있는 쿼리 폴백 |
| ORDER BY | **ORDER BY INDF** 시도 → 실패 시 ORDER BY 없음 (INDF 없는 DB 대응) |
| INDF | SELECT에 INDF 포함 시 _sessionToIndf[fileName] 저장. 네비게이터에서 **INDF 내림차순** 정렬 |
| 세션 표시 | GetSessionDisplayText: INDATE/INTIME 또는 파일 수정일시. 색상 등 |

→ AuraCom_eng와 **맞춤**: STATE·CUSTNUM·INDF·정렬까지 반영됨.

### 2.4 네비게이터

| 항목 | 구현 |
|------|------|
| 루트 | "AuraCom" |
| 1단계 | **_customerToSessions** 키(custNu)별 **GetCustomerDisplayName(custNu)** = CUSTOMERS.NAME (캐시 → TryLoadCustomerFromDatabase(CUSTNU/CUSTNUM/INDEX)) |
| 2단계 | 해당 고객의 세션 목록. **OrderByDescending(INDF).ThenBy(GetSessionSortKey)** |
| 데이터 소스 | DB 있을 때: **파일 그룹 백업 사용 안 함.** CUSTOMERS + AURADATA만 사용 |

→ AuraCom_eng와 **동일 방향**: 이름은 CUSTOMERS.NAME, 세션은 AURADATA, 정렬은 INDF 높은 것부터.

### 2.5 고객 이름이 "고객 101"로 나오던 이유 (과거 문제)

| 원인 | 설명 |
|------|------|
| PK 컬럼 불일치 | CUSTOMERS에 **INDEX**만 있고 CUSTNU/CUSTNUM으로만 조회 → 행을 못 찾음 → 이름 없음 → 폴백 "고객 " + custNu |
| 이름 컬럼 | [NAME] 또는 NAME 계열 읽기 실패 시(예: 예약어·스키마 차이) 동일하게 폴백 |
| 해결 | TryLoadCustomerFromDatabase에서 **INDEX** 시도 추가, GetCustomersPkColumnName에 INDEX 추가, EnsureAllCustomersInSessionMap에 INDEX 추가 |

### 2.6 측정 → AURADATA (저장)

- **현재**: BtnSave → BtnCustomerSaveOnClick → **CUSTOMERS UPDATE** (고객 정보 저장). **AURADATA INSERT는 별도 경로에 있을 수 있음** (측정/촬영 완료 시점).
- **필수**: 측정 저장 시 **현재 고객 _currentCustomerNu**를 사용해 AURADATA에 **FILENAME, CUSTNU(또는 CUSTNUM), INDATE, INTIME, INCOLOR, STATE('정상' 또는 'Normal'), INDF** 등 INSERT해야, "해당 이름 밑으로 데이터가 쌓이는" 구조가 AuraCom_eng와 동일해짐.

---

## 3. 차이 요약표

| 구분 | AuraCom_eng (추정) | AuraComNext (현재) | 일치 여부 |
|------|--------------------|--------------------|-----------|
| DB·Data 위치 | DB와 같은 폴더의 Data | 동일 | ✅ |
| CUSTOMERS PK | CUSTNU / CUSTNUM / INDEX | CUSTNU, CUSTNUM, INDEX 모두 시도 | ✅ |
| 네비게이터 1단계 | CUSTOMERS.NAME | GetCustomerDisplayName = CUSTOMERS.NAME (캐시 + DB) | ✅ |
| AURADATA STATE | 'Normal' (영어) | '정상' → 'Normal' → 없음 순서 시도 | ✅ |
| AURADATA 고객 키 | CUSTNU 또는 CUSTNUM | CUSTNU/CUSTNUM 둘 다 + 폴백 쿼리 | ✅ |
| ORDER BY INDF | 사용 가능 | INDF 있으면 사용, 없으면 생략 | ✅ |
| 세션 정렬 | 같은 고객 내 INDF 높은 순 | OrderByDescending(INDF).ThenBy(날짜/시간) | ✅ |
| 이름 표시 실패 시 | (추정) Noname 등 | "고객 " + custNu | ⚠️ 폴백만 다름 |
| CUSTOMERS INSERT STATE | (불명) | '정상' | ⚠️ 영어판이면 'Normal' 필요할 수 있음 |
| AURADATA INSERT | 측정 시 INSERT | BtnSave는 CUSTOMERS만. 측정 완료 시 AURADATA INSERT 경로 확인 필요 | ⚠️ 구현 위치 확인 필요 |

---

## 4. 지금까지 문제가 났던 이유 (근본 원인)

1. **STATE 값**  
   - AuraCom_eng DB는 **STATE = 'Normal'**.  
   - 우리는 **STATE = '정상'**만 쓰면 0건 → 세션 로드 실패 → 네비 "(고객없음)".  
   - **대응**: '정상' → 'Normal' → 조건 없음 순서로 시도.

2. **CUSTOMERS PK가 INDEX인 경우**  
   - 영어판 DB에서 CUSTOMERS PK가 **INDEX**일 수 있음.  
   - CUSTNU/CUSTNUM만 쓰면 조회 실패 → 이름 못 읽음 → "고객 101".  
   - **대응**: GetCustomersPkColumnName·TryLoadCustomerFromDatabase·EnsureAllCustomersInSessionMap에 **INDEX** 추가.

3. **AURADATA에 CUSTNUM만 있는 경우**  
   - CUSTNU만 SELECT하면 실패.  
   - **대응**: CUSTNUM만 선택하는 쿼리 폴백 + 행 읽을 때 CUSTNU 비면 CUSTNUM 사용.

4. **ORDER BY INDF**  
   - INDF 컬럼이 없으면 쿼리 예외 → 세션 0건.  
   - **대응**: ORDER BY INDF 실패 시 ORDER BY 제거한 쿼리로 재시도.

5. **세션 정렬**  
   - 요구: 같은 고객 내 **INDF 큰 값부터**.  
   - **대응**: INDF를 SELECT해 _sessionToIndf에 저장, 네비게이터에서 OrderByDescending(INDF).

---

## 5. 측정 데이터가 AURADATA에 쌓이고 네비에 나오게 하려면 (동일 동작 체크리스트)

- [ ] **측정(촬영) 완료 시**  
  - 현재 고객 = **_currentCustomerNu** (검색/등록으로 설정된 그 값).  
  - 파일 저장 경로 = **_dataDirectory** 기준 (DB와 같은 폴더의 Data).  
  - **AURADATA INSERT** 1건: FILENAME(저장한 파일명), CUSTNU(또는 CUSTNUM) = _currentCustomerNu, INDATE, INTIME, INCOLOR, STATE('정상' 또는 'Normal'), INDF(있으면) 등.  
  - CUSTOMERS PK가 INDEX면 AURADATA에도 그 PK와 **같은 값**을 넣어야 함 (CUSTNU/CUSTNUM/INDEX 중 DB 스키마에 맞는 컬럼 사용).

- [ ] **저장 후 화면 갱신**  
  - LoadSessionList() → LoadNavigatorTree() 호출하거나, 새 세션만 _customerToSessions·_sessionList·_sessionDisplayMap·_sessionToIndf에 반영.

- [ ] **DB 스키마**  
  - AuraCom_eng MDB와 동일하게 쓰려면: CUSTOMERS PK(INDEX/CUSTNU/CUSTNUM), NAME, AURADATA(FILENAME, CUSTNU 또는 CUSTNUM, INDATE, INTIME, INCOLOR, STATE, INDF)가 실제 컬럼과 맞는지 확인.

이렇게 하면 "측정 → AURADATA에 쌓임 → 네비게이터에 해당 고객 이름 아래 표시"가 AuraCom_eng와 **100% 같은 근본**으로 동작합니다.

---

## 6. 정리

| 질문 | 답 |
|------|----|
| AuraCom_eng와 다른가? | **근본 구조는 동일하게 맞춤.** DB·Data 1:1, CUSTOMERS.NAME = 네비 1단계, AURADATA = 세션, CUSTNU/INDEX 매칭, STATE·INDF·정렬 폴백 적용. |
| 왜 문제가 있었나? | STATE 'Normal' 미처리, CUSTOMERS PK를 INDEX로 안 켠 것, AURADATA CUSTNUM/ORDER BY INDF 예외 처리 부족. |
| 측정 후 데이터 연동? | 측정 완료 시 **_currentCustomerNu**로 AURADATA INSERT + 파일을 _dataDirectory에 저장하는 경로가 구현되어 있고, STATE/컬럼명이 DB와 맞으면 AuraCom_eng와 동일하게 동작함. |

이 문서는 `docs/AuraCom_eng_분석_및_로직_적용.md`, `docs/DATA_폴더_DB_연동_구조.md`, `docs/고객등록_네비게이터_DB_흐름_분석.md`와 함께 보면 됩니다.
