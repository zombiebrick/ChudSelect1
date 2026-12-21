"""Composite the Blender item renders into the 62-icon shop atlas.

Run from the project root after rendering the items:
    blender -b -P Authoring/AramItems/IconsBlender.py -- Library/AramIcons
    python3 Authoring/AramItems/Icons.py Library/AramIcons
Writes Assets/ChudSelect/Frontend/Resources/Aram/ItemIcons.png (1024 x 1024, RGBA).
Cell n (row-major, row 0 at the top) holds item n + 1 of AramItems.All.

Each tile is a dark, class-coloured backdrop with a bloom behind the item, a
soft outer glow from the item silhouette, a dark contact outline, a vignette
and a bevelled frame. The item names parody League of Legends; every model and
tile here is original.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Library", "AramIcons")
OUT = os.path.join("Assets", "ChudSelect", "Frontend", "Resources", "Aram", "ItemIcons.png")
S = 256
CELL = 128

# Backdrop centre colour and glow colour per class: basic, attack, mage, tank, support, boots.
TONE = [((70, 82, 104), (150, 180, 230)), ((150, 52, 20), (255, 130, 50)), ((92, 40, 160), (190, 110, 255)),
        ((34, 78, 130), (110, 180, 255)), ((26, 110, 80), (110, 255, 170)), ((24, 104, 120), (100, 230, 255))]


def role(n):
    return 0 if n <= 16 else 1 if n <= 26 else 2 if n <= 36 else 3 if n <= 46 else 4 if n <= 56 else 5


def backdrop(r):
    centre, _ = TONE[r]
    y, x = np.mgrid[0:S, 0:S].astype(np.float32)
    d = np.sqrt((x - S * .5) ** 2 + (y - S * .46) ** 2) / (S * .72)
    t = np.clip(d, 0, 1) ** 1.3
    edge = np.array((8, 9, 13), np.float32)
    col = np.array(centre, np.float32) * (1 - t)[..., None] + edge * t[..., None]
    # Faint diagonal streaks for a painted feel.
    streak = .06 * np.sin((x + y) * .09) * np.sin(x * .021 + 1.3)
    col *= (1 + streak)[..., None]
    return Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")


def tile(n, render):
    r = role(n)
    _, glow = TONE[r]
    img = backdrop(r)
    item = render.resize((int(S * .92), int(S * .92)), Image.LANCZOS)
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    off = ((S - item.width) // 2, (S - item.height) // 2)
    layer.paste(item, off)
    alpha = layer.split()[3]
    # Bloom behind the item and an outer glow following its silhouette.
    bloom = Image.new("RGBA", (S, S), glow + (0,))
    bloom.putalpha(alpha.filter(ImageFilter.GaussianBlur(22)).point(lambda v: int(min(255, v * 1.1))))
    img = Image.alpha_composite(img, bloom)
    halo = Image.new("RGBA", (S, S), tuple(min(255, int(c * 1.1 + 30)) for c in glow) + (0,))
    halo.putalpha(alpha.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * .75)))
    img = Image.alpha_composite(img, halo)
    # Dark contact outline keeps the silhouette readable on bright glows.
    ink = Image.new("RGBA", (S, S), (6, 5, 8, 0))
    ink.putalpha(alpha.filter(ImageFilter.MaxFilter(3)).point(lambda v: int(v * .8)))
    img = Image.alpha_composite(img, ink)
    img = Image.alpha_composite(img, layer)
    # Vignette.
    vig = Image.new("L", (S, S), 0)
    ImageDraw.Draw(vig).ellipse([-S * .2, -S * .2, S * 1.2, S * 1.2], fill=255)
    vig = vig.filter(ImageFilter.GaussianBlur(26))
    dark = Image.new("RGBA", (S, S), (0, 0, 0, 255))
    dark.putalpha(ImageChops.invert(vig).point(lambda v: int(v * .8)))
    img = Image.alpha_composite(img, dark)
    # Bevelled frame: dark outer edge, coloured inner line, top-left highlight.
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, S - 1, S - 1], outline=(4, 4, 6, 255), width=6)
    rim = tuple(min(255, int(c * .55 + 20)) for c in glow)
    d.rectangle([6, 6, S - 7, S - 7], outline=rim + (255,), width=2)
    d.line([(8, 8), (S - 9, 8)], fill=(255, 255, 255, 70), width=1)
    d.line([(8, 8), (8, S - 9)], fill=(255, 255, 255, 50), width=1)
    if 17 <= n <= 56:   # finished items get a thin gold inner edge
        d.rectangle([9, 9, S - 10, S - 10], outline=(230, 190, 110, 150), width=1)
    return img.resize((CELL, CELL), Image.LANCZOS)


def main():
    sheet = Image.new("RGBA", (CELL * 8, CELL * 8), (0, 0, 0, 0))
    for n in range(1, 63):
        path = os.path.join(SRC, "%02d.png" % n)
        if not os.path.exists(path):
            continue
        render = Image.open(path).convert("RGBA")
        cell = n - 1
        sheet.paste(tile(n, render), ((cell % 8) * CELL, (cell // 8) * CELL))
    sheet.save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
