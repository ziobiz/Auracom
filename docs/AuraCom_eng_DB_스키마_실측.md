# AuraCom_eng DB 스키마 (실제 읽기 결과)
# 경로: AuraCom_eng\AuraComDB.mdb
# 일시: 2026-02-15 20:58:55

## 테이블: AURADATA (AuraCom_eng 실제)

| 컬럼 | 용도 |
|------|------|
| **INDEX** | 행 번호. ORDER BY용. |
| **CUSTNUM** | 고객 번호 = CUSTOMERS.INDEX |
| **FILENAME** | 세션 파일명 |
| **ADATE** | 촬영일 (날짜) |
| **ATIME** | 촬영 시간 |
| **COLOR** | 색상(숫자 1,4 등) |
| **STATE** | **'Nor.'** (3글자, 마침표 포함) |

한글판과 다름: INDATE/INTIME/INCOLOR 없음 → ADATE/ATIME/COLOR. STATE = '정상'/'Normal' 아님 → **'Nor.'**

## 테이블: CUSTOMERS (AuraCom_eng 실제)

| 컬럼 | 용도 |
|------|------|
| **INDEX** | PK (101, 102, 103...) |
| **NAME** | 고객 이름 (네비게이터 1단계) |
| SEX, BIRTHDAY, PHONE, MOBILPH, EMAIL, ADDRESS, ADDRESS2, ZIPCODE, HEIGHT, WEIGHT, BLOODTYPE, STATE, REGDAY 등 | 기타 |

한글판과 다름: CUSTNU/CUSTNUM 없음 → **INDEX**가 PK.

## AuraComNext 적용 규칙

1. **AURADATA 로드**: `SELECT FILENAME, CUSTNUM, [INDEX], ADATE, ATIME, COLOR FROM AURADATA WHERE STATE = 'Nor.' ORDER BY [INDEX]` (단일 쿼리)
2. **CUSTOMERS 로드**: `SELECT [INDEX], [NAME] FROM CUSTOMERS ORDER BY [INDEX]` (단일 쿼리)
3. 네비게이터: CUSTOMERS.INDEX = custNu, CUSTOMERS.NAME = 표시 이름. AURADATA.CUSTNUM = CUSTOMERS.INDEX.
