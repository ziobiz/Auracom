# DATA 폴더와 DB 연동 구조

## 1. DATA 폴더가 연동되는 DB는 어디인가?

- **단일 DB 파일**: `AuraComDB.mdb`
- **위치**: 앱이 찾는 경로 중 하나 (실행 파일 기준 상위 폴더의 `AuraCom\AuraComDB.mdb`, `AuraComInstalled\AuraComDB.mdb` 등)
- **저장 경로**: 최초 사용한 DB 경로는 **실행 파일과 같은 폴더**의 `AuraComNext_dbpath.txt`에 저장되며, **다음 실행부터는 이 경로를 우선 사용**합니다. (종료 후 재시작해도 같은 DB 사용)

**DATA 폴더 위치**  
- DB 파일이 있는 폴더의 **Data** 하위 폴더  
- 예: `AuraCom\AuraComDB.mdb` → `AuraCom\Data\`  
- 세션 파일(촬영 결과)은 `Data` 또는 `Data\정상\` 등 하위에 저장됩니다.

---

## 2. DB ↔ DATA 연동 구조

| DB 테이블 | 역할 | DATA 폴더와의 연결 |
|-----------|------|---------------------|
| **CUSTOMERS** | 회원(고객) 정보. 이름, 성별, 생년월일, 전화, 이메일 등 | 없음 (회원 정보만 저장) |
| **AURADATA** | 촬영(측정) 세션 기록. **FILENAME** = Data 폴더 내 파일명, **CUSTNU** = 고객 번호(CUSTOMERS와 연결) | **FILENAME**이 Data 폴더 내 실제 파일명과 1:1 대응 |

- **CUSTNU**: AURADATA의 **CUSTNU** = CUSTOMERS의 고객 번호(PK).  
  → "이 이름(고객) 밑으로 데이터가 쌓인다"는 것은, **해당 고객의 CUSTNU**로 AURADATA에 행이 들어가는 구조입니다.
- **측정 시**: 현재 선택된 고객(`_currentCustomerNu`)의 CUSTNU로 AURADATA에 새 행(FILENAME, CUSTNU, INDATE, INTIME, INCOLOR, STATE 등)을 넣고, 촬영 파일은 Data 폴더에 저장해야, 네비게이터에서 **그 고객 이름 밑**에 세션이 나옵니다.

---

## 3. 회원 검색 / 신규 등록 후 측정 시 "이름 밑으로 데이터가 쌓이는" 구조

1. **회원 검색** 또는 **신규 등록**  
   - 검색으로 고객 선택 시: 해당 고객의 **CUSTNU**가 `_currentCustomerNu`로 설정됨.  
   - 신규 등록 시: 새로 INSERT된 **CUSTNU**가 `_currentCustomerNu`로 설정됨.

2. **측정(촬영)**  
   - 이때 **현재 고객 번호(`_currentCustomerNu`)** 로  
     - CUSTOMERS에는 이미 행이 있음 (검색/등록으로 확정된 고객)  
     - 촬영 결과 파일을 Data 폴더에 저장하고  
     - **AURADATA**에 **FILENAME**(파일명) + **CUSTNU**(현재 고객 번호)** 를 INSERT 해야 함.

3. **네비게이터**  
   - **CUSTOMERS** 기준으로 고객 목록(이름)을 만들고  
   - **AURADATA**에서 FILENAME·CUSTNU를 읽어  
     - 각 고객(CUSTNU)별로 세션 목록(FILENAME)을 묶고  
     - Data 폴더에서 FILENAME에 해당하는 파일을 찾아 표시합니다.  
   → 그래서 "회원 검색 또는 신규 등록 → 측정"이면, **그 이름(고객) 밑으로만** 데이터(세션)가 쌓이도록 하려면, **측정 시 AURADATA에 반드시 현재 고객 CUSTNU를 넣어야** 합니다.

요약:  
- **DATA에 있는 파일이 연동되는 DB** = `AuraComNext_dbpath.txt`에 저장된 경로의 **AuraComDB.mdb** (최초 실행 시 자동 선택·저장).  
- **이름 밑으로 연동** = **AURADATA.CUSTNU**가 **CUSTOMERS**의 고객 번호와 같고, 측정 시 **현재 선택된 고객의 CUSTNU**로 AURADATA에 INSERT되는 구조입니다.

---

## 4. 종료 후 재시작 시 "데이터가 사라지고 J000101만 나오는" 현상

- **원인 가능성**  
  1. **DB 경로가 바뀜**  
     - 재시작 시 다른 `AuraComDB.mdb`를 찾아서 사용하면, 새로 등록한 고객/세션이 없는 DB를 열게 됨.  
     - **대응**: `AuraComNext_dbpath.txt`에 최초 사용 DB 경로를 저장하고, 다음 실행부터는 이 경로를 우선 사용하도록 수정함.  
  2. **세션 목록이 AURADATA만 사용**  
     - `LoadSessionList()`는 AURADATA만 읽어서 _customerToSessions를 채움.  
     - **EnsureAllCustomersInSessionMap()**으로 CUSTOMERS 전체를 다시 넣고, 캐시에 있던 고객도 보강하므로, **같은 DB**를 쓰면 등록한 고객(이선선, 두 번째 회원)은 네비게이터에 나와야 함.  
  3. **J000101만 나옴**  
     - AURADATA에 기존 J000101 관련 행만 있고, 새로 등록한 고객의 세션이 없으면, **파일 기준**으로만 그룹 지을 때 J000101 같은 접두사로 묶일 수 있음.  
     - **같은 DB**를 유지하고, CUSTOMERS 전체를 넣는 로직(EnsureAllCustomersInSessionMap + 캐시 보강)이면, 재시작 후에도 등록한 2명이 "이름"으로 나와야 함.

---

## 5. 정리

| 질문 | 답 |
|------|----|
| DATA에 있는 파일이 연동되는 DB는? | **AuraComDB.mdb** (경로는 `AuraComNext_dbpath.txt`에 저장되어 재시작 후에도 동일 경로 사용) |
| 데이터가 "이름 밑으로" 쌓이는 구조? | **AURADATA.CUSTNU** = **CUSTOMERS** 고객 번호. 측정 시 **현재 고객 CUSTNU**로 AURADATA에 INSERT하면, 네비게이터에서 그 **고객 이름** 밑에 세션이 표시됨. |
| 회원 검색/신규 등록 후 측정? | 검색/등록으로 **현재 고객(_currentCustomerNu)** 이 정해진 뒤, 측정 시 이 **CUSTNU**로 AURADATA에 넣고, 파일은 Data에 저장하면 됨. |

이 문서는 `docs/고객등록_네비게이터_DB_흐름_분석.md`, `docs/AuraCom_데이터_연동_분석.md`와 함께 보시면 됩니다.
