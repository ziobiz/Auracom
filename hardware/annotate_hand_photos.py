# -*- coding: utf-8 -*-
"""Create annotated top/bottom AuraCom hand plate photos for vendor docs."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "design_figs"
ASSET_TOP = Path(r"C:\Users\ziobi\.cursor\projects\d-Delopment-AuraCom-4-0-1\assets\c__Users_ziobi_AppData_Roaming_Cursor_User_workspaceStorage_2299284ca95a3c6e67328ceefbe5b458_images_WhatsApp_Image_2026-08-11_at_1.43.37_PM-5100a877-8197-492d-83b1-22727d13fd27.jpg")
ASSET_BOTTOM = Path(r"C:\Users\ziobi\.cursor\projects\d-Delopment-AuraCom-4-0-1\assets\c__Users_ziobi_AppData_Roaming_Cursor_User_workspaceStorage_2299284ca95a3c6e67328ceefbe5b458_images_WhatsApp_Image_2026-08-11_at_1.43.39_PM__2_-5e6e4841-79b3-40e7-aa07-c14bcf0b0695.jpg")

BLUE = (40, 120, 220)
RED = (220, 70, 70)
GREEN = (20, 150, 110)
WHITE = (255, 255, 255)
BLACK = (20, 20, 20)
YELLOW = (255, 220, 70)


def font(size: int, bold: bool = False):
    path = Path(r"C:\Windows\Fonts\malgunbd.ttf" if bold else r"C:\Windows\Fonts\malgun.ttf")
    return ImageFont.truetype(str(path), size)


def callout(draw: ImageDraw.ImageDraw, box_xy, text_xy, label, color=BLUE):
    bx1, by1, bx2, by2 = box_xy
    tx, ty = text_xy
    draw.rounded_rectangle([bx1, by1, bx2, by2], radius=10, outline=color, width=5)
    draw.line([(bx2, (by1 + by2) // 2), (tx - 10, ty + 15)], fill=color, width=4)
    tw, th = draw.textbbox((0, 0), label, font=font(24, True))[2:]
    pad = 8
    draw.rounded_rectangle([tx, ty, tx + tw + pad * 2, ty + th + pad * 2], radius=10, fill=color, outline=color)
    draw.text((tx + pad, ty + pad), label, font=font(24, True), fill=WHITE)


def title_bar(img: Image.Image, title: str, sub: str):
    h = 120
    bar = Image.new("RGB", (img.width, h), WHITE)
    d = ImageDraw.Draw(bar)
    d.rectangle([0, 0, bar.width, h], fill=(245, 248, 252))
    d.text((30, 18), title, font=font(34, True), fill=BLACK)
    d.text((30, 66), sub, font=font(18), fill=(70, 70, 70))
    out = Image.new("RGB", (img.width, img.height + h), WHITE)
    out.paste(bar, (0, 0))
    out.paste(img, (0, h))
    return out


def badge(draw: ImageDraw.ImageDraw, center, label, fill=RED, r=20):
    x, y = center
    draw.ellipse([x - r, y - r, x + r, y + r], fill=fill, outline=WHITE, width=3)
    text = str(label)
    bb = draw.textbbox((0, 0), text, font=font(22, True))
    tw = bb[2] - bb[0]
    th = bb[3] - bb[1]
    draw.text((x - tw / 2, y - th / 2 - 2), text, font=font(22, True), fill=WHITE)


def annotate_top():
    img = Image.open(ASSET_TOP).convert("RGB")
    d = ImageDraw.Draw(img)
    # Major groups only, photo-based explanation not exact numbering
    callout(d, (95, 145, 460, 455), (35, 35), "LEFT HAND contact area", BLUE)
    callout(d, (620, 140, 905, 415), (680, 20), "RIGHT HAND contact area", GREEN)
    callout(d, (180, 395, 455, 575), (20, 600), "Palm pads / lower electrodes", RED)
    callout(d, (145, 170, 440, 355), (20, 520), "Finger / upper electrodes", YELLOW)
    callout(d, (835, 38, 965, 95), (760, 510), "Status LEDs\nPower / RX / TX", BLUE)
    callout(d, (510, 255, 585, 340), (380, 575), "Center isolated pad\n(photo reference)", GREEN)
    # Early-design electrode numbering placed on visible metal pads
    top_badges = {
        1: (155, 245), 2: (225, 150), 3: (302, 118),
        4: (372, 130), 5: (220, 222), 6: (455, 302),
        7: (225, 375), 8: (325, 372), 9: (258, 442),
        10: (694, 288), 11: (687, 151), 12: (801, 138),
    }
    for n, pt in top_badges.items():
        badge(d, pt, n, BLUE if n <= 9 else GREEN, r=18)
    out = title_bar(
        img,
        "Photo 1. Top plate contact areas + electrode numbers",
        "Early-design electrode numbers 1~12 overlaid on the real top plate photo for vendor explanation.",
    )
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / "fig_photo_top_annotated.png"
    out.save(path, "PNG", optimize=True)
    print("saved", path.name)


def annotate_bottom():
    img = Image.open(ASSET_BOTTOM).convert("RGB")
    d = ImageDraw.Draw(img)
    callout(d, (405, 130, 645, 650), (20, 20), "Main board\nAURACOM Rev.03", BLUE)
    callout(d, (390, 130, 510, 200), (35, 700), "LEFT plate connector\n(CON6 side)", GREEN)
    callout(d, (560, 245, 650, 315), (730, 35), "RIGHT plate connector\n(CON5 side)", GREEN)
    callout(d, (35, 155, 350, 770), (15, 825), "LEFT-hand electrode studs\n(back side of upper photo)", RED)
    callout(d, (780, 120, 995, 770), (710, 825), "RIGHT-hand electrode studs", RED)
    callout(d, (520, 620, 645, 770), (480, 20), "Serial / external wiring area", YELLOW)
    callout(d, (180, 740, 325, 840), (1000, 760), "Chassis / ground lug", BLUE)
    bottom_badges = {
        1: (175, 328), 2: (130, 430), 3: (115, 525),
        4: (265, 247), 5: (330, 245), 6: (218, 230),
        7: (240, 624), 8: (216, 708), 9: (177, 770),
        10: (908, 502), 11: (872, 323), 12: (870, 162),
    }
    for n, pt in bottom_badges.items():
        badge(d, pt, n, BLUE if n <= 9 else GREEN, r=16)
    out = title_bar(
        img,
        "Photo 2. Bottom side wiring, studs, and numbered electrodes",
        "Back-side stud positions are numbered to match the early design 1~12 mapping used in the document.",
    )
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / "fig_photo_bottom_annotated.png"
    out.save(path, "PNG", optimize=True)
    print("saved", path.name)


if __name__ == "__main__":
    annotate_top()
    annotate_bottom()
