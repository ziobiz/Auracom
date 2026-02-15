# 고객등록 vs 네비게이터 DB 흐름 분석

## 1. 현상 정리

| 위치 | 등록 직후 표시 | 데이터 출처 |
|------|----------------|-------------|
| **고객정보 패널** (이름·성별·생년월일 등) | 등록한 이름(예: 이선선)이 **정상 표시** | **메모리(폼 결과)** — DB 조회 아님 |
| **네비게이터** (트리 1단계) | "고객 1" 로만 표시 | **DB 조회** — `GetCustomerDisplayName(custNu)` → `TryLoadCustomerFromDatabase(custNu)` |

- 두 번째 등록 시: 고객정보에는 두 번째 사람 이름, 네비게이터는 계속 "고객 1" → 네비게이터는 **항상 DB에서만** 이름을 읽고 있음.

---

## 2. DB 구조 (오라콤 / AuraComNext 공통)

- **단일 DB 파일**: `AuraComDB.mdb` (또는 설정한 경로)
- **회원(고객) 관리**: **CUSTOMERS** 테이블 하나
  - PK: `CUSTNU` 또는 `CUSTNUM` (DB마다 다름)
  - 이름: `NAME` 또는 `Name` (Access 예약어라 대소문자/별칭 주의)
  - 기타: SEX, BIRTH, EMAIL, Phone 등
- **촬영/세션 관리**: **AURADATA** 테이블
  - FILENAME(세션 파일명), CUSTNU(고객 번호), INDATE, INTIME, INCOLOR, STATE 등
  - 네비게이터 2단계(세션 목록)는 AURADATA + _sessionDisplayMap 사용

즉, **회원등록용 테이블과 촬영용 테이블이 나뉘어 있지만**,  
**고객 이름은 CUSTOMERS 한 테이블에만** 있고, 네비게이터도 **같은 CUSTOMERS**에서 읽습니다.

---

## 3. 코드 흐름 (AuraComNext)

### 3.1 고객 등록 시

1. `CustomerRegisterForm` → 사용자가 입력한 `info` (이름 등)
2. `TryInsertCustomerInDatabase(info, out newCustNu, out errMsg)`
   - `TryInsertCustomerSimple(conn, info, ...)` 호출
   - **CUSTOMERS** 테이블 스키마 조회 → 실제 존재하는 컬럼만 사용
   - `valueByCol["NAME"] = info.Name` 등으로 매핑 후 **INSERT INTO CUSTOMERS**
   - PK는 `GetCustomersPkColumnName()`으로 얻은 컬럼(CUSTNU 또는 CUSTNUM)으로 MAX+1 계산
3. 등록 성공 시:
   - `ApplyCustomerToUI(info)` → **고객정보 패널에는 폼에서 넘긴 `info`(메모리)로 표시** → 그래서 이름이 바로 보임
   - `LoadSessionList()` → `_customerToSessions.Clear()` 후 AURADATA 기준으로만 채움 (세션 없는 신규 고객은 여기엔 없음)
   - `_customerToSessions[newCustNu] = new List<string>()` 로 신규 고객 추가
   - `LoadNavigatorTree()` → `_customerToSessions` 기준으로 트리 구성, 각 노드 텍스트는 **GetCustomerDisplayName(custNu)**

결론: **등록 시 이름은 CUSTOMERS 한 테이블, 한 번만 INSERT** 됨. 별도 “네비게이터용 테이블”은 없음.

### 3.2 네비게이터에 이름이 나오는 경로

1. `LoadNavigatorTree()` → `EnsureAllCustomersInSessionMap()` 후 `_customerToSessions` 순회
2. 각 `custNu`에 대해 **GetCustomerDisplayName(custNu)** 호출
3. **GetCustomerDisplayName(custNu)**:
   - (적용 후) 먼저 **캐시** `_customerDisplayNameCache[custNu]` 확인 → 있으면 그대로 반환
   - 없으면 **TryLoadCustomerFromDatabase(custNu)** 호출 → **CUSTOMERS** 테이블에서 `SELECT` 한 행 조회
   - 조회 결과의 이름 컬럼([NAME] AS CustName 또는 SELECT * 후 이름 후보들)으로 `info.Name` 설정
   - 이름이 비어 있으면 `"고객 " + custNu` 반환 → 화면에 "고객 1" 등으로 표시

즉, **네비게이터는 “같은 CUSTOMERS”에서 읽지만**,  
등록 직후에는 **고객정보는 메모리, 네비게이터는 DB 조회**라서,  
DB 읽기(PK 컬럼명, 이름 컬럼명, OleDb 동작)에 문제가 있으면 네비게이터만 "고객 1"로 나옵니다.

---

## 4. 원인 요약

- **테이블이 둘로 나뉜 것이 아님**: 고객 이름은 CUSTOMERS 한 곳에만 쓰고, 네비게이터도 같은 CUSTOMERS에서 읽음.
- **고객정보에만 이름이 나오는 이유**: 고객정보는 등록 직후 **폼 결과(메모리)** 로 채워지고, 네비게이터는 **DB 조회 결과**로만 채워짐.
- **네비게이터에서 "고객 1"만 나오는 이유** (가능 원인):
  1. **PK 컬럼 불일치**: DB는 CUSTNUM만 있는데 CUSTNU로 SELECT 하면 행을 못 찾음 → `TryLoadCustomerFromDatabase`가 null 반환 → "고객 N" 표시.
  2. **이름 컬럼 읽기 실패**: Access/OleDb에서 `Name` 예약어나 컬럼명 대소문자 때문에 `[NAME]`/CustName 읽기가 빈 문자열로 나옴.
  3. **두 번째 등록 시 기존 데이터가 “사라져 보이는” 현상**: `LoadSessionList()`가 `_customerToSessions`를 비운 뒤 AURADATA만 채우므로, 세션이 없는 1번 고객이 맵에서 빠질 수 있음. 이후 `EnsureAllCustomersInSessionMap()`으로 CUSTOMERS 전체를 다시 넣지만, 이 단계가 실패하면 1번이 트리에 안 나오거나, 나와도 이름은 DB에서만 읽어서 여전히 "고객 1"로 나올 수 있음.

---

## 5. 적용한 수정 사항

1. **등록 직후 네비게이터에 이름 표시**
   - 등록 성공 시 `_customerDisplayNameCache[newCustNu] = info.Name` 설정.
   - `GetCustomerDisplayName(custNu)`에서 **캐시를 먼저 보며**, 있으면 DB 조회 없이 그 이름 사용.
   - 따라서 **등록 직후**에는 고객정보와 네비게이터가 **같은 이름(폼에서 입력한 값)**으로 맞춰짐.

2. **DB에서 이름을 읽어오면 캐시에 반영**
   - `TryLoadCustomerFromDatabase`에서 이름을 정상적으로 읽으면 `_customerDisplayNameCache[custNu] = name` 으로 저장.
   - 재실행 후나 다른 경로로 DB에서 이름이 읽히면, 이후 네비게이터에서도 그 이름이 유지되도록 함.

3. **CUSTOMERS 조회 시 CUSTNU/CUSTNUM 둘 다 시도**
   - `TryLoadCustomerFromDatabase`에서 CUSTNU로 한 번, CUSTNUM으로 한 번 SELECT 시도.
   - PK 컬럼명이 DB마다 다른 경우에도 행을 찾을 수 있도록 함.

4. **이름 컬럼 읽기**
   - `[NAME] AS CustName`으로 조회 후 reader에서 "CustName" 또는 ordinal 1로 읽기.
   - 실패 시 `SELECT *` + 이름 후보(NAME, Name, CUSTNAME 등)로 fallback.

---

## 6. 촬영/타이머 로직과의 관계

- **촬영·타이머**는 **AURADATA** 테이블 및 Data 폴더 파일명(FILENAME)과 연동.
- **고객 식별**은 AURADATA.CUSTNU → CUSTOMERS와 연결.
- 따라서 CUSTOMERS에 이름이 올바르게 들어가고, 위와 같이 **CUSTNU/CUSTNUM** 및 **이름 컬럼** 읽기가 맞으면, 촬영·타이머 후에도 네비게이터와 고객정보가 같은 고객(이름)으로 유지됩니다.
- 현재 변경은 “등록 직후 표시”와 “DB에서 이름 읽기”만 보완한 것이므로, **촬영/타이머 로직은 기존 오라콤 구조 그대로** 사용 가능합니다.

---

## 7. 정리

| 질문 | 답 |
|------|----|
| 회원 등록 시 어느 테이블/필드에 입력되나? | **CUSTOMERS** 테이블, 스키마에 있는 이름 컬럼(NAME/Name 등)에 입력됨. |
| 네비게이터 이름은 어디서 오나? | **같은 CUSTOMERS** 테이블에서 `GetCustomerDisplayName` → `TryLoadCustomerFromDatabase`로 조회. |
| 고객정보만 이름이 나오는 이유? | 고객정보는 등록 직후 **메모리(폼 결과)** 로 채워지고, 네비게이터는 **DB 조회**만 사용하기 때문. |
| 적용한 해결? | 등록 직후 **표시용 캐시**로 네비게이터에 같은 이름을 쓰고, DB 읽기(PK/이름 컬럼)를 CUSTNU·CUSTNUM 및 별칭/ordinal fallback으로 보강. |

이 문서는 `docs/AuraCom_데이터_연동_분석.md`와 함께 보면, 전체 DB·UI 흐름을 파악하는 데 도움이 됩니다.
