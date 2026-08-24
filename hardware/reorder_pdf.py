# -*- coding: utf-8 -*-
"""Reorder AuraCom initial design document (순서정의.pdf) into logical sequence."""
from pathlib import Path
import fitz

SRC = Path(r"c:\Users\ziobi\Downloads\순서정의.pdf")
OUT = Path(__file__).resolve().parent / "AuraCom_초기설계_정리본.pdf"

# Original 1-based page index -> new order rationale (see comments)
ORDER = [
    2,   # 1  오라센서 측정원리
    3,   # 2  영역별 오라데이터 분포
    4,   # 3  영역별 오라데이터 분포표 (주석)
    5,   # 4  영역별 오라데이터 분포표 (정리본)
    18,  # 5  2. AURACOM 입력단 회로구성
    1,   # 6  5 CHANNEL — 채널·색상·영역 매핑
    19,  # 7  3. AURACOM 색상구분과 배치도
    20,  # 8  4. AURACOM 그래프 표시식 / 오라색상표
    21,  # 9  Physical-Mind-Spiritual Energy / 활력도·안정도
    6,   # 10 Test JIG 연결도
    7,   # 11 AURACOM1-2 Analog 회로도
    11,  # 12 AURACOM 1-2 디지털(메인) 회로도
    10,  # 13 AURACOM1-2 Analog 회로도 (참고본)
    8,   # 14 Set Test Flow
    9,   # 15 Set Test JIG 측정값
    12,  # 16 PCB Rev.02 사양 (첨부파일·드릴·치수)
    14,  # 17 a2_sil.gbr (silk)
    16,  # 18 a2_cmp.gbr (component)
    13,  # 19 a2_sol.gbr (solder)
    15,  # 20 a2_msk.gbr (mask)
    17,  # 21 a2_drill.gbr (drill)
]

TOC = [
    ("1", "오라센서 측정원리"),
    ("2", "영역별 오라데이터 분포"),
    ("3", "영역별 오라데이터 분포표 (주석)"),
    ("4", "영역별 오라데이터 분포표 (정리본)"),
    ("5", "AURACOM 입력단 회로구성"),
    ("6", "5 CHANNEL — 채널·색상·영역 매핑"),
    ("7", "AURACOM 색상구분과 배치도"),
    ("8", "AURACOM 그래프 표시식 / 오라색상표"),
    ("9", "Physical-Mind-Spiritual Energy / 활력도·안정도"),
    ("10", "Test JIG 연결도"),
    ("11", "AURACOM1-2 Analog 회로도"),
    ("12", "AURACOM 1-2 디지털(메인) 회로도"),
    ("13", "AURACOM1-2 Analog 회로도 (참고본)"),
    ("14", "Set Test Flow"),
    ("15", "Set Test JIG 측정값"),
    ("16", "PCB Rev.02 사양"),
    ("17", "PCB Silk Layer (a2_sil.gbr)"),
    ("18", "PCB Component Layer (a2_cmp.gbr)"),
    ("19", "PCB Solder Layer (a2_sol.gbr)"),
    ("20", "PCB Mask Layer (a2_msk.gbr)"),
    ("21", "PCB Drill Layer (a2_drill.gbr)"),
]


FONT = Path(r"C:\Windows\Fonts\malgun.ttf")
FONT_B = Path(r"C:\Windows\Fonts\malgunbd.ttf")


def add_cover(doc: fitz.Document) -> None:
    page = doc.new_page(width=595, height=842)  # A4
    page.insert_font(fontname="ko", fontfile=str(FONT))
    page.insert_font(fontname="kob", fontfile=str(FONT_B))

    y = 70
    page.insert_text((50, y), "AuraCom 초기 설계 문서 (정리본)", fontsize=18, fontname="kob")
    y += 28
    page.insert_text((50, y), "원본: 순서정의.pdf", fontsize=11, fontname="ko")
    y += 18
    page.insert_text((50, y), "페이지를 내용 흐름에 맞게 재배열하였습니다.", fontsize=11, fontname="ko")
    y += 30

    page.insert_text((50, y), "■ 구성", fontsize=13, fontname="kob")
    y += 20
    for line in [
        "I.   측정 원리 및 데이터 매핑",
        "II.  회로·채널·색상·그래프 알고리즘",
        "III. 하드웨어 회로도 및 Test JIG",
        "IV.  제품 테스트 절차",
        "V.   PCB 제작 사양 및 Gerber",
    ]:
        page.insert_text((60, y), line, fontsize=11, fontname="ko")
        y += 16

    y += 14
    page.insert_text((50, y), "■ 목차", fontsize=13, fontname="kob")
    y += 18
    for no, title in TOC:
        page.insert_text((60, y), f"{no:>2}. {title}", fontsize=10, fontname="ko")
        y += 14


def main() -> None:
    if not SRC.exists():
        raise SystemExit(f"Source not found: {SRC}")

    src = fitz.open(str(SRC))
    if len(src) != len(ORDER):
        raise SystemExit(f"Expected {len(ORDER)} pages, got {len(src)}")

    out = fitz.open()
    add_cover(out)

    for idx in ORDER:
        out.insert_pdf(src, from_page=idx - 1, to_page=idx - 1)

    out.save(str(OUT), garbage=4, deflate=True)
    out.close()
    src.close()
    print(f"Saved: {OUT}")
    print(f"Pages: cover + {len(ORDER)} = {len(ORDER) + 1}")


if __name__ == "__main__":
    main()
