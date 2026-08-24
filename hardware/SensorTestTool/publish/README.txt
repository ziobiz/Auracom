# AuraSensorTestTool — Hardware vendor acceptance tool

AuraCom / AURIC use the **same sensor protocol**.  
If this tool shows **PASS**, the board must work the same in AuraCom and AURIC.

Languages: 한국어 / English / 中文 (top toolbar)

## Install & run

1. Run `AURIC_AuraSensorTestTool_Setup_v1.0.0.exe`
2. Start **AURIC 센서 호환성 테스트 도구**
3. Select language → select COM port
4. Place both hands on LEFT/RIGHT plates → **Run Full Test**
5. Confirm overall **PASS** → **Save Report** (txt)

## Features

| Feature | Description |
|---------|-------------|
| Measure (Rff) | One measurement: raw log + numbers |
| Run Full Test | Auto T1~T8 → PASS/FAIL |
| Parse Log File | Offline serial capture analysis |
| Save Report | Result txt for vendor → buyer |

## On screen

- Raw TX/RX log
- 10 samples × 5 channels hex + checksum OK/FAIL
- ADATA 50-byte hex
- Mean + COLOR (1~7, Red~Violet)
- No aura image — data only

## Acceptance flow

1. AuraSensorTestTool → PASS  
2. AuraCom (legacy) same board  
3. AURIC (new) same board  

ADATA hex / mean / COLOR must match across all three.
