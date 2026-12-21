"""Paint the five ARAM boot icons (item IDs 37-41) into a 4 x 2 sheet.

Run from the project root:  python3 Authoring/AramItems/Boots.py
Writes Assets/ChudSelect/Frontend/Resources/Aram/ItemBoots.png (512 x 256, RGBA).
Original vector paintings; no photo sources. Cell n holds item 37 + n.
"""
import math, os
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S, CELL = 512, 128
OUT = os.path.join("Assets", "ChudSelect", "Frontend", "Resources", "Aram", "ItemBoots.png")

BOOT = [(150, 70), (290, 70), (300, 250), (330, 300), (420, 330), (450, 370), (450, 420), (110, 420), (120, 300), (140, 250)]
SANDAL_SOLE = [(100, 395), (455, 395), (455, 425), (100, 425)]


def shade(mask, top, bottom, light=(0, 0, 0)):
    g = Image.new("RGB", (1, S))
    for y in range(S):
        t = y / (S - 1)
        g.putpixel((0, y), tuple(int(top[c] * (1 - t) + bottom[c] * t) for c in range(3)))
    g = g.resize((S, S)).convert("RGBA")
    out = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    out.paste(g, (0, 0), mask)
    return out


def paint(n):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    m = Image.new("L", (S, S), 0); d = ImageDraw.Draw(m)
    trims = []
    if n == 0:   # Pilgrim's Sandals: sole and three straps
        d.rounded_rectangle([90, 380, 460, 430], 22, fill=255)
        d.ellipse([140, 170, 260, 260], outline=255, width=26)             # ankle loop
        for a, b in (((170, 250), (420, 385)), ((250, 240), (150, 385)), ((330, 330), (230, 390))):
            d.line([a, b], fill=255, width=30)
        d.ellipse([186, 206, 216, 236], fill=255)
        body = ((196, 140, 86), (104, 62, 30)); trim = (236, 200, 140)
    else:
        d.polygon(BOOT, fill=255)
        body = [None, ((150, 168, 190), (58, 66, 84)), ((168, 46, 52), (64, 14, 22)),
                ((150, 108, 230), (54, 28, 104)), ((150, 100, 60), (70, 40, 20))][n]
        trim = [None, (230, 236, 248), (255, 196, 150), (180, 240, 255), (255, 170, 70)][n]
    # Outline, body gradient, highlights.
    outline = m.filter(ImageFilter.MaxFilter(15))
    img.paste((10, 8, 12, 255), (0, 0), outline)
    img = Image.alpha_composite(img, shade(m, *body))
    t = Image.new("L", (S, S), 0); td = ImageDraw.Draw(t)
    if n > 0:
        td.rectangle([140, 70, 300, 108], fill=255)                 # cuff
        td.rectangle([110, 392, 452, 422], fill=255)                # sole
        if n == 1:   # steel plates
            for y in (140, 200, 260): td.polygon([(150, y), (290, y), (285, y + 36), (155, y + 36)], fill=255)
            td.polygon([(330, 305), (420, 335), (440, 380), (320, 360)], fill=255)
        if n == 2:   # fang charm and lacing
            for y in range(130, 300, 34): td.line([(190, y), (250, y + 18)], fill=255, width=10)
            td.polygon([(300, 110), (340, 120), (318, 200)], fill=255)
        if n == 3:   # rune band and curled toe
            td.ellipse([380, 300, 470, 360], outline=255, width=12)
            for k in range(3): td.regular_polygon((180 + k * 45, 170, 16), 4, rotation=45, fill=255)
        if n == 4:   # spikes on the shin
            for y in (130, 190, 250): td.polygon([(290, y), (350, y + 14), (292, y + 34)], fill=255)
            td.rectangle([140, 300, 300, 330], fill=255)
    else:
        pass
    img.paste(trim + (255,), (0, 0), ImageChops.multiply(t, m.filter(ImageFilter.MaxFilter(41))) if n == 0 else t)
    if n in (3, 1):
        glow = t.filter(ImageFilter.GaussianBlur(14))
        g = Image.new("RGBA", (S, S), trim + (0,)); g.putalpha(glow.point(lambda v: v * .6))
        img = Image.alpha_composite(g, img)
    # Soft top light.
    hl = Image.new("L", (S, S), 0); ImageDraw.Draw(hl).ellipse([60, -80, 420, 260], fill=80)
    hl = ImageChops.multiply(hl, m)
    img.paste((255, 255, 255, 255), (0, 0), hl) if False else None
    lit = Image.new("RGBA", (S, S), (255, 255, 255, 0)); lit.putalpha(hl)
    img = Image.alpha_composite(img, lit)
    shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse([90, 420, 470, 460], fill=(0, 0, 0, 120))
    img = Image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(10)), img)
    return img.resize((CELL, CELL), Image.LANCZOS)


def main():
    sheet = Image.new("RGBA", (CELL * 4, CELL * 2), (0, 0, 0, 0))
    for n in range(5):
        sheet.paste(paint(n), ((n % 4) * CELL, (n // 4) * CELL))
    sheet.save(OUT)
    print("Wrote", OUT)


if __name__ == "__main__":
    main()
