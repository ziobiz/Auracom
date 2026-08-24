# -*- coding: utf-8 -*-
"""초기 21장 설계 vs 현행 AuraCom/AURIC 항목별 대조표 PDF."""
from pathlib import Path
from fpdf import FPDF

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "AuraCom_초기21장_vs_현행_대조표.pdf"
FONT = Path(r"C:\Windows\Fonts\malgun.ttf")
FONT_B = Path(r"C:\Windows\Fonts\malgunbd.ttf")
DATE = "2026-08-24"
VERSION = "1.0"


class Doc(FPDF):
    def header(self):
        if self.page_no() == 1:
            return
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 6, "초기 21장 vs 현행 AuraCom/AURIC 대조표", align="R", new_x="LMARGIN", new_y="NEXT")
        self.ln(2)

    def footer(self):
        self.set_y(-12)
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 8, f"{self.page_no()}", align="C")


def h1(pdf: Doc, t: str):
    pdf.ln(3)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 13)
    pdf.set_text_color(20, 20, 20)
    pdf.multi_cell(0, 7, t)
    pdf.ln(1)


def h2(pdf: Doc, t: str):
    pdf.ln(2)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 11)
    pdf.set_text_color(30, 30, 30)
    pdf.multi_cell(0, 6, t)
    pdf.ln(1)


def p(pdf: Doc, t: str):
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 10)
    pdf.set_text_color(30, 30, 30)
    pdf.multi_cell(0, 5.5, t)
    pdf.ln(1)


def note(pdf: Doc, t: str):
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 9)
    pdf.set_text_color(80, 80, 80)
    pdf.multi_cell(0, 5, t)
    pdf.ln(1)


def bullet(pdf: Doc, items: list[str]):
    pdf.set_font("Body", "", 10)
    pdf.set_text_color(30, 30, 30)
    for it in items:
        pdf.set_x(pdf.l_margin)
        pdf.multi_cell(0, 5.5, f"- {it}")
    pdf.ln(1)


def table(pdf: Doc, headers: list[str], rows: list[list[str]], col_w: list[float] | None = None):
    if col_w is None:
        w = (pdf.w - pdf.l_margin - pdf.r_margin) / len(headers)
        col_w = [w] * len(headers)

    def header_row():
        pdf.set_x(pdf.l_margin)
        pdf.set_font("BodyB", "", 8)
        pdf.set_fill_color(235, 235, 235)
        pdf.set_text_color(20, 20, 20)
        for i, h in enumerate(headers):
            pdf.cell(col_w[i], 6.5, h, border=1, fill=True, align="C")
        pdf.ln()
        pdf.set_font("Body", "", 8)

    header_row()
    for row in rows:
        line_h = 4.5
        max_lines = 1
        for i, cell in enumerate(row):
            n = len(pdf.multi_cell(col_w[i], line_h, cell or " ", dry_run=True, output="LINES"))
            max_lines = max(max_lines, max(1, n))
        h = line_h * max_lines + 1.5
        if pdf.get_y() + h > pdf.h - 16:
            pdf.add_page()
            header_row()
        x0 = pdf.l_margin
        y0 = pdf.get_y()
        for i, cell in enumerate(row):
            pdf.set_xy(x0 + sum(col_w[:i]), y0)
            pdf.multi_cell(col_w[i], line_h, cell or " ", border=0)
        for i in range(len(headers)):
            pdf.rect(x0 + sum(col_w[:i]), y0, col_w[i], h)
        pdf.set_xy(pdf.l_margin, y0 + h)
    pdf.ln(2)


def verdict_cell(s: str) -> str:
    return s


def build():
    pdf = Doc(orientation="P", unit="mm", format="A4")
    pdf.set_auto_page_break(auto=True, margin=14)
    pdf.add_font("Body", "", str(FONT))
    pdf.add_font("BodyB", "", str(FONT_B))
    pdf.set_margins(14, 14, 14)

    # Cover
    pdf.add_page()
    pdf.set_y(36)
    pdf.set_font("BodyB", "", 18)
    pdf.cell(0, 10, "초기 21장 설계 vs 현행 AuraCom/AURIC", align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(2)
    pdf.set_font("Body", "", 12)
    pdf.cell(0, 7, "항목별 대조표", align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(10)
    pdf.set_font("Body", "", 10)
    for line in [
        f"문서 버전: {VERSION}",
        f"작성일: {DATE}",
        "대상 A: 순서정의.pdf (초기 21장, AuraCom 제작 시 설계)",
        "대상 B: 출하·현행 AuraCom (실측·DB·프로토콜)",
        "대상 C: AURIC / AuraComNext (현행 AuraCom 호환 재현)",
    ]:
        pdf.set_x(pdf.l_margin)
        pdf.cell(0, 6, line, align="C", new_x="LMARGIN", new_y="NEXT")

    pdf.ln(12)
    pdf.set_font("BodyB", "", 11)
    pdf.cell(0, 7, "한 줄 결론", align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(2)
    pdf.set_font("Body", "", 10)
    p(
        pdf,
        "21장은 AuraCom을 만들 때 쓴 초기 설계입니다. "
        "하드웨어·측정 골격은 현행과 같거나 매우 가깝고, "
        "색상·영역·에너지 등 소프트웨어 알고리즘은 출하 AuraCom과 다릅니다. "
        "AURIC는 21장이 아니라 현행 AuraCom을 기준으로 맞췄습니다.",
    )

    pdf.ln(4)
    h2(pdf, "판정 기호")
    table(
        pdf,
        ["기호", "의미"],
        [
            ["일치", "내용이 실질적으로 동일"],
            ["부분", "골격은 같으나 세부·표현이 다름"],
            ["상이", "알고리즘·수치가 다름"],
            ["해당없음", "한쪽에는 없거나 비교 대상이 아님"],
        ],
        [30, 148],
    )

    # Relation
    pdf.add_page()
    h1(pdf, "1. 관계 요약")
    table(
        pdf,
        ["비교", "관계", "실무 의미"],
        [
            [
                "21장 <-> 출하 AuraCom",
                "부분 상이",
                "회로·JIG·PCB는 참고 가능. 색·에너지 공식은 최종 스펙으로 쓰지 말 것",
            ],
            [
                "21장 <-> AURIC",
                "상이 (SW)",
                "AURIC는 초기 설계서 구현이 아님",
            ],
            [
                "출하 AuraCom <-> AURIC",
                "호환 목표",
                "프로토콜·ADATA·COLOR·Balance를 현행에 맞춤",
            ],
            [
                "하드웨어 업체 문서",
                "현행 기준",
                "역추정 프로토콜·검수툴 = 출하 호환용 (21장 색상표 아님)",
            ],
        ],
        [42, 28, 108],
    )

    note(
        pdf,
        "흐름: 초기 21장(설계) -> 구현·출하 중 SW 변경 -> 현행 AuraCom -> AURIC 재현 / 업체 문서",
    )

    # Hardware
    h1(pdf, "2. 하드웨어·측정 경로")
    table(
        pdf,
        ["항목", "초기 21장", "현행 AuraCom", "AURIC", "판정"],
        [
            [
                "MCU",
                "89C52, 11.0592 MHz",
                "동계열 (실물 보드)",
                "동일 보드/호환",
                "일치",
            ],
            [
                "ADC",
                "ADC0809, IN0~IN4",
                "5채널 측정",
                "5채널 ADATA",
                "일치",
            ],
            [
                "통신",
                "MAX232, RS-232, DB9",
                "9600 8N1, Rff, AURA v1.0>>",
                "동일 프로토콜",
                "부분",
            ],
            [
                "전원",
                "9V -> 7805 -> 5V",
                "동일",
                "현행 동일 / 신규는 5V USB 목표",
                "부분",
            ],
            [
                "전극",
                "양손, CON5/CON6, SUS304",
                "동일",
                "동일",
                "일치",
            ],
            [
                "샘플 구조",
                "100세트 평균->5숫자 (메모)",
                "10샘플 x 5채널 = 50B ADATA",
                "동일 (50B)",
                "부분",
            ],
            [
                "Test JIG / PCB",
                "연결도·측정값·Rev.02",
                "제조/검수 계열",
                "문서·치수 참고",
                "일치",
            ],
        ],
        [28, 42, 40, 38, 18],
    )
    note(pdf, "통신 세부(Rff, 10줄 hex, 체크섬)는 21장보다 실측·캡처로 확정. 하드웨어 골격은 21장과 맞음.")

    # Software color
    h1(pdf, "3. 색상·오라 표시")
    table(
        pdf,
        ["항목", "초기 21장", "현행 AuraCom / AURIC", "판정"],
        [
            [
                "색상 기준값",
                "256값 표: 166이상 탁붉, 141~165 붉, ... 6~15 흰 / 타입코드 A1>=190 등",
                "ADATA 50B 평균 -> COLOR 1~7 (예: <42 Red, <52.7 Orange, ... Violet)",
                "상이",
            ],
            [
                "영역 로직",
                "영역1~6, 5'. In1>175 폭축소, In5 조건, 영역6 가중평균식",
                "영역별 In1~In5 규칙 없음. 색별 이미지 뱅크 + ADATA 강도",
                "상이",
            ],
            [
                "표시 방식",
                "비트맵 영역(655x509) 매핑 설계",
                "JPEG/뱅크 렌더 (AuraComAuraRenderer)",
                "상이",
            ],
            [
                "0~100 매핑",
                "(초기 문서에 별도 6색 경계 없음)",
                "AuraComColorMapping: 16/31/46/89/97 등 (UI/DB용)",
                "해당없음",
            ],
        ],
        [28, 62, 70, 18],
    )
    note(
        pdf,
        "코드에서 21장의 175, 166, 1.204xIn2 등 값은 확인되지 않음. "
        "현행 색은 VirtualStore/실측 DB 클러스터로 교정.",
    )

    # Energy
    pdf.add_page()
    h1(pdf, "4. 에너지·Balance")
    table(
        pdf,
        ["항목", "초기 21장", "현행 AuraCom / AURIC", "판정"],
        [
            [
                "P / S / M",
                "구간별 선형식, M=20-(P+S)",
                "해당 공식 미사용",
                "상이",
            ],
            [
                "활력도·안정도",
                "x 구간별 수식 (0~10, 10~165, >=165)",
                "해당 공식 미사용",
                "상이",
            ],
            [
                "Balance A~E",
                "(초기 문서에 동일 식 없음)",
                "채널 평균 조합 (A=c0, B=(c2+c4)/2, ...)",
                "해당없음",
            ],
            [
                "Energy Ave",
                "(초기 P/S/M 그래프)",
                "ADATA 합/평균 기반 (EnergyLevelAve 등)",
                "상이",
            ],
        ],
        [32, 58, 70, 18],
    )

    # Docs / vendor
    h1(pdf, "5. 문서·역추정·업체 전달물")
    table(
        pdf,
        ["산출물", "근거", "21장과의 관계", "권장 사용"],
        [
            [
                "순서정의.pdf (21장)",
                "제작 시 설계·회로·JIG·PCB",
                "원본",
                "역사·회로·치수·제조 참고",
            ],
            [
                "초기설계 문서 정리본",
                "21장 텍스트화 + 문서용 회로도",
                "21장 정리",
                "읽기용. 최종 SW 스펙 아님",
            ],
            [
                "하드웨어 개발요청서",
                "실물·시리얼·ADATA 실측",
                "HW는 가깝고 색은 현행",
                "센서 재개발·검수",
            ],
            [
                "AuraSensorTestTool",
                "현행 프로토콜·COLOR",
                "21장 색상표와 다름",
                "업체 합격 기준",
            ],
            [
                "AURIC (AuraComNext)",
                "출하 AuraCom 호환",
                "21장 SW와 상이",
                "제품·측정 UI",
            ],
        ],
        [40, 42, 40, 46],
    )

    # Practical
    h1(pdf, "6. 실무 가이드")
    bullet(
        pdf,
        [
            "하드웨어 업체: 개발요청서 + TestTool 기준 유지 (현행 호환).",
            "색·오라·에너지가 21장과 같은지 물을 때: 출하 AuraCom/AURIC 기준으로 답할 것.",
            "21장을 최종 소프트웨어 스펙으로 쓰지 말 것 (오해 발생).",
            "회로·전극·PCB·JIG는 21장 + 실물 보드를 함께 보면 됨.",
            "신규 5V USB 보드는 전기만 현대화하고, Rff/ADATA/COLOR는 현행 유지.",
        ],
    )

    h1(pdf, "7. 부록 — 빠른 체크리스트")
    table(
        pdf,
        ["질문", "답"],
        [
            ["21장은 오라컴 만들 때 쓴 문서인가?", "예 (초기 설계)"],
            ["그럼 출하 오라컴과 100% 같은가?", "아니오. HW는 가깝고 SW(색·영역·에너지)는 다름"],
            ["AURIC는 21장대로 만들었나?", "아니오. 현행 AuraCom 기준으로 맞춤"],
            ["업체에 넘긴 문서가 틀렸나?", "아니오. 현행 호환용으로 맞음 (21장 색상표와는 다름)"],
            ["21장은 버릴 문인가?", "아니오. 회로·제조·역사 참고로 보관"],
        ],
        [70, 108],
    )

    note(
        pdf,
        "본 대조표는 스캔 21장 해독 + AuraComNext 소스(AuraComColorFromAData, BalanceFromAData, "
        "AuraRenderer, SensorProtocol) 및 하드웨어 개발요청서 내용을 기준으로 작성했습니다.",
    )

    pdf.output(str(OUT))
    print(f"Saved: {OUT}")


if __name__ == "__main__":
    build()
