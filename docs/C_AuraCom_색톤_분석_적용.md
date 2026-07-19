# 오라컴(C:\AuraCom) 색톤·표시 분석 — AURIC 적용 근거

> 분석일: 2026-07-20 | 소스: `C:\AuraCom`

## 한 줄 결론

| 항목 | 오라컴 동작 | AURIC 적용 |
|------|-------------|------------|
| 세션 색 | `ADATA` 평균 → COLOR 1~7 (`AURADATA.COLOR`) | `AuraComColorFromAData` (동일 밴드) |
| 네비 색 라벨 | `Data/SessionDisplay.txt` (실측 UI) | SessionDisplay 최우선 로드 |
| 홀리스틱 이미지 | `Data\{FILENAME}` JPEG **그대로** 표시 | 원본 경로 직접 표시, **재렌더 금지** |
| 신규 측정 이미지 | 센서→렌더 후 Data에 저장 | COLOR 뱅크에서 SessionDisplay 동일 색 실측 JPEG 최근접 |

## C:\AuraCom 구성

- `AuraCom_English.exe` / `AuraCom_Taiwan.exe` — 본체
- `AuraComDB.mdb` — CUSTOMERS / AURADATA / BODYFATDATA
- `Data\` — 세션 JPEG(확장자 없음) + `.adata` + SessionDisplay / ColorOverride / CustomerPrefix
- `Image\` — UI 스킨(카드·로고), 세션 아우라 아님
- `ijl15.dll` — Intel JPEG 라이브러리 (저장용)

## COLOR 밴드 (DB + .adata 실측)

```
1 Red    mean < 42
2 Orange [42, 62)
3 Yellow [62, 66)
4 Green  [66, 97)
5 Blue   [97, 113)
6 Indigo [113, 136)
7 Violet >= 136
```

- MDB AURADATA: 기존 검증 유지
- `Data\*.adata` 11건 vs SessionDisplay: **11/11 일치**
- 이미지 주조색 vs SessionDisplay: 125건 중 **46건 불일치** → 색은 JPEG가 아니라 ADATA

## SessionDisplay 색 분포 (125)

Green 37, Orange 33, Violet 19, Yellow 11, Red 10, Blue 9, Indigo 6

## 적용 규칙 (코드)

1. `_dataDirectory` 후보 1순위 = `C:\AuraCom\Data`
2. `SessionDisplay.txt` = `C:\AuraCom\Data` 우선
3. `UpdateAuraDisplay`: 오라컴 원본 경로로 해석, **원본이면 TryRerender 스킵**
4. `AuraComAuraRenderer`: 신규 측정 시에만 SessionDisplay 색별 `C:\AuraCom\Data` JPEG 뱅크 사용 (재채색·얼굴 마스크 없음)

## 검증 방법

- COM05/06/07 세션 클릭 → AuraCom과 동일 JPEG·동일 색 점
- 신규 측정 → ADATA COLOR + 같은 색 뱅크 이미지
