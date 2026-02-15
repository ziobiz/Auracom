# AuraCom 폴더 분석 결과

**분석 일시**: 옮겨 둔 오라콤 폴더 기준  
**폴더 경로**: `AuraComNext\AuraCom\` (프로젝트 폴더 내)

---

## 1. 폴더 구조 요약

```
AuraComNext\AuraCom\
├── Data\                    ← 세션(오라) 이미지 파일들
│   ├── J000101_00000001, J000101_00000002, J000101_00000003
│   ├── J000102_00000001, J000102_00000002
│   ├── J000103_00000001, J000103_00000002, J000103_00000003
│   ├── J000104_00000001, J000104_00000002
│   └── [하위 폴더]           ← 일부 파일 복사본(예: 백업 등)
├── Image\                   ← 오라콤 UI 리소스 (BalBk.jpg, card1~8, form1/2, initial, logo, wall1/2/4 등)
├── AuraComDB.mdb            ← 메인 DB (우리 앱이 이걸 읽어서 이름↔세션 매핑)
├── AuraComDB2mdb            ← 백업/대체용 파일(확장자 없음)
├── RunAura.exe
├── AuraCom_English.exe
├── AuraCom_Taiwan.exe
├── ijl15.dll, slvc32.dll
├── AuraCom.ico, license_eng.txt, SetODBC.exe
└── 기타
```

---

## 2. Data 폴더 (세션 파일)

| 접두사(고객/기기 식별) | 파일 수 | 파일명 예시 |
|------------------------|--------|-------------|
| J000101 | 3 | J000101_00000001, J000101_00000002, J000101_00000003 |
| J000102 | 2 | J000102_00000001, J000102_00000002 |
| J000103 | 3 | J000103_00000001 ~ 00000003 |
| J000104 | 2 | J000104_00000001, J000104_00000002 |

- **확장자 없음**: 오라콤 세션 파일은 보통 확장자 없이 저장됨.
- 우리 앱은 **Data** 폴더와 **AuraComDB.mdb**만 사용하며, Image·exe·dll은 사용하지 않음.

---

## 3. DB 구조 (우리 앱이 사용하는 부분)

### AURADATA (세션 목록)
- **FILENAME**: 세션 파일명 (예: J000102_00000001) — Data 폴더 파일명과 1:1 매칭
- **CUSTNU**: 고객 번호 — CUSTOMERS 테이블과 연결
- **INDATE**: 측정 날짜 (숫자 20260215 또는 DateTime)
- **INTIME**: 측정 시간 (숫자 143052 또는 DateTime)
- **INCOLOR**: 색 이름 (예: Blue, Green) — 있으면 그대로 표시
- **STATE**: '정상' 등 — 정상 세션만 조회
- **INDF**: 정렬용

### CUSTOMERS (고객 정보)
- **CUSTNU**: 고객 번호 (AURADATA.CUSTNU와 연결)
- **NAME**: 고객 이름 — 네비게이터에 “이름”으로 표시
- **SEX**, **BIRTH**, **EMAIL**, **PHONE**, **COUNTRY**, **TEMPERAMENT**, **MEMO** 등

---

## 4. 우리 앱과의 매핑

- **네비게이터**: AuraComDB.mdb를 읽어  
  **이름(CUSTOMERS.NAME)** → **세션 목록(AURADATA.FILENAME + INDATE/INTIME)** 으로 표시.
- **Data 폴더**: `AuraCom\Data\` 경로를 사용해 위 FILENAME에 해당하는 파일을 로드.
- **색**: AURADATA.INCOLOR가 있으면 사용, 없으면 기존 로직(에너지/리스트 순서 등)으로 계산.

옮겨 둔 **AuraCom** 폴더 그대로 두고 앱을 실행하면, 이 Data와 DB를 자동으로 찾아서 위와 같이 분석·매핑해 사용합니다.
