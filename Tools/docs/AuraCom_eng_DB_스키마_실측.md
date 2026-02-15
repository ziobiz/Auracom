# AuraCom_eng DB 스키마 (실제 읽기 결과)
# 경로: d:\Delopment\AuraCom 4.0 (1)\AuraComNext\AuraCom_eng\AuraComDB.mdb
# 일시: 2026-02-15 20:58:55

## 테이블: AURADATA

- **ADATA** (DataType: 130)
- **ADATE** (DataType: 7)
- **AINDEX** (DataType: 3)
- **AMEMO** (DataType: 130)
- **ATIME** (DataType: 7)
- **COLOR** (DataType: 3)
- **CUSTNUM** (DataType: 3)
- **FILENAME** (DataType: 130)
- **INDEX** (DataType: 3)
- **STATE** (DataType: 130)

샘플 행 (상위 3건):
| INDEX | CUSTNUM | AINDEX | ADATA | AMEMO | ADATE | ATIME | COLOR | FILENAME | STATE |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 259 | 101 | 1 | 1B213D331B1B213D331C1B213D331C1B213D3... |  | 2025-03-03 오전 12:00:00 | 1899-12-30 오후 6:21:27 | 1 | J000101_00000001 | Nor. |
| 260 | 102 | 1 | 39433B3C4D4745463C5249454B3C5448454D3... |  | 2025-03-03 오전 12:00:00 | 1899-12-30 오후 6:26:59 | 4 | J000102_00000001 | Nor. |
| 261 | 102 | 2 | 10102E1E11111130201513133323171515342... |  | 2025-03-03 오전 12:00:00 | 1899-12-30 오후 6:28:32 | 1 | J000102_00000002 | Nor. |

## 테이블: BODYFATDATA

- **CUSTINDEX** (DataType: 3)
- **CUSTNUM** (DataType: 3)
- **INDEX** (DataType: 3)
- **LEFTFFAT** (DataType: 3)
- **LEFTHFAT** (DataType: 3)
- **LIGHTFFAT** (DataType: 3)
- **LIGHTHFAT** (DataType: 3)
- **LOWBODYFAT** (DataType: 3)
- **MEANFAT** (DataType: 130)
- **MEASUREDAY** (DataType: 7)
- **MEMO** (DataType: 130)
- **STATE** (DataType: 130)
- **UPBODYFAT** (DataType: 3)

샘플 행 (상위 3건):
| INDEX | CUSTNUM | CUSTINDEX | MEANFAT | MEMO | MEASUREDAY | LEFTHFAT | LIGHTHFAT | LEFTFFAT | LIGHTFFAT | UPBODYFAT | LOWBODYFAT | STATE |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
(행 없음)

## 테이블: CUSTOMERS

- **ADDRESS** (DataType: 130)
- **ADDRESS2** (DataType: 130)
- **BIRTHDAY** (DataType: 7)
- **BLOODTYPE** (DataType: 130)
- **EMAIL** (DataType: 130)
- **HEIGHT** (DataType: 2)
- **INDEX** (DataType: 3)
- **MOBILPH** (DataType: 130)
- **NAME** (DataType: 130)
- **PHONE** (DataType: 130)
- **REGDAY** (DataType: 7)
- **RESINUM** (DataType: 130)
- **SEX** (DataType: 130)
- **SPECIALMEMO** (DataType: 130)
- **STATE** (DataType: 130)
- **WEIGHT** (DataType: 2)
- **ZIPCODE** (DataType: 130)

샘플 행 (상위 3건):
| INDEX | NAME | SEX | BIRTHDAY | PHONE | MOBILPH | EMAIL | ADDRESS | ADDRESS2 | ZIPCODE | HEIGHT | WEIGHT | BLOODTYPE | SPECIALMEMO | STATE | RESINUM | REGDAY |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 101 | Noname |  | 2025-03-03 오전 12:00:00 |  |  |  |  |  |  | 0 | 0 |  |  | Nor. |  | 2025-03-03 오전 12:00:00 |
| 102 | Kim | M | 1955-03-25 오전 12:00:00 | 010-6265-1539 |  |  |  |  | - | 0 | 0 |  |  | Nor. |  | 2025-03-03 오전 12:00:00 |
| 103 | gil | M | 2000-01-01 오전 12:00:00 |  |  |  |  |  | - | 0 | 0 |  |  | Nor. |  | 2025-03-03 오전 12:00:00 |

