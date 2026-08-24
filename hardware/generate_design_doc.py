# -*- coding: utf-8 -*-
"""AuraCom 초기 설계 문서 - 원본(스캔) 내용을 깨끗하게 재작성한 정리본."""
from pathlib import Path
from fpdf import FPDF

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "AuraCom_초기설계_문서_정리본.pdf"
FONT = Path(r"C:\Windows\Fonts\malgun.ttf")
FONT_B = Path(r"C:\Windows\Fonts\malgunbd.ttf")
DATE = "2026-08-24"
VERSION = "1.1"
FIGS = ROOT / "design_figs"


class Doc(FPDF):
    def header(self):
        if self.page_no() == 1:
            return
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 6, "AuraCom 초기 설계 문서 (정리본)", align="R", new_x="LMARGIN", new_y="NEXT")
        self.ln(2)

    def footer(self):
        self.set_y(-12)
        self.set_font("Body", "", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 8, f"{self.page_no()}", align="C")


def h1(pdf: Doc, t: str):
    pdf.ln(4)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 14)
    pdf.set_text_color(20, 20, 20)
    pdf.multi_cell(0, 8, t)
    pdf.ln(2)


def h2(pdf: Doc, t: str):
    pdf.ln(2)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 11)
    pdf.set_text_color(30, 30, 30)
    pdf.multi_cell(0, 7, t)
    pdf.ln(1)


def p(pdf: Doc, t: str):
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 10)
    pdf.set_text_color(30, 30, 30)
    pdf.multi_cell(0, 6, t)
    pdf.ln(1)


def note(pdf: Doc, t: str):
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 9)
    pdf.set_text_color(80, 80, 80)
    pdf.multi_cell(0, 5.5, t)
    pdf.ln(1)


def bullet(pdf: Doc, items: list[str]):
    pdf.set_font("Body", "", 10)
    pdf.set_text_color(30, 30, 30)
    for it in items:
        pdf.set_x(pdf.l_margin)
        pdf.multi_cell(0, 6, f"- {it}")
    pdf.ln(1)


def table(pdf: Doc, headers: list[str], rows: list[list[str]], col_w: list[float] | None = None):
    if col_w is None:
        w = (pdf.w - pdf.l_margin - pdf.r_margin) / len(headers)
        col_w = [w] * len(headers)

    def header_row():
        pdf.set_x(pdf.l_margin)
        pdf.set_font("BodyB", "", 9)
        pdf.set_fill_color(235, 235, 235)
        pdf.set_text_color(20, 20, 20)
        for i, h in enumerate(headers):
            pdf.cell(col_w[i], 7, h, border=1, fill=True, align="C")
        pdf.ln()
        pdf.set_font("Body", "", 8.5)

    header_row()
    for row in rows:
        line_h = 5
        max_lines = 1
        for i, cell in enumerate(row):
            n = len(pdf.multi_cell(col_w[i], line_h, cell or " ", dry_run=True, output="LINES"))
            max_lines = max(max_lines, max(1, n))
        h = line_h * max_lines + 2
        if pdf.get_y() + h > pdf.h - 18:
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
    pdf.ln(3)


def fig(pdf: Doc, name: str, caption: str, max_h: float = 150):
    path = FIGS / name
    if not path.exists():
        note(pdf, f"(그림 없음: {name})")
        return
    pdf.set_x(pdf.l_margin)
    usable_w = pdf.w - pdf.l_margin - pdf.r_margin
    # keep aspect; limit height
    from PIL import Image as PILImage

    with PILImage.open(path) as im:
        iw, ih = im.size
    aspect = ih / iw
    w = usable_w
    h = w * aspect
    if h > max_h:
        h = max_h
        w = h / aspect
    if pdf.get_y() + h + 14 > pdf.h - 16:
        pdf.add_page()
    x = pdf.l_margin + (usable_w - w) / 2
    pdf.image(str(path), x=x, y=pdf.get_y(), w=w, h=h)
    pdf.set_y(pdf.get_y() + h + 2)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 8)
    pdf.set_text_color(90, 90, 90)
    pdf.multi_cell(0, 5, caption, align="C")
    pdf.ln(2)


def build():
    pdf = Doc(orientation="P", unit="mm", format="A4")
    pdf.set_auto_page_break(auto=True, margin=16)
    pdf.add_font("Body", "", str(FONT))
    pdf.add_font("BodyB", "", str(FONT_B))
    pdf.set_margins(16, 16, 16)

    # ---- Cover ----
    pdf.add_page()
    pdf.set_y(40)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 22)
    pdf.multi_cell(0, 12, "AuraCom 초기 설계 문서", align="C")
    pdf.ln(4)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 12)
    pdf.multi_cell(
        0,
        7,
        "원본 스캔본(순서정의.pdf)을 내용 기준으로\n깨끗하게 재작성한 정리본",
        align="C",
    )
    pdf.ln(12)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("Body", "", 11)
    for line in [
        f"문서 버전: {VERSION}",
        f"작성일: {DATE}",
        "원본: 초기 AuraCom 설계 메모·회로·테스트·PCB 사양",
        "범위: 문서 재작성 + 문서용 회로도·치수도 (제조용 Gerber 복원 제외)",
    ]:
        pdf.set_x(pdf.l_margin)
        pdf.cell(0, 7, line, align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(14)
    pdf.set_x(pdf.l_margin)
    pdf.set_font("BodyB", "", 12)
    pdf.cell(0, 7, "구성", align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(2)
    pdf.set_font("Body", "", 10)
    for line in [
        "1. 측정 원리",
        "2. 데이터·영역 매핑",
        "3. 5채널·색상·표시 규칙",
        "4. 그래프·에너지 공식",
        "5. 입력단·전극·Test JIG (+ 그림 D, E)",
        "6. 회로 구성·문서용 회로도 (그림 A~C)",
        "7. 제품 테스트 절차",
        "8. PCB·Gerber 설명·치수도 (그림 F~H)",
    ]:
        pdf.set_x(pdf.l_margin)
        pdf.cell(0, 6, line, align="C", new_x="LMARGIN", new_y="NEXT")
    pdf.ln(10)
    pdf.set_x(pdf.l_margin)
    note(
        pdf,
        "※ 본 문서는 2000년대 초 AuraCom 초기 설계 자료를 해독·정리한 것입니다. "
        "회로도·치수도는 문서 이해를 위한 재작성본이며, 공장 출도용 Gerber와는 다릅니다. "
        "손글씨·복사 품질로 불명확한 부분은 원본과 병행 확인을 권장합니다.",
    )

    # ---- 1 ----
    pdf.add_page()
    h1(pdf, "1. 오라센서 측정 원리")
    h2(pdf, "1-1. 피부 저항 개념")
    bullet(
        pdf,
        [
            "피부 겉(표면): 표면 저항이 높다.",
            "속피부: 표면 저항이 낮다.",
            "양손에 전극을 접촉하고 전압을 인가하여 채널별 전압을 읽는다.",
        ],
    )
    h2(pdf, "1-2. 데이터 취득")
    table(
        pdf,
        ["항목", "내용"],
        [
            ["입력 전압", "0 V ~ 5 V"],
            ["ADC 변환", "0 ~ 255 (8비트)"],
            ["샘플링", "초당 2개씩, 동시에 10개가 들어옴"],
            ["평균", "총 100개 세트를 받아 채널별 평균"],
            ["결과", "5개 숫자(채널)가 나오면 오라 표시"],
        ],
        [40, 140],
    )
    note(pdf, "원본 메모: 「어느 영역에 들어간 것은 하나로 본다」「공간상의 구조를 밝혀내야 한다.」")

    # ---- 2 ----
    h1(pdf, "2. 영역별 오라데이터 분포·매핑")
    p(
        pdf,
        "초기 설계에서는 655×509 해상도 비트맵 위에 영역별 숫자(0~9) 분포를 두고, "
        "알파벳 라벨(A~J)로 표시 영역을 구분했습니다.",
    )
    h2(pdf, "2-1. 영역 라벨 대응 (원본 범례 정리)")
    table(
        pdf,
        ["라벨", "영역", "값/비고"],
        [
            ["A", "영역 3,4,5,6,7", ""],
            ["E", "영역 3, 영역 4", "0, 1, 2"],
            ["D", "영역 4", "3, 4, 5"],
            ["C", "영역 4", "6, 7, 8"],
            ["G", "영역 3", "9"],
            ["G'", "영역 4", "9"],
            ["B", "영역 4", "중앙 원형"],
            ["I / I'", "측면 영역", ""],
            ["J", "영역 1", "0"],
            ["J'", "영역 2", "0"],
            ["F", "영역 5", "0, 1, 2"],
        ],
        [30, 55, 95],
    )
    note(pdf, "분포표 원본은 스캔 이미지로 별도 보관. 본 문서에는 범례·규칙만 정리.")

    # ---- 3 ----
    h1(pdf, "3. 5 CHANNEL - 색상·채널·표시 규칙")
    h2(pdf, "3-1. 오라타입별 색상과 수치 (타입 코드)")
    table(
        pdf,
        ["색상", "코드", "수치 범위"],
        [
            ["탁붉은색 (Dark Red)", "A1", "190 이상"],
            ["붉은색 (Red)", "B2", "190 ~ 170"],
            ["붉은+주황", "C3", "170 ~ 160"],
            ["주황색 (Orange)", "D4", "160 ~ 140"],
            ["노랑색 (Yellow)", "E5", "140 ~ 120"],
            ["노랑/녹색", "F6", "120 ~ 110"],
            ["녹색 (Green)", "G7", "110 ~ 80"],
            ["파랑/남색", "H8", "80 ~ 60"],
            ["남색/보라", "I", "60 ~ 40"],
            ["보라/흰색", "J", "40 ~ 0"],
        ],
        [55, 25, 100],
    )

    h2(pdf, "3-2. 오라 색상표 (출력전압 256값 기준)")
    note(pdf, "Vin=5V 일 때: 출력전압의 256값 = (256/5) × Vout")
    table(
        pdf,
        ["색상계열", "256값 범위"],
        [
            ["탁한 붉은색", "166 이상"],
            ["붉은색", "141 ~ 165"],
            ["주황색", "116 ~ 140"],
            ["노랑색", "91 ~ 115"],
            ["녹색", "71 ~ 90"],
            ["파랑색", "56 ~ 70"],
            ["남색", "41 ~ 55"],
            ["보라색", "16 ~ 40"],
            ["흰색", "6 ~ 15"],
        ],
        [60, 120],
    )

    h2(pdf, "3-3. 오라 영역과 입력 채널 매핑")
    p(pdf, "표시 영역은 머리·어깨 주변의 U자형 배치(영역 1~6, 5')로 구성됩니다.")
    table(
        pdf,
        ["오라영역", "입력채널", "색 표시 조건", "오라폭"],
        [
            ["영역 1", "In1 (Ln1)", "항상 색 표시 (색상표 참조)", "In1 > 175 이면 폭을 축소(원본: 1/4 또는 3/4)"],
            ["영역 2", "In2 (Ln2)", "항상 색 표시", "In2 > 175 이면 폭 축소"],
            ["영역 3", "In3 (Ln3)", "In5 > 175 이면 색 없음", "기본 폭"],
            ["영역 4", "In4 (Ln4)", "In5 > 175 이면 색 없음", "기본 폭"],
            ["영역 5", "In5 (Ln5)", "In5 > 165 또는 In5 < 25 이면 색 없음", "기본 폭"],
            ["영역 6", "In1,2,5", "평균식 조건 만족 시 표시 (아래 참고)", "기본 폭"],
            ["영역 5'", "In5", "색상표 기준 표시", "기본 폭"],
        ],
        [28, 28, 62, 62],
    )
    note(
        pdf,
        "영역 6 표시 조건(원본 정리): "
        "70 ≤ (In1 + 1.204×In2 + 1.064×In5) / 3 ≤ 165  "
        "(원본 분수는 165/137, 165/155 형태로 표기됨)",
    )
    h2(pdf, "3-4. 영역과 장기 대응 (설계 메모)")
    table(
        pdf,
        ["영역", "메모상 대응"],
        [
            ["1 / 2", "심장 (일부 메모: 간/위/담)"],
            ["3 / 4", "위, 장"],
            ["5 / 5'", "위 / 폐"],
            ["6", "1·2·5 합 / (메모: 전립선)"],
            ["전극 관련", "담, 위장, 영지손끝, 폐, 코, 피부 등"],
        ],
        [40, 140],
    )
    note(pdf, "장기 대응은 초기 설계 메모이며, 버전마다 표기가 다를 수 있습니다.")

    # ---- 4 ----
    pdf.add_page()
    h1(pdf, "4. 그래프·에너지 공식")
    h2(pdf, "4-1. Physical-Mind-Spiritual Graph")
    p(
        pdf,
        "X축은 256값(대략 0~180+), Y축은 에너지 레벨입니다. "
        "곡선 S(Spiritual), M(Mind), P(Physical)로 구간을 나눕니다.",
    )
    table(
        pdf,
        ["곡선", "대표 좌표 (x, y)"],
        [
            ["S", "(10,20) (40,17) (60,13) (70,7) (80,6) (90,6) (100,2)"],
            ["M", "x=80~90, y=7 수평 구간"],
            ["P", "(165,20) (130,17) (110,15) (100,13) (90,9) (80,6) (70,6) (60,2)"],
        ],
        [25, 155],
    )

    h2(pdf, "4-2. 구간별 P / S / M 표현식")
    note(pdf, "공통: M = 20 - (P + S)")
    table(
        pdf,
        ["구간 (x)", "S", "P"],
        [
            ["0 ≤ x ≤ 10", "S = 20", "P = 0"],
            ["10 ≤ x ≤ 20", "S = -x/10 + 21", "P = 0"],
            ["20 ≤ x ≤ 40", "S = -x/10 + 21", "P = x/20 - 1"],
            ["40 ≤ x ≤ 60", "S = -x/5 + 25", "P = x/20 - 1"],
            ["60 ≤ x ≤ 70", "S = -3x/5 + 49", "P = 2x/5 - 22"],
            ["70 ≤ x ≤ 90", "S = -x/20 + 10.5", "P = x/20 + 2.5"],
            ["90 ≤ x ≤ 100", "S = -2x/5 + 42", "P = 3x/5 - 47"],
            ["100 ≤ x ≤ 110", "S = -x/20 + 7", "P = x/5 - 7"],
            ["110 ≤ x ≤ 130", "S = -x/20 + 7", "P = x/10 + 4"],
            ["130 ≤ x ≤ 140", "S = -x/20 + 7", "P = 3x/35 + 205/35"],
            ["140 ≤ x ≤ 165", "S = 0", "P = 3x/35 + 205/35"],
            ["x ≥ 165", "S = 0", "P = 20"],
        ],
        [45, 55, 80],
    )

    h2(pdf, "4-3. 활력도·안정도")
    table(
        pdf,
        ["구간 (x)", "활력도", "안정도"],
        [
            ["0 ≤ x ≤ 10", "0", "20"],
            ["10 ≤ x ≤ 165", "(20/155)·x - 200/155", "-(20/155)·(x - 165)"],
            ["x ≥ 165", "(20/155)·x - 200/155", "0"],
        ],
        [40, 70, 70],
    )

    # ---- 5 ----
    pdf.add_page()
    h1(pdf, "5. 입력단·전극·Test JIG")
    h2(pdf, "5-1. 전극·재료")
    bullet(
        pdf,
        [
            "센서 전극 재질: 스테인리스 SUS304",
            "왼손·오른손 전극판에 다수 패드(원본: 왼손 1~9, 오른손 10~12 등)",
            "가변저항(VR) 설계값(입력단 문서): VR1=150kΩ, VR2=182Ω, VR3=285kΩ, VR4=464kΩ, VR5=125kΩ",
        ],
    )

    h2(pdf, "5-2. Test JIG 연결 요약")
    table(
        pdf,
        ["구분", "내용"],
        [
            ["①②③", "전원 인입단 (Vcc)"],
            ["IN0~IN4", "출력선 (5채널)"],
            ["굵은 선", "내부 연결"],
            ["왼손 예", "IN0←패드4, IN1←6, IN3←9, IN4←7·8 등"],
            ["오른손 예", "IN2 ← 상단 패드 그룹"],
            ["저항 예", "R4/R5/R7/R8=200k·270k, R6=200k, R9=330k, R10=220k, R11=27k, R12=330k 등"],
        ],
        [35, 145],
    )
    fig(pdf, "fig_d_hand_map.png", "그림 D. 손전극·채널 매핑 (문서용)")

    h2(pdf, "5-3. Set Test JIG 측정값 (목표 AD값)")
    p(pdf, "Vcc=5V 가정. JIG 저항분배로 채널별 기대 ADC(십진·헥스)를 정의.")
    table(
        pdf,
        ["AD입력", "센서판/분압 요약", "전압(약)", "십진(약)", "16진"],
        [
            ["AD_IN2", "판1, Heq85.22k + 285k", "3.849 V", "197", "C5~C6"],
            ["AD_IN1", "판3, R6=200k + 182k", "2.382 V", "122", "79~7A"],
            ["AD_IN0", "판2, Heq114.89k + 150k", "2.831 V", "145", "90~91"],
            ["AD_IN4", "판2, Heq114.89k + 125k", "2.605 V", "133", "85~86"],
            ["AD_IN3", "판3, R9=330k + 464k", "2.921 V", "150", "95~96"],
        ],
        [28, 62, 30, 28, 32],
    )
    fig(pdf, "fig_e_jig_ad.png", "그림 E. Test JIG 분압·목표 AD값 (문서용)", max_h=120)

    # ---- 6 ----
    pdf.add_page()
    h1(pdf, "6. 회로 구성·문서용 회로도")
    note(
        pdf,
        "아래 그림은 원본 스캔 회로도를 바탕으로 한 문서용 재작성본입니다. "
        "부품 핀·배선 세부는 원본 회로도와 다를 수 있으므로, 제작·수리 시 원본을 우선하십시오.",
    )
    h2(pdf, "6-1. 시스템 블록도")
    fig(pdf, "fig_a_system_block.png", "그림 A. AuraCom 시스템 블록도", max_h=130)

    h2(pdf, "6-2. 아날로그 입력단")
    bullet(
        pdf,
        [
            "5채널 입력단: PN2907(또는 2N2907), 1N4148, LC 필터(47 uH 등)",
            "Analog VCC / Digital VCC, Analog GND / Digital GND 구분",
            "손전극 커넥터: CON5(RIGHT), CON6(LEFT) - Molex 5핀",
            "원본 표기: 2000-07-12",
        ],
    )
    fig(pdf, "fig_b_analog_channel.png", "그림 B. 아날로그 입력단 1채널 (5채널 동일 구조)", max_h=135)

    h2(pdf, "6-3. 디지털 메인 보드")
    bullet(
        pdf,
        [
            "MCU: 89C52, 크리스탈 11.0592 MHz",
            "외부 RAM: 62256 (32KB), 주소 래치 74HC573",
            "ADC: ADC0809 (IN0~IN4), 클럭 약 500 kHz (4 MHz -> 74HC393 분주)",
            "시리얼: MAX232 + DB9 (RS-232)",
            "전원: DC 잭 -> 1N4004 -> 7805 -> +5V",
            "상태 LED: CON4 경유 (POWER / TX / RX)",
            "원본 표기: 2000-07-10",
        ],
    )
    fig(pdf, "fig_c_digital_main.png", "그림 C. 디지털 메인 보드 구성 (문서용)", max_h=140)

    # ---- 7 ----
    pdf.add_page()
    h1(pdf, "7. 제품 테스트 절차 (Set Test Flow)")
    h2(pdf, "7-1. Setting")
    bullet(
        pdf,
        [
            "제품 보드 DC 잭에 DC 9V 어댑터 연결",
            "PC ↔ AuraCom 보드 CON3 시리얼 케이블 연결",
            "손바닥 위치에 Test Jig를 정확히 올려둠",
            "PC에서 AuraJig 프로그램 실행",
        ],
    )
    h2(pdf, "7-2. Test Flow")
    table(
        pdf,
        ["단계", "항목", "확인 내용", "조치"],
        [
            ["1", "Power SW ON", "부팅 메시지 확인 (아래 예시)", "Setting·COM 포트 확인"],
            ["2", "Power ON/OFF 3회", "동일 메시지, LED 동작\nPOWER 상시 / TX·RX는 전원 ON 시", ""],
            ["3", "PWR Jack 재삽입", "동일 부팅 메시지", ""],
            ["4", "완제품 테스트 버튼", "약 3초 후 TX/RX LED가 약 5초간 교차 점멸", "CON4 연결 확인"],
            ["5", "결과 확인", "5개 Pass/Fail 모두 OK", "Fail 시 최대 3회 재시험\n전극·CON 배선 점검"],
        ],
        [16, 32, 72, 60],
    )
    h2(pdf, "7-3. 부팅 메시지 예시")
    note(
        pdf,
        "<<< AURACom version 1.0 BR system July/2000 >>>\n"
        "SP:000A ASN:0002 TP:0032 TSN:000A TM :0001\n"
        "AURA v1.0 >>",
    )
    h2(pdf, "7-4. Fail 시 전극-커넥터 참고")
    table(
        pdf,
        ["전극", "커넥터"],
        [
            ["10, 11, 12", "CON5 Pin 5"],
            ["6", "CON6 Pin 4"],
            ["4, 5", "CON6 Pin 3"],
            ["7, 8", "CON6 Pin 2"],
            ["9", "CON6 Pin 1"],
            ["1, 2, 3", "CON6 Pin 5"],
        ],
        [60, 120],
    )

    # ---- 8 ----
    pdf.add_page()
    h1(pdf, "8. PCB·Gerber 설명 및 치수도 (Rev. 02)")
    note(
        pdf,
        "이 장은 원본 Gerber 파일명·드릴·치수를 문서용으로 정리한 것입니다. "
        "제조 공장에 바로 넣을 수 있는 Gerber 바이너리 복원은 포함하지 않습니다.",
    )
    h2(pdf, "8-1. 첨부 Gerber 파일")
    table(
        pdf,
        ["파일", "설명"],
        [
            ["a2_cmp.gbr", "Component layer (부품면)"],
            ["a2_sol.gbr", "Soldering layer (납땜면)"],
            ["a2_msk.gbr", "Mask layer (솔더마스크)"],
            ["a2_sil.gbr", "Silk layer (실크스크린)"],
            ["a2_dril.gbr / a2-drill.gbr", "Drill (드릴 맵)"],
            ["aura.gap", "Aperture list"],
        ],
        [55, 125],
    )
    fig(pdf, "fig_h_gerber_layers.png", "그림 H. Gerber 레이어 설명도", max_h=145)

    h2(pdf, "8-2. Drill size")
    table(
        pdf,
        ["코드", "크기"],
        [
            ["H", "0.5 φ"],
            ["A", "4.1 × 1.0 각홀"],
            ["G", "3.5 × 0.7 각홀"],
            ["B", "0.7 φ"],
            ["C", "0.8 φ"],
            ["D", "1.0 φ"],
            ["I", "1.2 φ"],
            ["E", "1.5 × 1 각홀"],
            ["F", "3.2 φ"],
        ],
        [40, 140],
    )
    note(
        pdf,
        "F홀 중 IC1(7805) 히트싱크용 위치: 좌상단 기준 X=20 mm, Y=33 mm (원본 표기).",
    )

    h2(pdf, "8-3. PCB 크기·보스(장착홀) 치수도")
    table(
        pdf,
        ["항목", "값"],
        [
            ["외형", "180 mm (W) × 101 mm (H)"],
            ["왼쪽 장착홀", "좌측에서 39.5 mm, 상·하 가장자리에서 각 5 mm"],
            ["오른쪽 장착홀", "우측에서 15 mm, 상·하 가장자리에서 각 5 mm"],
            ["실크 표기", "AURACOM PCB Rev. 02"],
        ],
        [45, 135],
    )
    fig(pdf, "fig_f_pcb_dims.png", "그림 F. PCB 외형·장착홀 치수도", max_h=140)

    h2(pdf, "8-4. 주요 커넥터·실크 배치 개략도")
    bullet(
        pdf,
        [
            "JACK DC9V, CON3=RS232, CON4=Power/Tx/Rx LED",
            "CON5=RIGHT, CON6=LEFT",
            "TP0~TP5 테스트 포인트",
            "IC1~IC10, XTAL, B1~B4 장착홀",
        ],
    )
    fig(pdf, "fig_g_pcb_place.png", "그림 G. PCB 주요 부품·커넥터 배치 개략도", max_h=140)

    # ---- Appendix ----
    pdf.add_page()
    h1(pdf, "부록. 문서 범위와 원본 대응")
    table(
        pdf,
        ["정리본 장", "원본 주제"],
        [
            ["1", "오라센서 측정원리"],
            ["2", "영역별 오라데이터 분포 / 분포표"],
            ["3", "5 CHANNEL, 색상구분과 배치도"],
            ["4", "그래프 표시식, Energy·활력도·안정도"],
            ["5", "입력단·전극·Test JIG (+ 그림 D, E)"],
            ["6", "회로 구성·문서용 회로도 (그림 A~C)"],
            ["7", "Set Test Flow"],
            ["8", "PCB·Gerber 설명·치수도 (그림 F~H)"],
        ],
        [35, 145],
    )
    p(
        pdf,
        "원본 스캔 PDF(재배열본)와 함께 보관하면, 흐린 도면·손글씨는 원본으로, "
        "수치·절차·공식·문서용 회로도는 본 정리본으로 확인하기 쉽습니다.",
    )
    note(
        pdf,
        "작성 메모: 회로도·치수도는 문서용 재작성본입니다. "
        "공장 출도용 Gerber가 필요하면 별도 PCB 재설계가 필요합니다. "
        "원본의 불명확한 폭 축소 비율·장기 명칭 등은 원본 페이지를 우선합니다.",
    )

    pdf.output(str(OUT))
    print(f"Saved: {OUT}")


if __name__ == "__main__":
    build()
