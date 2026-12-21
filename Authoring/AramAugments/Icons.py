"""Paint the 52 original ARAM augment emblems into one 8 x 8 sheet.

Run from the project root:  python3 Authoring/AramAugments/Icons.py
Writes Assets/ChudSelect/Frontend/Resources/Aram/Augments/Icons.png (1024 x 1024, RGBA).
Cell order matches AramAugmentCatalog.All, row 0 at the top. Everything is drawn from
simple vector shapes here; no external artwork is used.
"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 512            # working size of one emblem
CELL = 128         # exported size
OUT = os.path.join("Assets", "ChudSelect", "Frontend", "Resources", "Aram", "Augments", "Icons.png")

SILVER, GOLD, PRISM = 0, 1, 2
RAMP = {
    SILVER: [(255, 255, 255), (206, 222, 238), (122, 144, 170)],
    GOLD:   [(255, 247, 214), (246, 200, 104), (170, 102, 30)],
    PRISM:  [(214, 255, 255), (150, 170, 255), (214, 104, 255)],
}
GLOW = {SILVER: (150, 200, 255), GOLD: (255, 176, 60), PRISM: (170, 110, 255)}
CORE = {SILVER: (18, 26, 40), GOLD: (34, 22, 12), PRISM: (24, 12, 44)}

C = S / 2


def P(x, y):
    return (C + x * S / 2, C + y * S / 2)


def poly(d, pts, fill=255):
    d.polygon([P(x, y) for x, y in pts], fill=fill)


def circ(d, x, y, r, fill=255, width=0):
    box = [P(x - r, y - r), P(x + r, y + r)]
    if width:
        d.ellipse(box, outline=fill, width=int(width * S / 2))
    else:
        d.ellipse(box, fill=fill)


def line(d, pts, w, fill=255):
    d.line([P(x, y) for x, y in pts], fill=fill, width=int(w * S / 2), joint="curve")
    for x, y in (pts[0], pts[-1]):
        circ(d, x, y, w / 2, fill)


def arc(d, x, y, r, a0, a1, w, fill=255):
    d.arc([P(x - r, y - r), P(x + r, y + r)], a0, a1, fill=fill, width=int(w * S / 2))


def star(d, x, y, r, inner, n=5, rot=-90, fill=255):
    pts = []
    for i in range(n * 2):
        a = math.radians(rot + i * 180 / n)
        rr = r if i % 2 == 0 else r * inner
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    poly(d, pts, fill)


def rot(pts, ang, cx=0, cy=0):
    a = math.radians(ang)
    ca, sa = math.cos(a), math.sin(a)
    return [(cx + (x - cx) * ca - (y - cy) * sa, cy + (x - cx) * sa + (y - cy) * ca) for x, y in pts]


def sword(d, ang=0, cx=0, cy=0, scale=1.0, fill=255):
    s = scale
    blade = [(0, -.78 * s), (.085 * s, -.62 * s), (.075 * s, .28 * s), (-.075 * s, .28 * s), (-.085 * s, -.62 * s)]
    guard = [(-.3 * s, .28 * s), (.3 * s, .28 * s), (.3 * s, .38 * s), (-.3 * s, .38 * s)]
    grip = [(-.045 * s, .38 * s), (.045 * s, .38 * s), (.045 * s, .62 * s), (-.045 * s, .62 * s)]
    for part in (blade, guard, grip):
        poly(d, [(x + cx, y + cy) for x, y in rot(part, ang)], fill)
    px, py = rot([(0, .7 * s)], ang)[0]
    circ(d, px + cx, py + cy, .08 * s, fill)


def shield(d, s=1.0, cx=0, cy=0, fill=255):
    pts = [(-.55, -.6), (0, -.72), (.55, -.6), (.52, 0), (.3, .45), (0, .7), (-.3, .45), (-.52, 0)]
    poly(d, [(cx + x * s, cy + y * s) for x, y in pts], fill)


def heart(d, s=1.0, cx=0, cy=0, fill=255):
    circ(d, cx - .26 * s, cy - .18 * s, .3 * s, fill)
    circ(d, cx + .26 * s, cy - .18 * s, .3 * s, fill)
    poly(d, [(cx - .54 * s, cy - .08 * s), (cx + .54 * s, cy - .08 * s), (cx, cy + .62 * s)], fill)


def flame(d, s=1.0, cx=0, cy=0, fill=255):
    pts = []
    for i in range(64):
        t = i / 63 * 2 * math.pi
        r = .5 * s * (1 - .55 * math.sin(t / 2) ** 8)
        x = .55 * r * math.sin(t) + .08 * s * math.sin(3 * t)
        y = -r * math.cos(t) * (1.25 if math.cos(t) > 0 else .9)
        pts.append((cx + x, cy + y + .1 * s))
    poly(d, pts, fill)


def crown(d, s=1.0, cx=0, cy=0, fill=255):
    pts = [(-.62, .35), (-.66, -.35), (-.33, -.05), (0, -.55), (.33, -.05), (.66, -.35), (.62, .35)]
    poly(d, [(cx + x * s, cy + y * s) for x, y in pts], fill)
    poly(d, [(cx - .62 * s, cy + .42 * s), (cx + .62 * s, cy + .42 * s), (cx + .6 * s, cy + .56 * s), (cx - .6 * s, cy + .56 * s)], fill)
    for x in (-.66, 0, .66):
        circ(d, cx + x * s, cy + (-.42 if x else -.62) * s, .08 * s, fill)


def glyph(i, d):
    """Draw emblem i as a white mask on d. Holes are drawn with fill=0."""
    if i == 0:   # Whetstone
        sword(d, 35, -.02, -.05, .95)
        poly(d, rot([(-.55, .45), (.15, .45), (.2, .62), (-.6, .62)], -8))
    elif i == 1:  # Arcane Focus
        d.ellipse([P(-.7, -.4), P(.7, .4)], fill=255); circ(d, 0, 0, .26, 0); circ(d, 0, 0, .14)
        for a in range(0, 360, 45):
            x, y = math.cos(math.radians(a)), math.sin(math.radians(a))
            if abs(y) > .5: line(d, [(x * .55, y * .55), (x * .8, y * .8)], .06)
    elif i == 2:  # Ironhide
        shield(d); shield(d, .72, 0, -.02, 0); shield(d, .55)
        for x, y in ((-.36, -.44), (.36, -.44), (0, .46)): circ(d, x, y, .06)
    elif i == 3:  # Vigor
        heart(d, 1.05); line(d, [(-.4, -.05), (-.15, -.05), (-.05, -.28), (.08, .16), (.18, -.05), (.4, -.05)], .07, 0)
    elif i == 4:  # Mobility Boots
        poly(d, [(-.22, -.62), (.18, -.62), (.2, .02), (.45, .14), (.62, .28), (.64, .5), (-.3, .5), (-.26, .1)])
        d.rectangle([P(-.3, .5), P(.64, .6)], fill=255)
        line(d, [(-.22, -.48), (.18, -.48)], .05, 0)
        for k in range(3): poly(d, [(-.26, -.42 + k * .18), (-.78, -.62 + k * .2), (-.62, -.42 + k * .2), (-.26, -.28 + k * .18)])
    elif i == 5:  # Second Wind
        for k, (y, r) in enumerate(((-.35, .3), (0, .45), (.35, .3))):
            line(d, [(-.7, y), (.15, y)], .09); arc(d, .15, y - r / 2, r / 2, -90, 90, .09) if False else None
            arc(d, .15, y - .15, .15, 270, 90 + 360, .09)
    elif i == 6:  # Bloodthirst
        poly(d, [(0, -.75), (.42, .05), (-.42, .05)]); circ(d, 0, .18, .44); circ(d, -.15, .15, .1, 0)
    elif i == 7:  # Arcane Reserve
        poly(d, [(0, -.75), (.38, -.2), (.25, .65), (-.25, .65), (-.38, -.2)])
        line(d, [(0, -.6), (0, .5)], .05, 0); line(d, [(-.3, -.2), (.3, -.2)], .05, 0)
    elif i == 8:  # Executioner
        line(d, [(-.4, .7), (.25, -.55)], .1)
        poly(d, [(.05, -.75), (.6, -.45), (.55, .1), (.18, -.15)])
    elif i == 9:  # Opening Strike (bell)
        poly(d, [(-.4, .35), (-.32, -.3), (0, -.55), (.32, -.3), (.4, .35), (.6, .48), (-.6, .48)])
        circ(d, 0, .62, .11); circ(d, 0, -.66, .08)
    elif i == 10:  # Bulwark
        d.rectangle([P(-.62, -.55), P(.62, .6)], fill=255)
        for r in range(4):
            y = -.55 + r * .29
            line(d, [(-.62, y), (.62, y)], .04, 0)
            for x in ([-.3, .3] if r % 2 == 0 else [0]): line(d, [(x, y), (x, y + .29)], .04, 0)
        for x in (-.62, -.2, .2): d.rectangle([P(x, -.75), P(x + .22, -.55)], fill=255)
    elif i == 11:  # Bounty Hunter
        for k in range(4): d.ellipse([P(-.45, .45 - k * .2), P(.45, .65 - k * .2)], fill=255); d.arc([P(-.45, .45 - k * .2), P(.45, .65 - k * .2)], 0, 180, fill=0, width=8)
        circ(d, .25, -.45, .3); circ(d, .25, -.45, .2, 0); line(d, [(.25, -.58), (.25, -.32)], .07)
    elif i == 12:  # Giant Slayer
        # a towering helm and the small blade that fells it
        poly(d, [(-.75, .62), (-.72, -.2), (-.45, -.62), (-.05, -.62), (.2, -.2), (.22, .62)])
        d.rectangle([P(-.6, -.18), P(.08, -.06)], fill=0); line(d, [(-.26, -.05), (-.26, .5)], .07, 0)
        sword(d, 35, .45, .12, .55)
    elif i == 13:  # Spiked Mail
        star(d, 0, 0, .75, .7, 12); circ(d, 0, 0, .38, 0); circ(d, 0, 0, .26)
    elif i == 14:  # Momentum
        for k in range(3):
            x = -.55 + k * .38
            poly(d, [(x, -.55), (x + .25, -.55), (x + .55, 0), (x + .25, .55), (x, .55), (x + .3, 0)])
    elif i == 15:  # Fortitude (anchor)
        line(d, [(0, -.5), (0, .55)], .1); circ(d, 0, -.6, .14); circ(d, 0, -.6, .06, 0)
        arc(d, 0, .05, .55, 20, 160, .1); line(d, [(-.3, -.25), (.3, -.25)], .09)
        poly(d, [(.52, .25), (.72, .12), (.62, .42)]); poly(d, [(-.52, .25), (-.72, .12), (-.62, .42)])
    elif i == 16:  # Double Trouble
        sword(d, 40, 0, 0, .95); sword(d, -40, 0, 0, .95)
    elif i == 17:  # Arcane Battery
        poly(d, [(0, -.78), (.55, -.25), (.35, .7), (-.35, .7), (-.55, -.25)])
        poly(d, [(.08, -.55), (-.22, .05), (0, .05), (-.1, .5), (.25, -.12), (.03, -.12), (.15, -.55)], 0)
    elif i == 18:  # Bloodhunter
        for k in range(3):
            x = -.42 + k * .36
            poly(d, rot([(x, -.72), (x + .14, -.6), (x + .06, .2), (x - .05, .72), (x - .08, .1)], 18))
    elif i == 19:  # Shockwave
        circ(d, 0, 0, .2)
        for r in (.42, .64): arc(d, 0, 0, r, 200, 340, .08); arc(d, 0, 0, r, 20, 160, .08)
    elif i == 20:  # Warmonger
        line(d, [(-.45, -.75), (-.45, .75)], .08)
        poly(d, [(-.42, -.7), (.6, -.5), (.35, -.25), (.6, 0), (-.42, .05)])
        for k in range(3): circ(d, .1 + k * .18, .35 + (k % 2) * .12, .07)
    elif i == 21:  # Blade Waltz
        sword(d, 25, -.05, 0, .9)
        for a0 in (0, 180): arc(d, 0, 0, .62, a0 + 20, a0 + 120, .08)
    elif i == 22:  # Stoneskin
        for x, y in ((0, -.42), (-.37, -.21), (.37, -.21), (0, 0), (-.37, .21), (.37, .21), (0, .42)):
            star(d, x, y, .23, .866, 6, 0)
            star(d, x, y, .17, .866, 6, 0, 0) if (x, y) != (0, 0) else None
    elif i == 23:  # Searing Touch
        flame(d, 1.35); flame(d, .7, 0, .18, 0); flame(d, .4, 0, .28)
    elif i == 24:  # Frostbite
        for a in range(0, 180, 60):
            pts = rot([(0, -.72), (0, .72)], a); line(d, pts, .08)
            for sgn in (1, -1):
                for t in (.45,):
                    base = rot([(0, -t * sgn)], a)[0]; tip1 = rot([(.2, -(t + .2) * sgn)], a)[0]; tip2 = rot([(-.2, -(t + .2) * sgn)], a)[0]
                    line(d, [tip1, base, tip2], .06)
    elif i == 25:  # Coup de Grace
        sword(d, 180, 0, -.05, 1.0)
        for k in (-1, 1): poly(d, [(.0 + k * .1, .62), (k * .35, .78), (k * .2, .55)])
    elif i == 26:  # Tank Engine
        star(d, 0, 0, .72, .82, 10, 0); circ(d, 0, 0, .5, 0); heart(d, .6, 0, .02)
    elif i == 27:  # Juggernaut
        poly(d, [(-.55, .6), (-.6, -.1), (-.4, -.55), (0, -.7), (.4, -.55), (.6, -.1), (.55, .6), (.2, .6), (.2, .1), (-.2, .1), (-.2, .6)])
        line(d, [(-.45, -.1), (.45, -.1)], .07, 0); line(d, [(0, -.7), (0, -.15)], .05, 0)
    elif i == 28:  # Featherfoot
        pts = [(.55, -.7), (.2, -.2), (-.4, .55), (-.15, .0), (.1, -.45)]
        poly(d, [(.55, -.72), (.35, -.1), (-.1, .35), (-.42, .55), (-.2, .15), (.05, -.35)])
        line(d, [(.5, -.62), (-.55, .7)], .04, 0)
    elif i == 29:  # Spellblade
        sword(d, 0, 0, .05, 1.0); star(d, .45, -.45, .25, .4, 4, 0); star(d, -.42, .1, .15, .4, 4, 0)
    elif i == 30:  # Riposte
        arc(d, 0, 0, .5, 200, 520 - 180, .11)
        poly(d, [(.42, -.55), (.7, -.2), (.3, -.18)])
        sword(d, -45, -.05, .05, .55)
    elif i == 31:  # Siphon Strike
        poly(d, [(-.5, -.6), (.5, -.6), (.35, -.05), (0, .12), (-.35, -.05)])
        line(d, [(0, .1), (0, .5)], .09); d.ellipse([P(-.35, .45), P(.35, .65)], fill=255)
        poly(d, [(0, -.5), (.15, -.25), (-.15, -.25)], 0)
    elif i == 32:  # Ricochet
        line(d, [(-.7, -.5), (-.2, .45), (.25, -.35), (.55, .15)], .09)
        poly(d, [(.75, .35), (.35, .25), (.62, -.05)])
    elif i == 33:  # Aegis Pulse
        shield(d, .7)
        for r in (.62, .78): arc(d, 0, 0, r, 200, 340, .05)
    elif i == 34:  # Ambush
        poly(d, [(-.7, -.1), (-.35, -.65), (.35, -.65), (.7, -.1), (.45, .6), (-.45, .6)])
        d.ellipse([P(-.5, -.12), P(-.1, .08)], fill=0); d.ellipse([P(.1, -.12), P(.5, .08)], fill=0)
    elif i == 35:  # Last Stand
        shield(d, .95); poly(d, [(-.1, -.75), (.05, -.2), (-.12, .1), (.08, .75), (.2, .75), (.02, .1), (.18, -.2), (.02, -.75)], 0)
        sword(d, 0, 0, 0, .7)
    elif i == 36:  # Colossus Ward
        d.rectangle([P(-.3, -.5), P(.3, .55)], fill=255); d.rectangle([P(-.45, -.68), P(.45, -.5)], fill=255)
        d.rectangle([P(-.45, .55), P(.45, .7)], fill=255)
        for x in (-.15, 0, .15): line(d, [(x, -.4), (x, .45)], .04, 0)
    elif i == 37:  # Chaos Engine
        star(d, 0, 0, .78, .45, 8, -90); star(d, 0, 0, .55, .45, 8, -67.5); circ(d, 0, 0, .25, 0); circ(d, 0, 0, .12)
    elif i == 38:  # Endless Cycle
        arc(d, 0, 0, .55, 30, 330, .14); poly(d, [(.62, -.45), (.75, -.05), (.35, -.12)])
        circ(d, 0, 0, .14)
    elif i == 39:  # Glass Cannon
        poly(d, [(0, -.78), (.4, -.1), (0, .78), (-.4, -.1)])
        line(d, [(-.05, -.5), (.12, -.15), (-.1, .1), (.06, .45)], .045, 0)
    elif i == 40:  # Divine Ascension
        d.ellipse([P(-.35, -.78), P(.35, -.55)], outline=255, width=int(.06 * S / 2))
        for k in (-1, 1):
            for j in range(4):
                poly(d, [(k * .08, -.25 + j * .12), (k * (.75 - j * .1), -.45 + j * .17), (k * (.7 - j * .1), -.3 + j * .17)])
        poly(d, [(-.12, -.35), (.12, -.35), (.18, .65), (-.18, .65)])
    elif i == 41:  # Chain Reaction
        # a lightning fork that splits into three branches
        poly(d, [(.1, -.8), (-.25, -.05), (-.02, -.05), (-.2, .35), (.25, -.2), (.03, -.2), (.3, -.8)])
        for ex, ey in ((-.62, .72), (0, .78), (.6, .62)):
            line(d, [(-.2, .3), ((ex - .2) / 2, (ey + .3) / 2 + .05), (ex, ey)], .06)
            circ(d, ex, ey, .09)
    elif i == 42:  # Cosmic Overdrive
        star(d, .32, -.32, .32, .45, 5)
        for k, w in enumerate((.12, .08, .05)): line(d, [(.1 - k * .05, -.1 + k * .12), (-.7 + k * .1, .7 - k * .02)], w)
    elif i == 43:  # Phoenix Rite
        for k in (-1, 1):
            for j in range(4):
                poly(d, [(0, -.1), (k * (.8 - j * .14), -.65 + j * .16), (k * (.55 - j * .1), -.3 + j * .2)])
        circ(d, 0, -.38, .12); flame(d, .8, 0, .35)
    elif i == 44:  # Titan's Heart
        heart(d, 1.0, 0, .15); crown(d, .4, 0, -.6)
    elif i == 45:  # Thornforged
        arc(d, 0, 0, .55, 0, 360, .08)
        for a in range(0, 360, 30):
            x, y = math.cos(math.radians(a)), math.sin(math.radians(a))
            poly(d, [(x * .5 + y * .06, y * .5 - x * .06), (x * .5 - y * .06, y * .5 + x * .06), (x * .78, y * .78)])
        for a in range(0, 360, 72): poly(d, rot([(0, 0), (.13, -.25), (0, -.36), (-.13, -.25)], a))
    elif i == 46:  # Soul Reaper
        circ(d, -.05, -.2, .62); circ(d, .05, -.02, .6, 0)
        d.rectangle([P(.3, -1), P(1, 1)], fill=0); d.rectangle([P(-1, -.05), P(1, 1)], fill=0)
        line(d, [(-.45, .78), (.3, -.62)], .09)
    elif i == 47:  # Starfall
        star(d, -.2, .25, .4, .42, 5)
        for k in range(3): line(d, [(.05 + k * .14, -.05 - k * .05), (.6 + k * .1, -.65 + k * .05)], .06 - k * .012)
    elif i == 48:  # Blood Moon
        circ(d, 0, 0, .62); circ(d, .28, -.2, .55, 0)
        for x, y, r in ((-.3, .2, .08), (-.1, .42, .05)): circ(d, x, y, r, 0)
    elif i == 49:  # Eclipse Vortex
        star(d, 0, 0, .78, .6, 16, 0); circ(d, 0, 0, .5, 0); circ(d, 0, 0, .42); circ(d, .08, -.04, .38, 0)
    elif i == 50:  # Time Warp
        poly(d, [(-.45, -.7), (.45, -.7), (.05, 0), (.45, .7), (-.45, .7), (-.05, 0)])
        poly(d, [(-.3, -.6), (.3, -.6), (0, -.15)], 0); poly(d, [(-.25, .6), (.25, .6), (0, .3)], 0)
        line(d, [(-.55, -.75), (.55, -.75)], .07); line(d, [(-.55, .75), (.55, .75)], .07)
    elif i == 51:  # Sovereign's Verdict
        crown(d, 1.0, 0, 0)
    else:
        raise ValueError(i)


def rarity(i):
    return SILVER if i < 16 else GOLD if i < 37 else PRISM


def gradient(size, colors, horizontal=False):
    g = Image.new("RGB", (1, 256))
    for y in range(256):
        t = y / 255 * (len(colors) - 1)
        k = min(int(t), len(colors) - 2); f = t - k
        g.putpixel((0, y), tuple(int(colors[k][c] * (1 - f) + colors[k + 1][c] * f) for c in range(3)))
    g = g.resize((size, size))
    return g.rotate(90) if horizontal else g


def emblem(i):
    r = rarity(i)
    mask = Image.new("L", (S, S), 0)
    glyph(i, ImageDraw.Draw(mask))
    mask = mask.crop((0, 0, S, S))
    # Medallion background: dark core, rarity glow toward the rim.
    bg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    disc = Image.new("L", (S, S), 0)
    ImageDraw.Draw(disc).ellipse([8, 8, S - 8, S - 8], fill=255)
    core = Image.new("RGBA", (S, S), CORE[r] + (255,))
    ring = Image.new("L", (S, S), 0)
    ImageDraw.Draw(ring).ellipse([8, 8, S - 8, S - 8], outline=255, width=26)
    ring = ring.filter(ImageFilter.GaussianBlur(30))
    rim = Image.new("RGBA", (S, S), GLOW[r] + (255,))
    bg.paste(core, (0, 0), disc)
    bg = Image.composite(Image.blend(bg, rim, .55), bg, ImageChops.multiply(ring, disc))
    if r == PRISM:   # faint spectral rays behind the glyph
        rays = Image.new("L", (S, S), 0); rd = ImageDraw.Draw(rays)
        for a in range(0, 360, 20):
            x, y = math.cos(math.radians(a)), math.sin(math.radians(a))
            rd.polygon([(C, C), (C + 300 * math.cos(math.radians(a - 3)), C + 300 * math.sin(math.radians(a - 3))),
                        (C + 300 * math.cos(math.radians(a + 3)), C + 300 * math.sin(math.radians(a + 3)))], fill=60)
        rays = ImageChops.multiply(rays.filter(ImageFilter.GaussianBlur(6)), disc)
        bg = Image.composite(Image.new("RGBA", (S, S), (180, 220, 255, 255)), bg, rays)
    # Outer bevel ring.
    bevel = Image.new("L", (S, S), 0)
    ImageDraw.Draw(bevel).ellipse([6, 6, S - 6, S - 6], outline=255, width=10)
    bg = Image.composite(Image.new("RGBA", (S, S), RAMP[r][1] + (255,)), bg, bevel)
    # Glyph glow, dark outline, metallic fill and top highlight.
    glow = mask.filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.GaussianBlur(18))
    bg = Image.composite(Image.new("RGBA", (S, S), GLOW[r] + (255,)), bg, ImageChops.multiply(glow.point(lambda v: v * .9), disc))
    outline = mask.filter(ImageFilter.MaxFilter(13))
    bg = Image.composite(Image.new("RGBA", (S, S), (6, 6, 10, 255)), bg, outline)
    metal = gradient(S, RAMP[r]).convert("RGBA")
    if r == PRISM:
        metal = Image.blend(metal, gradient(S, [(120, 255, 240), (255, 160, 250), (140, 140, 255)], True).convert("RGBA"), .45)
    bg = Image.composite(metal, bg, mask)
    shine = Image.new("L", (S, S), 0)
    ImageDraw.Draw(shine).ellipse([-S * .3, -S * .55, S * 1.3, S * .48], fill=70)
    bg = Image.composite(Image.new("RGBA", (S, S), (255, 255, 255, 255)), bg, ImageChops.multiply(shine, mask))
    alpha = disc.filter(ImageFilter.GaussianBlur(1.5))
    bg.putalpha(alpha)
    return bg.resize((CELL, CELL), Image.LANCZOS)


def main():
    count = 52
    sheet = Image.new("RGBA", (CELL * 8, CELL * 8), (0, 0, 0, 0))
    for i in range(count):
        sheet.paste(emblem(i), ((i % 8) * CELL, (i // 8) * CELL))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print("Wrote", OUT, count, "emblems")


if __name__ == "__main__":
    main()
