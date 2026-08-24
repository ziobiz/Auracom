# -*- coding: utf-8 -*-
"""One-page electrode -> channel -> connector mapping sheet."""
from pathlib import Path
from fpdf import FPDF
from PIL import Image

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "AURIC_전극-채널-커넥터_매핑표_v1.0.pdf"
FONT = Path(r"C:\Windows\Fonts\malgun.ttf")
FONT_B = Path(r"C:\Windows\Fonts\malgunbd.ttf")
FIG = ROOT / "design_figs" / "fig_photo_top_annotated.png"


class Doc(FPDF):
    def header(self):
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 6, "AURIC 전극-채널-커넥터 매핑표", align="R", new_x="LMARGIN", new_y="NEXT")
        self.ln(1)

    def footer(self):
        self.set_y(-10)
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 6, str(self.page_no()), align="C")


def main():
    pdf = Doc(orientation="L", unit="mm", format="A4")
    pdf.set_auto_page_break(auto=True, margin=12)
    pdf.add_font("Body", "", str(FONT))
    pdf.add_font("BodyB", "", str(FONT_B))
    pdf.set_margins(12, 12, 12)
    pdf.add_page()

    pdf.set_font("BodyB", "", 18)
    pdf.set_text_color(20, 40, 80)
    pdf.cell(0, 10, "AURIC 전극 1~12 -> 채널 IN0~IN4 -> CON5/CON6 핀 매핑표 v1.0", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(1)
    pdf.set_font("Body", "", 9)
    pdf.set_text_color(70, 70, 70)
    pdf.multi_cell(
        0,
        5,
        "초기 설계 + 실물 사진 기준 문서용 정리본. 제작 전에는 반드시 실물 배선으로 재확인할 것.",
    )

    # Left: numbered top photo
    if FIG.exists():
        with Image.open(FIG) as im:
            iw, ih = im.size
        w = 118
        h = w * ih / iw
        pdf.image(str(FIG), x=12, y=32, w=w, h=h)
        pdf.set_xy(12, 32 + h + 2)
        pdf.set_font("Body", "", 8)
        pdf.set_text_color(90, 90, 90)
        pdf.multi_cell(118, 4.5, "실제 상판 사진 위에 초기 설계 전극 번호 1~12를 표시한 참조도", align="C")

    # Right: mapping tables
    x0 = 138
    pdf.set_xy(x0, 34)
    pdf.set_font("BodyB", "", 11)
    pdf.set_text_color(20, 20, 20)
    pdf.cell(0, 7, "1. 전극별 매핑", new_x="LMARGIN", new_y="NEXT")

    headers = ["전극", "손판", "주요 역할", "채널", "ADC", "커넥터 핀"]
    widths = [16, 30, 46, 26, 24, 34]
    rows = [
        ["1", "LEFT", "Vcc 그룹", "-", "-", "CON6 Pin5"],
        ["2", "LEFT", "Vcc 그룹", "-", "-", "CON6 Pin5"],
        ["3", "LEFT", "Vcc 그룹", "-", "-", "CON6 Pin5"],
        ["4", "LEFT", "측정", "IN0", "AD_IN0", "CON6 Pin3"],
        ["5", "LEFT", "4와 동일 그룹", "IN0 그룹", "AD_IN0 그룹", "CON6 Pin3"],
        ["6", "LEFT", "측정", "IN1", "AD_IN1", "CON6 Pin4"],
        ["7", "LEFT", "측정", "IN4", "AD_IN4", "CON6 Pin2"],
        ["8", "LEFT", "측정", "IN4", "AD_IN4", "CON6 Pin2"],
        ["9", "LEFT", "측정", "IN3", "AD_IN3", "CON6 Pin1"],
        ["10", "RIGHT", "측정", "IN2", "AD_IN2", "CON5 Pin5"],
        ["11", "RIGHT", "측정", "IN2", "AD_IN2", "CON5 Pin5"],
        ["12", "RIGHT", "측정", "IN2", "AD_IN2", "CON5 Pin5"],
    ]

    pdf.set_x(x0)
    pdf.set_font("BodyB", "", 8.5)
    pdf.set_fill_color(230, 240, 250)
    for i, htxt in enumerate(headers):
        pdf.cell(widths[i], 6.5, htxt, border=1, fill=True, align="C")
    pdf.ln()
    pdf.set_font("Body", "", 8.2)
    for row in rows:
        pdf.set_x(x0)
        for i, cell in enumerate(row):
            pdf.cell(widths[i], 6, cell, border=1)
        pdf.ln()

    pdf.ln(2)
    pdf.set_x(x0)
    pdf.set_font("BodyB", "", 11)
    pdf.cell(0, 7, "2. 채널 요약", new_x="LMARGIN", new_y="NEXT")

    headers2 = ["채널", "전극", "의미", "비고"]
    widths2 = [22, 35, 60, 59]
    rows2 = [
        ["IN0", "4, 5", "왼손 측정 그룹 1", "프로토콜 ch0"],
        ["IN1", "6", "왼손 측정 그룹 2", "프로토콜 ch1"],
        ["IN2", "10, 11, 12", "오른손 상단 측정 그룹", "프로토콜 ch2"],
        ["IN3", "9", "왼손 측정 그룹 3", "프로토콜 ch3"],
        ["IN4", "7, 8", "왼손 측정 그룹 4", "프로토콜 ch4"],
        ["Vcc", "1, 2, 3", "전원 인입 그룹", "CON6 Pin5"],
    ]
    pdf.set_x(x0)
    pdf.set_font("BodyB", "", 8.5)
    for i, htxt in enumerate(headers2):
        pdf.cell(widths2[i], 6.5, htxt, border=1, fill=True, align="C")
    pdf.ln()
    pdf.set_font("Body", "", 8.2)
    for row in rows2:
        pdf.set_x(x0)
        for i, cell in enumerate(row):
            pdf.cell(widths2[i], 6.2, cell, border=1)
        pdf.ln()

    pdf.ln(2)
    pdf.set_x(x0)
    pdf.set_font("Body", "", 8.5)
    pdf.set_text_color(90, 90, 90)
    pdf.multi_cell(
        150,
        4.5,
        "주의 1: 전극 번호는 초기 설계 기준이며, 실물 샘플과 다르면 실물을 우선합니다.\n"
        "주의 2: 채널 순서(IN0~IN4)가 바뀌면 ADATA, COLOR, Balance 결과가 달라질 수 있습니다.\n"
        "주의 3: RIGHT 쪽은 10/11/12가 하나의 측정 그룹(IN2)로 동작하는 것으로 정리했습니다.",
    )

    pdf.output(str(OUT))
    print(f"Saved: {OUT}")


if __name__ == "__main__":
    main()
