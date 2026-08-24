# -*- coding: utf-8 -*-
"""문서용 회로도·치수도 이미지 생성 (제조용 Gerber 아님)."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent / "design_figs"
W, H = 1600, 1100
BG = (255, 255, 255)
INK = (25, 25, 25)
ACCENT = (40, 80, 140)
LIGHT = (240, 244, 250)
BOX = (230, 236, 245)
LINE = (60, 60, 60)


def font(size: int, bold: bool = False):
    path = Path(r"C:\Windows\Fonts\malgunbd.ttf" if bold else r"C:\Windows\Fonts\malgun.ttf")
    return ImageFont.truetype(str(path), size)


def new_img(w=W, h=H):
    img = Image.new("RGB", (w, h), BG)
    return img, ImageDraw.Draw(img)


def text(draw, xy, s, size=22, bold=False, fill=INK, anchor="lt"):
    draw.text(xy, s, font=font(size, bold), fill=fill, anchor=anchor)


def box(draw, xy, wh, label, sub=None, fill=BOX):
    x, y = xy
    w, h = wh
    draw.rounded_rectangle([x, y, x + w, y + h], radius=10, outline=INK, width=2, fill=fill)
    text(draw, (x + w // 2, y + h // 2 - (10 if sub else 0)), label, 20, True, anchor="mm")
    if sub:
        text(draw, (x + w // 2, y + h // 2 + 16), sub, 15, False, fill=(70, 70, 70), anchor="mm")


def arrow(draw, a, b):
    draw.line([a, b], fill=LINE, width=2)
    # simple arrow head at b
    bx, by = b
    ax, ay = a
    import math
    ang = math.atan2(by - ay, bx - ax)
    s = 10
    p1 = (bx - s * math.cos(ang - 0.4), by - s * math.sin(ang - 0.4))
    p2 = (bx - s * math.cos(ang + 0.4), by - s * math.sin(ang + 0.4))
    draw.polygon([b, p1, p2], fill=LINE)


def save(img, name):
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / name
    img.save(path, "PNG", optimize=True)
    print("saved", path.name)
    return path


def fig_system_block():
    img, d = new_img(1600, 900)
    text(d, (40, 30), "그림 A. AuraCom 시스템 블록도 (문서용)", 28, True)
    text(d, (40, 70), "원본 AURACOM 1-2 (2000) 구성을 문서용으로 재작성", 18, False, (80, 80, 80))

    box(d, (60, 180), (220, 120), "LEFT HAND", "전극 1~9 / CON6")
    box(d, (60, 360), (220, 120), "RIGHT HAND", "전극 10~12 / CON5")
    box(d, (380, 240), (260, 180), "Analog Front-End", "IN0~IN4 / PN2907+LC")
    box(d, (740, 180), (260, 120), "ADC0809", "8bit / IN0~IN4")
    box(d, (740, 360), (260, 120), "89C52 MCU", "11.0592 MHz")
    box(d, (1100, 180), (220, 100), "62256 RAM", "32KB")
    box(d, (1100, 320), (220, 100), "MAX232", "RS-232")
    box(d, (1100, 460), (220, 100), "PC / AuraJig", "DB9 / CON3")
    box(d, (380, 520), (260, 100), "전원", "9V → 7805 → 5V")
    box(d, (740, 520), (260, 100), "LED", "POWER / TX / RX")

    arrow(d, (280, 240), (380, 300))
    arrow(d, (280, 420), (380, 340))
    arrow(d, (640, 330), (740, 240))
    arrow(d, (870, 300), (870, 360))
    arrow(d, (1000, 240), (1100, 230))
    arrow(d, (1000, 420), (1100, 370))
    arrow(d, (1210, 420), (1210, 460))
    arrow(d, (510, 520), (510, 420))
    arrow(d, (740, 570), (640, 570))

    text(d, (40, 820), "※ 문서용 블록도입니다. 실제 배선의 세부 핀번호는 전극·커넥터 표를 참고하십시오.", 16, False, (90, 90, 90))
    return save(img, "fig_a_system_block.png")


def fig_analog_channel():
    img, d = new_img(1600, 1000)
    text(d, (40, 30), "그림 B. 아날로그 입력단 1채널 (문서용 회로도)", 28, True)
    text(d, (40, 70), "5채널(IN0~IN4) 동일 구조 · 부품: PN2907 / 1N4148 / 47uH LC 등", 18, False, (80, 80, 80))

    # electrode
    box(d, (60, 400), (160, 90), "전극", "Hand Pad")
    # series R
    d.rectangle([280, 420, 360, 470], outline=INK, width=2)
    text(d, (320, 445), "R", 20, True, anchor="mm")
    # transistor
    d.ellipse([480, 380, 600, 500], outline=INK, width=2)
    text(d, (540, 430), "Q", 18, True, anchor="mm")
    text(d, (540, 455), "PN2907", 14, False, anchor="mm")
    # diode
    d.polygon([(660, 430), (720, 460), (660, 490)], outline=INK)
    d.line([(720, 430), (720, 490)], fill=INK, width=2)
    text(d, (690, 520), "1N4148", 16, False, anchor="mm")
    # LC
    box(d, (800, 400), (180, 90), "LC Filter", "47uH + C")
    # ADC
    box(d, (1100, 390), (200, 110), "ADC INx", "ADC0809")

    # VCC / GND
    box(d, (460, 200), (160, 70), "VCC(A)", "Analog 5V")
    box(d, (460, 620), (160, 70), "GND(A)", "Analog GND")

    arrow(d, (220, 445), (280, 445))
    arrow(d, (360, 445), (480, 440))
    arrow(d, (600, 440), (660, 460))
    arrow(d, (720, 460), (800, 445))
    arrow(d, (980, 445), (1100, 445))
    arrow(d, (540, 270), (540, 380))
    arrow(d, (540, 500), (540, 620))

    # notes
    d.rounded_rectangle([60, 740, 1540, 940], radius=8, outline=ACCENT, width=2, fill=LIGHT)
    text(d, (80, 760), "정리", 20, True, ACCENT)
    lines = [
        "• 왼손 전극 → CON6(LEFT), 오른손 전극 → CON5(RIGHT)",
        "• 채널 출력은 ADC0809의 IN0~IN4로 입력",
        "• Analog VCC / Digital VCC, Analog GND / Digital GND 분리 (원본 회로 참고 사항)",
        "• VR(분압) 설계값 예: 150k / 182 / 285k / 464k / 125k (입력단 문서)",
        "• 전극 재질: SUS304",
    ]
    y = 795
    for ln in lines:
        text(d, (80, y), ln, 17)
        y += 28
    return save(img, "fig_b_analog_channel.png")


def fig_digital_main():
    img, d = new_img(1600, 1050)
    text(d, (40, 30), "그림 C. 디지털 메인 보드 구성 (문서용)", 28, True)
    text(d, (40, 70), "AURACOM 1-2 · 2000-07-10 · 89C52 기반", 18, False, (80, 80, 80))

    # power chain
    text(d, (40, 130), "전원", 22, True, ACCENT)
    box(d, (40, 170), (160, 80), "DC 9V", "JACK")
    box(d, (240, 170), (140, 80), "D1", "1N4004")
    box(d, (420, 170), (160, 80), "IC1 7805", "+5V VCC")
    arrow(d, (200, 210), (240, 210))
    arrow(d, (380, 210), (420, 210))

    # mcu cluster
    text(d, (40, 300), "제어부", 22, True, ACCENT)
    box(d, (40, 340), (280, 160), "IC2 89C52", "11.0592 MHz / Reset RC")
    box(d, (360, 340), (200, 100), "IC3 74HC573", "주소 래치")
    box(d, (360, 470), (200, 100), "IC4 62256", "SRAM 32KB")
    arrow(d, (320, 400), (360, 390))
    arrow(d, (320, 450), (360, 510))

    # adc
    text(d, (620, 300), "ADC", 22, True, ACCENT)
    box(d, (620, 340), (240, 140), "IC5 ADC0809", "IN0~IN4")
    box(d, (900, 340), (180, 90), "IC7 4MHz", "OSC")
    box(d, (900, 460), (180, 90), "IC8 74HC393", "→ 500kHz")
    arrow(d, (990, 430), (990, 460))
    arrow(d, (900, 505), (860, 430))
    arrow(d, (320, 420), (620, 400))

    # serial
    text(d, (1140, 300), "통신", 22, True, ACCENT)
    box(d, (1140, 340), (200, 100), "IC6 MAX232", "TTL↔RS-232")
    box(d, (1140, 480), (200, 90), "CON3 / DB9", "PC")
    arrow(d, (320, 380), (1140, 380))
    arrow(d, (1240, 440), (1240, 480))

    # leds
    box(d, (620, 560), (240, 90), "CON4 + LED", "POWER / TX / RX")
    arrow(d, (180, 500), (180, 605))
    arrow(d, (180, 605), (620, 605))

    # connectors note
    d.rounded_rectangle([40, 700, 1560, 980], radius=8, outline=INK, width=2, fill=LIGHT)
    text(d, (60, 720), "주요 커넥터·신호", 20, True)
    cols = [
        "CON1 / CON2 : 전원·확장",
        "CON3 : RS-232 (PC)",
        "CON4 : LED (Power/Tx/Rx)",
        "CON5 : RIGHT HAND (Molex 5핀)",
        "CON6 : LEFT HAND (Molex 5핀)",
        "TP0~TP5 : 테스트 포인트",
        "논리: 74HC00 / 74HC02 (디코드·ADC START 등)",
    ]
    y = 760
    for i, ln in enumerate(cols):
        text(d, (60 + (i % 2) * 740, y + (i // 2) * 36), f"• {ln}", 17)
    return save(img, "fig_c_digital_main.png")


def fig_hand_map():
    img, d = new_img(1600, 1000)
    text(d, (40, 30), "그림 D. 손전극·채널 매핑 (문서용)", 28, True)

    # LEFT
    text(d, (200, 100), "< LEFT > CON6", 24, True, ACCENT)
    # palm oval
    d.ellipse([120, 160, 420, 620], outline=INK, width=3)
    pads_l = [
        (220, 200, "1"), (270, 200, "2"), (320, 200, "3"),
        (180, 300, "4"), (240, 300, "5"), (300, 300, "6"),
        (200, 400, "7"), (280, 400, "8"),
        (240, 500, "9"),
    ]
    for x, y, lab in pads_l:
        d.ellipse([x, y, x + 50, y + 70], outline=INK, width=2, fill=(255, 250, 230))
        text(d, (x + 25, y + 35), lab, 18, True, anchor="mm")

    text(d, (120, 660), "Vcc 인입: ①②③ (전원)", 18)
    text(d, (120, 700), "IN0←4 / IN1←6 / IN3←9 / IN4←7·8", 18)
    text(d, (120, 740), "전극 1·2·3 → CON6 Pin5", 17, False, (70, 70, 70))
    text(d, (120, 770), "4·5→Pin3 / 6→Pin4 / 7·8→Pin2 / 9→Pin1", 17, False, (70, 70, 70))

    # RIGHT
    text(d, (1000, 100), "< RIGHT > CON5", 24, True, ACCENT)
    d.ellipse([920, 160, 1220, 620], outline=INK, width=3)
    pads_r = [
        (1000, 220, "10"), (1060, 220, "11"), (1120, 220, "12"),
    ]
    for x, y, lab in pads_r:
        d.ellipse([x, y, x + 55, y + 90], outline=INK, width=2, fill=(230, 245, 255))
        text(d, (x + 27, y + 45), lab, 18, True, anchor="mm")
    text(d, (920, 660), "IN2 ← 상단 전극 그룹", 18)
    text(d, (920, 700), "전극 10·11·12 → CON5 Pin5", 17, False, (70, 70, 70))

    # center legend
    d.rounded_rectangle([520, 300, 850, 560], radius=8, outline=ACCENT, width=2, fill=LIGHT)
    text(d, (685, 330), "채널 요약", 20, True, ACCENT, anchor="mm")
    legend = ["IN0 / AD_IN0", "IN1 / AD_IN1", "IN2 / AD_IN2", "IN3 / AD_IN3", "IN4 / AD_IN4"]
    y = 370
    for ln in legend:
        text(d, (540, y), f"• {ln}", 18)
        y += 32

    text(d, (40, 900), "※ Test JIG 연결도·완제품 테스트 Fail 시 배선표와 함께 사용하십시오.", 16, False, (90, 90, 90))
    return save(img, "fig_d_hand_map.png")


def fig_jig_divider():
    img, d = new_img(1600, 950)
    text(d, (40, 30), "그림 E. Test JIG 분압·목표 AD값 (문서용)", 28, True)
    text(d, (40, 70), "Vcc=5V 가정 · Set Test JIG <측정값> Rev.01 정리", 18, False, (80, 80, 80))

    rows = [
        ("AD_IN2", "판1", "Heq 85.22k + 285k", "3.849V", "197", "C5~C6"),
        ("AD_IN1", "판3", "R6 200k + 182k", "2.382V", "122", "79~7A"),
        ("AD_IN0", "판2", "Heq 114.89k + 150k", "2.831V", "145", "90~91"),
        ("AD_IN4", "판2", "Heq 114.89k + 125k", "2.605V", "133", "85~86"),
        ("AD_IN3", "판3", "R9 330k + 464k", "2.921V", "150", "95~96"),
    ]

    # simple divider sketch
    box(d, (60, 160), (140, 70), "Vcc", "5V")
    d.rectangle([260, 170, 340, 220], outline=INK, width=2)
    text(d, (300, 195), "Rhi", 18, True, anchor="mm")
    d.rectangle([260, 280, 340, 330], outline=INK, width=2)
    text(d, (300, 305), "Rlo", 18, True, anchor="mm")
    box(d, (420, 220), (160, 70), "AD_INx", "ADC")
    box(d, (60, 360), (140, 60), "GND", "")
    arrow(d, (200, 195), (260, 195))
    arrow(d, (340, 195), (340, 280))
    arrow(d, (340, 250), (420, 255))
    arrow(d, (300, 330), (300, 360))
    arrow(d, (130, 360), (130, 230))

    # table header
    headers = ["AD입력", "센서판", "분압", "전압", "십진", "16진"]
    xs = [620, 780, 900, 1180, 1300, 1420]
    y0 = 160
    for i, h in enumerate(headers):
        text(d, (xs[i], y0), h, 18, True, ACCENT)
    d.line([(600, 195), (1540, 195)], fill=LINE, width=1)
    y = 220
    for r in rows:
        for i, cell in enumerate(r):
            text(d, (xs[i], y), cell, 17)
        y += 45

    text(d, (40, 860), "※ 제조용 공차가 아닌 초기 목표값입니다. Fail 시 전극-CON 배선을 우선 점검하십시오.", 16, False, (90, 90, 90))
    return save(img, "fig_e_jig_ad.png")


def fig_pcb_dims():
    img, d = new_img(1600, 1000)
    text(d, (40, 30), "그림 F. PCB 외형·장착홀 치수도 (Rev.02)", 28, True)
    text(d, (40, 70), "문서용 치수도 · 제조용 Gerber 복원 아님", 18, False, (80, 80, 80))

    # scale: 180mm -> 1080px, 101mm -> 606px
    ox, oy = 200, 200
    sx, sy = 6.0, 6.0  # px per mm
    bw, bh = 180 * sx, 101 * sy
    d.rectangle([ox, oy, ox + bw, oy + bh], outline=INK, width=3)

    # mounting holes B1-B4
    holes = [
        (39.5, 5, "B1"),
        (39.5, 101 - 5, "B2"),
        (180 - 15, 5, "B3"),
        (180 - 15, 101 - 5, "B4"),
    ]
    for mx, my, lab in holes:
        cx, cy = ox + mx * sx, oy + my * sy
        d.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], outline=ACCENT, width=3)
        text(d, (cx, cy - 22), lab, 16, True, ACCENT, anchor="mm")

    # overall dims
    # width arrow
    d.line([(ox, oy - 40), (ox + bw, oy - 40)], fill=LINE, width=2)
    d.line([(ox, oy - 50), (ox, oy - 30)], fill=LINE, width=2)
    d.line([(ox + bw, oy - 50), (ox + bw, oy - 30)], fill=LINE, width=2)
    text(d, (ox + bw / 2, oy - 55), "180 mm", 20, True, anchor="mm")

    # height
    d.line([(ox - 50, oy), (ox - 50, oy + bh)], fill=LINE, width=2)
    d.line([(ox - 60, oy), (ox - 40, oy)], fill=LINE, width=2)
    d.line([(ox - 60, oy + bh), (ox - 40, oy + bh)], fill=LINE, width=2)
    text(d, (ox - 90, oy + bh / 2), "101 mm", 20, True, anchor="mm")

    # left hole x dim
    d.line([(ox, oy + bh + 40), (ox + 39.5 * sx, oy + bh + 40)], fill=ACCENT, width=2)
    text(d, (ox + 39.5 * sx / 2, oy + bh + 60), "39.5 mm", 16, False, ACCENT, anchor="mm")

    # right hole
    d.line([(ox + bw - 15 * sx, oy + bh + 40), (ox + bw, oy + bh + 40)], fill=ACCENT, width=2)
    text(d, (ox + bw - 7 * sx, oy + bh + 60), "15 mm", 16, False, ACCENT, anchor="mm")

    # top margin
    d.line([(ox + bw + 30, oy), (ox + bw + 30, oy + 5 * sy)], fill=ACCENT, width=2)
    text(d, (ox + bw + 70, oy + 8), "상·하", 15, False, ACCENT, anchor="mm")
    text(d, (ox + bw + 70, oy + 28), "각 5 mm", 15, False, ACCENT, anchor="mm")

    # 7805 heatsink hole note
    hx, hy = ox + 20 * sx, oy + 33 * sy
    d.ellipse([hx - 10, hy - 10, hx + 10, hy + 10], outline=(180, 60, 60), width=3)
    text(d, (hx + 20, hy - 10), "F홀(7805 히트싱크)", 15, False, (180, 60, 60))
    text(d, (hx + 20, hy + 12), "좌상단 X=20, Y=33 mm", 15, False, (180, 60, 60))

    # title on board
    text(d, (ox + bw / 2, oy + bh / 2), "AURACOM PCB Rev.02", 22, True, (100, 100, 100), anchor="mm")

    text(d, (40, 920), "※ 장착홀 4개(B1~B4). 드릴 코드·레이어 목록은 아래 Gerber 설명도를 참고하십시오.", 16, False, (90, 90, 90))
    return save(img, "fig_f_pcb_dims.png")


def fig_pcb_placement():
    img, d = new_img(1600, 1000)
    text(d, (40, 30), "그림 G. PCB 주요 부품·커넥터 배치 (문서용 개략도)", 28, True)
    text(d, (40, 70), "실크(a2_sil.gbr) 기준의 개략 배치 · 정확한 좌표는 원본 스캔 참고", 18, False, (80, 80, 80))

    ox, oy, bw, bh = 120, 140, 1360, 700
    d.rectangle([ox, oy, ox + bw, oy + bh], outline=INK, width=3)

    # approximate zones
    items = [
        (150, 180, 200, 90, "DC9V JACK", ""),
        (150, 300, 220, 100, "IC1 7805", "전원"),
        (420, 200, 280, 160, "IC2 89C52", "MCU"),
        (420, 400, 200, 90, "XTAL", "11.0592"),
        (700, 200, 200, 100, "IC3 74HC573", ""),
        (700, 340, 200, 100, "IC4 62256", "RAM"),
        (960, 200, 240, 140, "IC5 ADC0809", ""),
        (960, 380, 180, 90, "IC6 MAX232", ""),
        (1200, 200, 220, 90, "CON3 RS232", ""),
        (1200, 320, 220, 90, "CON5 RIGHT", ""),
        (1200, 440, 220, 90, "CON6 LEFT", ""),
        (150, 520, 260, 90, "CON4 LED", "PWR/TX/RX"),
        (480, 560, 400, 80, "TP0 ~ TP5", "테스트 포인트"),
        (960, 560, 280, 90, "Analog FE", "IN0~IN4"),
    ]
    for x, y, w, h, lab, sub in items:
        box(d, (x, y), (w, h), lab, sub or None, fill=(245, 248, 252))

    # mounting corners
    for cx, cy, lab in [(140, 160, "B1"), (140, 820, "B2"), (1460, 160, "B3"), (1460, 820, "B4")]:
        d.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], outline=ACCENT, width=3)
        text(d, (cx + 18, cy), lab, 14, True, ACCENT)

    text(d, (40, 900), "※ 이 배치는 문서 이해를 위한 개략도이며, 실제 제작 시에는 원본 Gerber/실물 보드를 우선합니다.", 16, False, (90, 90, 90))
    return save(img, "fig_g_pcb_place.png")


def fig_gerber_layers():
    img, d = new_img(1600, 1050)
    text(d, (40, 30), "그림 H. Gerber 레이어 설명도 (문서용)", 28, True)
    text(d, (40, 70), "원본 첨부 파일 목록을 레이어별로 설명 · 실제 .gbr 바이너리 복원 아님", 18, False, (80, 80, 80))

    layers = [
        ("a2_cmp.gbr", "Component", "부품면(동박/부품측) 레이어"),
        ("a2_sol.gbr", "Solder", "납땜면(솔더측) 레이어"),
        ("a2_msk.gbr", "Mask", "솔더마스크 레이어"),
        ("a2_sil.gbr", "Silk", "실크스크린 (부품명·Rev.02)"),
        ("a2_dril.gbr", "Drill", "드릴 맵 (A~I 코드)"),
        ("aura.gap", "Aperture", "어퍼처 리스트"),
    ]

    y = 130
    for fn, short, desc in layers:
        d.rounded_rectangle([60, y, 1540, y + 95], radius=8, outline=INK, width=2, fill=LIGHT)
        d.rounded_rectangle([80, y + 20, 320, y + 75], radius=6, outline=ACCENT, width=2, fill=(255, 255, 255))
        text(d, (200, y + 48), short, 20, True, ACCENT, anchor="mm")
        text(d, (360, y + 30), fn, 20, True)
        text(d, (360, y + 62), desc, 17, False, (70, 70, 70))
        y += 110

    text(d, (60, 840), "드릴 코드 요약", 20, True)
    text(d, (60, 880), "H 0.5φ · B 0.7φ · C 0.8φ · D 1.0φ · I 1.2φ · F 3.2φ · A/G/E 각홀", 17)
    text(d, (60, 920), "F홀(7805): 좌상단 기준 X=20mm, Y=33mm", 17)
    text(d, (60, 970), "※ 공장 출도용 Gerber가 필요하면 별도 PCB 재설계(KiCad 등)가 필요합니다.", 16, False, (150, 60, 60))
    return save(img, "fig_h_gerber_layers.png")


def main():
    paths = [
        fig_system_block(),
        fig_analog_channel(),
        fig_digital_main(),
        fig_hand_map(),
        fig_jig_divider(),
        fig_pcb_dims(),
        fig_pcb_placement(),
        fig_gerber_layers(),
    ]
    print(f"total {len(paths)} figures -> {OUT}")


if __name__ == "__main__":
    main()
