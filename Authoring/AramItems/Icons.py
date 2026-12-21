"""Paint the 62 ARAM shop icons into one 8 x 8 sheet.

Run from the project root:  python3 Authoring/AramItems/Icons.py
Writes Assets/ChudSelect/Frontend/Resources/Aram/ItemIcons.png (1024 x 1024, RGBA).
Cell n (row-major, row 0 at the top) holds item n + 1 of AramItems.All.

The item names parody League of Legends, but every icon here is an original
painting made from simple vector shapes. No Riot artwork is used or traced.
"""
import math, os
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 384             # working size of one icon
CELL = 128          # exported size
OUT = os.path.join("Assets", "ChudSelect", "Frontend", "Resources", "Aram", "ItemIcons.png")
C = S / 2

# Background per shop class: basic, attack, mage, tank, support, boots.
BACK = [((92, 104, 128), (30, 36, 52)), ((206, 104, 60), (70, 24, 16)), ((150, 86, 230), (40, 18, 84)),
        ((96, 146, 196), (22, 40, 66)), ((90, 196, 150), (16, 58, 48)), ((86, 196, 212), (16, 52, 66))]

STEEL = ((250, 252, 255), (150, 164, 186), (70, 80, 100))
GOLD = ((255, 244, 196), (240, 186, 80), (130, 74, 20))
RUBY = ((255, 190, 190), (226, 40, 60), (100, 8, 24))
SAPPH = ((200, 230, 255), (50, 120, 240), (14, 34, 110))
AMETH = ((240, 210, 255), (170, 90, 240), (64, 20, 120))
EMER = ((210, 255, 220), (60, 200, 120), (12, 80, 50))
WOOD = ((232, 190, 140), (150, 96, 54), (70, 40, 20))
LEATH = ((220, 170, 120), (140, 84, 44), (60, 32, 14))
BONE = ((255, 250, 236), (220, 206, 176), (130, 112, 84))
CLOTH_RED = ((255, 150, 140), (190, 40, 50), (80, 10, 20))
CLOTH_BLUE = ((170, 210, 255), (60, 100, 200), (20, 30, 90))
ICE = ((240, 255, 255), (150, 220, 255), (40, 100, 170))
FIRE = ((255, 250, 200), (255, 150, 40), (190, 40, 10))
VOID = ((230, 190, 255), (120, 50, 200), (30, 6, 60))
LEAF = ((220, 255, 180), (100, 190, 70), (30, 80, 30))
INK = (14, 10, 18)


def P(x, y):
    return (C + x * C, C + y * C)


def mask():
    return Image.new("L", (S, S), 0)


def poly(m, pts):
    ImageDraw.Draw(m).polygon([P(x, y) for x, y in pts], fill=255)
    return m


def circ(m, x, y, r, width=0):
    d = ImageDraw.Draw(m)
    box = [P(x - r, y - r), P(x + r, y + r)]
    if width:
        d.ellipse(box, outline=255, width=max(1, int(width * C)))
    else:
        d.ellipse(box, fill=255)
    return m


def line(m, pts, w):
    d = ImageDraw.Draw(m)
    d.line([P(x, y) for x, y in pts], fill=255, width=max(1, int(w * C)), joint="curve")
    for x, y in (pts[0], pts[-1]):
        circ(m, x, y, w / 2)
    return m


def rect(m, x0, y0, x1, y1, r=0.0):
    ImageDraw.Draw(m).rounded_rectangle([P(x0, y0), P(x1, y1)], int(r * C), fill=255)
    return m


def arc(m, x, y, r, a0, a1, w):
    ImageDraw.Draw(m).arc([P(x - r, y - r), P(x + r, y + r)], a0, a1, fill=255, width=max(1, int(w * C)))
    return m


def rot(pts, ang, cx=0.0, cy=0.0):
    a = math.radians(ang)
    ca, sa = math.cos(a), math.sin(a)
    return [(cx + (x - cx) * ca - (y - cy) * sa, cy + (x - cx) * sa + (y - cy) * ca) for x, y in pts]


def star_pts(x, y, r, inner, n=5, turn=-90):
    pts = []
    for i in range(n * 2):
        a = math.radians(turn + i * 180 / n)
        rr = r if i % 2 == 0 else r * inner
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    return pts


def union(*ms):
    out = mask()
    for m in ms:
        out = ImageChops.lighter(out, m)
    return out


def minus(a, b):
    return ImageChops.subtract(a, b)


class Icon:
    def __init__(self, role):
        top, bottom = BACK[role]
        g = Image.new("RGB", (S, S))
        px = g.load()
        for y in range(S):
            for x in range(S):
                dx, dy = (x - C * .9) / S, (y - C * .75) / S
                t = min(1, math.sqrt(dx * dx + dy * dy) * 1.7)
                px[x, y] = tuple(int(top[c] * (1 - t) + bottom[c] * t) for c in range(3))
        self.img = g.convert("RGBA")
        self.shapes = mask()

    def glow(self, m, color, radius=18, strength=.8):
        halo = m.filter(ImageFilter.GaussianBlur(radius)).point(lambda v: int(min(255, v * strength)))
        layer = Image.new("RGBA", (S, S), color + (0,))
        layer.putalpha(halo)
        self.img = Image.alpha_composite(self.img, layer)

    def paint(self, m, ramp, outline=True, light=(-.6, -.8)):
        """Fill a shape with a three-tone ramp lit from the upper left, inked outline and rim light."""
        hi, mid, lo = ramp
        if outline:
            edge = m.filter(ImageFilter.MaxFilter(9))
            ink = Image.new("RGBA", (S, S), INK + (255,))
            self.img.paste(ink, (0, 0), edge)
        bb = m.getbbox()
        if not bb:
            return
        x0, y0, x1, y1 = bb
        grad = Image.new("RGB", (S, S))
        gp = grad.load()
        lx, ly = light
        n = math.hypot(lx, ly)
        lx, ly = lx / n, ly / n
        w, h = max(1, x1 - x0), max(1, y1 - y0)
        for y in range(y0, y1):
            for x in range(x0, x1):
                u, v = (x - x0) / w * 2 - 1, (y - y0) / h * 2 - 1
                t = max(-1, min(1, -(u * lx + v * ly) * .7))
                if t >= 0:
                    col = tuple(int(mid[c] + (hi[c] - mid[c]) * t) for c in range(3))
                else:
                    col = tuple(int(mid[c] + (lo[c] - mid[c]) * -t) for c in range(3))
                gp[x, y] = col
        fill = grad.convert("RGBA")
        self.img.paste(fill, (0, 0), m)
        # Rim light: the shape minus a copy nudged down-right.
        shifted = ImageChops.offset(m, 5, 6)
        rim = ImageChops.subtract(m, shifted).filter(ImageFilter.GaussianBlur(1.2))
        rim = rim.point(lambda v: int(v * .75))
        white = Image.new("RGBA", (S, S), (255, 255, 255, 255))
        self.img.paste(white, (0, 0), rim)
        self.shapes = ImageChops.lighter(self.shapes, m)

    def sparkle(self, x, y, r, color=(255, 255, 255)):
        m = poly(mask(), star_pts(x, y, r, .18, 4, -90))
        self.glow(m, color, 6, 1.2)
        layer = Image.new("RGBA", (S, S), color + (255,))
        self.img.paste(layer, (0, 0), m)

    def finish(self, role, legendary):
        # Inner bevel and class-coloured frame.
        frame = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        d = ImageDraw.Draw(frame)
        top, _ = BACK[role]
        rim = tuple(min(255, int(c * 1.25 + 30)) for c in top)
        d.rectangle([0, 0, S - 1, S - 1], outline=(8, 8, 14, 255), width=6)
        d.rectangle([6, 6, S - 7, S - 7], outline=rim + (255,), width=4)
        if legendary:
            d.rectangle([12, 12, S - 13, S - 13], outline=(255, 220, 140, 200), width=2)
        vignette = Image.new("L", (S, S), 0)
        ImageDraw.Draw(vignette).rectangle([0, 0, S, S], fill=90)
        ImageDraw.Draw(vignette).ellipse([-S * .1, -S * .1, S * 1.1, S * 1.1], fill=0)
        vignette = vignette.filter(ImageFilter.GaussianBlur(30))
        dark = Image.new("RGBA", (S, S), (0, 0, 0, 255))
        self.img.paste(dark, (0, 0), vignette)
        self.img = Image.alpha_composite(self.img, frame)
        return self.img.resize((CELL, CELL), Image.LANCZOS)


# ---------------------------------------------------------------- glyphs

def blade(ang=0, s=1.0, cx=0, cy=0, width=.11, length=.82, curve=0.0):
    pts = [(0, -length * s), (width * s, -(length - .16) * s), (width * .85 * s, .26 * s),
           (-width * .85 * s, .26 * s), (-width * s, -(length - .16) * s)]
    if curve:
        pts = [(x + curve * (y / s) ** 2 * .3, y) for x, y in pts]
    return poly(mask(), [(x + cx, y + cy) for x, y in rot(pts, ang)])


def hilt(ang=0, s=1.0, cx=0, cy=0, guard=.32):
    g = [(-guard * s, .24 * s), (guard * s, .24 * s), (guard * .8 * s, .34 * s), (-guard * .8 * s, .34 * s)]
    grip = [(-.05 * s, .34 * s), (.05 * s, .34 * s), (.05 * s, .62 * s), (-.05 * s, .62 * s)]
    m = poly(mask(), [(x + cx, y + cy) for x, y in rot(g, ang)])
    m = union(m, poly(mask(), [(x + cx, y + cy) for x, y in rot(grip, ang)]))
    px, py = rot([(0, .68 * s)], ang)[0]
    return union(m, circ(mask(), px + cx, py + cy, .08 * s))


def sword(ic, ang, s=1.0, cx=0, cy=0, metal=STEEL, grip=GOLD, width=.11, length=.82, glow=None):
    b = blade(ang, s, cx, cy, width, length)
    if glow:
        ic.glow(b, glow, 16, 1.0)
    ic.paint(b, metal)
    ic.paint(hilt(ang, s, cx, cy, .3 + width), grip)


def gem(ic, x, y, r, ramp, cut=6, glow=None):
    pts = [(x + r * math.cos(math.radians(90 + i * 360 / cut)), y - r * math.sin(math.radians(90 + i * 360 / cut))) for i in range(cut)]
    m = poly(mask(), pts)
    if glow:
        ic.glow(m, glow, 20, 1.1)
    ic.paint(m, ramp)
    facet = poly(mask(), [(x - r * .45, y - r * .2), (x, y - r * .62), (x + r * .45, y - r * .2), (x, y + r * .1)])
    ic.img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 90)), (0, 0), facet)


def orb(ic, x, y, r, ramp, glow=None):
    m = circ(mask(), x, y, r)
    if glow:
        ic.glow(m, glow, 22, 1.2)
    ic.paint(m, ramp)
    spot = circ(mask(), x - r * .35, y - r * .4, r * .22).filter(ImageFilter.GaussianBlur(4))
    ic.img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), spot)


def book(ic, ramp, x=0, y=.05, s=1.0, sigil=GOLD):
    cover = rect(mask(), x - .55 * s, y - .62 * s, x + .5 * s, y + .58 * s, .06)
    pages = rect(mask(), x - .44 * s, y + .44 * s, x + .56 * s, y + .66 * s, .03)
    ic.paint(pages, BONE)
    ic.paint(cover, ramp)
    spine = rect(mask(), x - .55 * s, y - .62 * s, x - .4 * s, y + .58 * s)
    ic.paint(spine, LEATH, outline=False)
    ic.paint(poly(mask(), star_pts(x + .04 * s, y - .04 * s, .26 * s, .45, 4, -90)), sigil)


def staff(ic, ang, ramp=WOOD, s=1.0, cx=0, cy=0, head=SAPPH, glow=(120, 180, 255), crook=False):
    shaft = poly(mask(), [(x + cx, y + cy) for x, y in rot([(-.05 * s, -.45 * s), (.05 * s, -.45 * s), (.05 * s, .85 * s), (-.05 * s, .85 * s)], ang)])
    ic.paint(shaft, ramp)
    hx, hy = rot([(0, -.6 * s)], ang)[0]
    if crook:
        ic.paint(arc(mask(), hx + cx, hy + cy, .2 * s, 180, 40, .09 * s), GOLD)
    orb(ic, hx + cx, hy + cy, .2 * s, head, glow)


def shield(ic, ramp, s=1.0, cx=0, cy=0, boss=GOLD):
    pts = [(-.6, -.62), (0, -.76), (.6, -.62), (.56, .02), (.32, .48), (0, .76), (-.32, .48), (-.56, .02)]
    m = poly(mask(), [(x * s + cx, y * s + cy) for x, y in pts])
    ic.paint(m, ramp)
    inner = poly(mask(), [(x * s * .72 + cx, y * s * .72 + cy) for x, y in pts])
    ic.img.paste(Image.new("RGBA", (S, S), (0, 0, 0, 60)), (0, 0), minus(m, inner))
    return m


def vest(ic, ramp, trim=STEEL, chain=False):
    body = poly(mask(), [(-.36, -.62), (-.14, -.5), (.14, -.5), (.36, -.62), (.66, -.36), (.52, -.12), (.46, .64),
                         (-.46, .64), (-.52, -.12), (-.66, -.36)])
    neck = poly(mask(), [(-.16, -.52), (.16, -.52), (0, -.24)])
    m = minus(body, neck)
    ic.paint(m, ramp)
    if chain:
        rings = mask()
        for row in range(6):
            for col in range(6):
                x, y = -.36 + col * .145 + (row % 2) * .07, -.18 + row * .14
                circ(rings, x, y, .05, .018)
        ic.img.paste(Image.new("RGBA", (S, S), trim[1] + (200,)), (0, 0), ImageChops.multiply(rings, m))
    ic.paint(rect(mask(), -.47, .48, .47, .6), trim, outline=False)


def cape(ic, ramp, clasp=GOLD):
    m = poly(mask(), [(-.3, -.6), (.3, -.6), (.62, .62), (.3, .5), (0, .66), (-.3, .5), (-.62, .62)])
    ic.paint(m, ramp)
    for x in (-.2, .2):
        line(fold := mask(), [(x * .6, -.5), (x * 1.6, .55)], .025)
        ic.img.paste(Image.new("RGBA", (S, S), (0, 0, 0, 90)), (0, 0), fold)
    gem(ic, 0, -.56, .13, clasp)


def wings(ic, ramp, x=0, y=0, s=1.0):
    for side in (-1, 1):
        top = poly(mask(), [(x, y), (x + side * .7 * s, y - .58 * s), (x + side * .78 * s, y - .1 * s), (x + side * .2 * s, y + .06 * s)])
        low = poly(mask(), [(x, y + .04 * s), (x + side * .54 * s, y + .2 * s), (x + side * .4 * s, y + .58 * s)])
        ic.paint(top, ramp)
        ic.paint(low, ramp)


def belt(ic, ramp, buckle=GOLD):
    band = poly(mask(), [(-.82, -.22), (.82, -.22), (.82, .22), (-.82, .22)])
    ic.paint(band, ramp)
    for x in (-.55, -.3, .3, .55):
        ic.paint(circ(mask(), x, 0, .05), STEEL, outline=False)
    b = minus(rect(mask(), -.26, -.34, .26, .34, .06), rect(mask(), -.14, -.2, .14, .2))
    ic.paint(b, buckle)


def boot(ic, ramp, trim=GOLD, wing=None):
    m = poly(mask(), [(-.38, -.66), (.18, -.66), (.2, .1), (.36, .24), (.68, .32), (.74, .62), (-.46, .62), (-.42, .2)])
    if wing:
        wings_m = poly(mask(), [(-.36, -.4), (-.8, -.66), (-.72, -.36), (-.86, -.24), (-.4, -.16)])
        ic.paint(wings_m, wing)
    ic.paint(m, ramp)
    ic.paint(rect(mask(), -.42, -.7, .22, -.52, .03), trim, outline=False)
    ic.paint(rect(mask(), -.5, .52, .78, .66, .04), LEATH, outline=False)


def flame(ic, x, y, s, ramp=FIRE, glow=(255, 140, 40)):
    m = poly(mask(), [(x, y - .7 * s), (x + .34 * s, y - .1 * s), (x + .38 * s, y + .3 * s), (x, y + .5 * s), (x - .38 * s, y + .3 * s),
                      (x - .34 * s, y - .1 * s), (x - .12 * s, y - .32 * s)])
    ic.glow(m, glow, 22, 1.1)
    ic.paint(m, ramp, outline=False)
    core = poly(mask(), [(x, y - .2 * s), (x + .16 * s, y + .2 * s), (x, y + .4 * s), (x - .16 * s, y + .2 * s)])
    ic.img.paste(Image.new("RGBA", (S, S), (255, 255, 230, 255)), (0, 0), core)


def heart(ic, ramp, x=0, y=0, s=1.0, glow=None):
    m = union(circ(mask(), x - .26 * s, y - .18 * s, .3 * s), circ(mask(), x + .26 * s, y - .18 * s, .3 * s),
              poly(mask(), [(x - .54 * s, y - .08 * s), (x + .54 * s, y - .08 * s), (x, y + .62 * s)]))
    if glow:
        ic.glow(m, glow, 20, 1.0)
    ic.paint(m, ramp)


def crescent(ic, x, y, r, ramp, glow=None):
    m = minus(circ(mask(), x, y, r), circ(mask(), x + r * .45, y - r * .25, r * .85))
    if glow:
        ic.glow(m, glow, 18, 1.1)
    ic.paint(m, ramp)


# ---------------------------------------------------------------- items

def paint(n, role):
    ic = Icon(role)
    if n == 1:      # Long Sword
        sword(ic, 35, 1.0)
    elif n == 2:    # Amplifying Tome
        book(ic, CLOTH_BLUE, sigil=AMETH)
    elif n == 3:    # Ruby Crystal
        gem(ic, 0, 0, .58, RUBY, 6, (255, 70, 90))
    elif n == 4:    # Cloth Armor
        vest(ic, ((240, 226, 200), (190, 166, 128), (100, 82, 60)), LEATH)
    elif n == 5:    # Null-Magic Mantle
        cape(ic, ((180, 160, 255), (100, 70, 190), (40, 20, 90)), SAPPH)
    elif n == 6:    # Dagger
        sword(ic, -35, .72, -.02, .05, width=.1, length=.7)
    elif n == 7:    # Sapphire Crystal
        gem(ic, 0, 0, .58, SAPPH, 4, (90, 150, 255))
    elif n == 8:    # Faerie Charm
        wings(ic, ((230, 255, 240), (130, 230, 190), (40, 120, 100)), 0, 0, 1)
        orb(ic, 0, 0, .16, EMER, (150, 255, 200))
    elif n == 9:    # Vampiric Scepter
        staff(ic, 30, ((150, 60, 70), (90, 20, 30), (40, 6, 12)), 1, head=RUBY, glow=(255, 60, 80))
    elif n == 10:   # B. F. Sword
        sword(ic, 40, 1.15, .02, .02, width=.19, length=.86)
    elif n == 11:   # Needlessly Large Rod
        staff(ic, 25, WOOD, 1.2, .05, .05, head=AMETH, glow=(200, 120, 255))
    elif n == 12:   # Giant's Belt
        belt(ic, LEATH)
    elif n == 13:   # Chain Vest
        vest(ic, ((200, 210, 226), (120, 132, 156), (52, 60, 80)), STEEL, chain=True)
    elif n == 14:   # Cloak of Agility
        cape(ic, ((255, 230, 150), (220, 150, 50), (110, 60, 10)), RUBY)
    elif n == 15:   # Blasting Wand
        staff(ic, 35, WOOD, .85, 0, .05, head=FIRE, glow=(255, 160, 60))
    elif n == 16:   # Pickaxe
        head = arc(mask(), .05, -.05, .62, 200, 340, .16)
        handle = line(mask(), [(-.42, .66), (.18, -.5)], .11)
        ic.paint(handle, WOOD)
        ic.paint(head, STEEL)
    elif n == 17:   # Infinity Edge
        sword(ic, 0, 1.08, 0, .02, GOLD, RUBY, width=.17, length=.84, glow=(255, 200, 90))
        gem(ic, 0, .26, .1, RUBY)
        ic.sparkle(.42, -.5, .16)
    elif n == 18:   # The Bloodthirster
        sword(ic, 25, 1.05, 0, 0, ((255, 210, 210), (210, 60, 70), (90, 10, 20)), GOLD, width=.16, glow=(255, 40, 60))
        for x, y in ((.4, .3), (.52, .48)):
            ic.paint(circ(mask(), x, y, .06), RUBY)
    elif n == 19:   # Kraken Slayer
        hook = arc(mask(), 0, 0, .58, 120, 420, .14)
        ic.glow(hook, (90, 220, 255), 16, .9)
        ic.paint(hook, ((210, 250, 255), (60, 180, 200), (10, 70, 90)))
        for a in (0, 120, 240):
            x, y = .58 * math.cos(math.radians(a + 120)), .58 * math.sin(math.radians(a + 120))
            ic.paint(poly(mask(), star_pts(x, y, .16, .4, 3, a + 30)), STEEL)
    elif n == 20:   # Black Cleaver
        ic.paint(line(mask(), [(-.5, .74), (.3, -.62)], .1), WOOD)
        head = poly(mask(), [(.02, -.5), (.4, -.28), (.62, .18), (.46, .3), (.1, .02), (-.14, -.12)])
        ic.glow(head, (200, 30, 40), 14, .8)
        ic.paint(head, ((120, 120, 140), (40, 40, 52), (10, 10, 16)))
        ic.paint(poly(mask(), [(.36, -.12), (.52, .16), (.44, .2), (.28, -.04)]), RUBY, outline=False)
    elif n == 21:   # Trinity Force
        ring = circ(mask(), 0, .02, .5, .1)
        ic.glow(ring, (255, 210, 120), 16, .8)
        ic.paint(ring, GOLD)
        for a, ramp in zip((-90, 30, 150), (GOLD, SAPPH, RUBY)):
            x, y = .5 * math.cos(math.radians(a)), .02 + .5 * math.sin(math.radians(a))
            gem(ic, x, y, .2, ramp, 4, ramp[1])
    elif n == 22:   # Lord Dominik's Regards
        sword(ic, 90, 1.05, 0, -.1, STEEL, LEATH, width=.12, length=.86)
        ic.paint(shield(ic, ((255, 230, 230), (220, 210, 210), (120, 110, 110)), .36, .45, .4), RUBY, outline=False)
    elif n == 23:   # Youmuu's Ghostblade
        b = blade(-30, 1.05, 0, 0, .1, .86)
        ic.glow(b, (90, 255, 210), 22, 1.2)
        ic.paint(b, ((220, 255, 245), (90, 220, 190), (20, 90, 80)))
        ic.paint(hilt(-30, 1.05, 0, 0, .34), ((180, 180, 200), (60, 60, 80), (20, 20, 30)))
    elif n == 24:   # Death's Dance
        for a in (35, -35):
            b = blade(a, 1.0, 0, 0, .09, .84)
            ic.glow(b, (220, 60, 255), 12, .6)
            ic.paint(b, ((255, 220, 255), (200, 120, 220), (70, 20, 90)))
        ic.paint(circ(mask(), 0, .12, .12), RUBY)
    elif n == 25:   # Blade of the Ruined King
        b = blade(20, 1.05, 0, 0, .13, .86)
        ic.glow(b, (80, 255, 200), 20, 1.1)
        ic.paint(b, ((200, 255, 240), (60, 200, 170), (10, 70, 60)))
        ic.paint(hilt(20, 1.05, 0, 0, .44), ((140, 150, 140), (60, 70, 60), (20, 24, 20)))
    elif n == 26:   # Sterak's Gage
        fist = rect(mask(), -.42, -.3, .42, .4, .14)
        ic.glow(fist, (255, 200, 100), 20, .8)
        ic.paint(fist, ((255, 210, 170), (190, 120, 80), (90, 50, 30)))
        for x in (-.28, -.09, .1, .29):
            ic.paint(rect(mask(), x - .08, -.48, x + .08, -.2, .06), ((255, 210, 170), (190, 120, 80), (90, 50, 30)))
        ic.paint(rect(mask(), -.44, .3, .44, .5, .04), GOLD)
    elif n == 27:   # Rabadon's Deathcap
        hat = poly(mask(), [(-.7, .42), (.7, .42), (.36, .2), (.28, -.2), (.5, -.72), (-.06, -.36), (-.3, .2)])
        ic.glow(hat, (180, 110, 255), 18, .9)
        ic.paint(hat, ((210, 160, 255), (110, 50, 200), (40, 14, 90)))
        ic.paint(rect(mask(), -.4, .14, .4, .3, .04), GOLD, outline=False)
        ic.sparkle(-.4, -.4, .14)
        ic.sparkle(.6, .0, .1)
    elif n == 28:   # Luden's Companion
        for i, (x, y) in enumerate(((-.36, .3), (.36, .3), (0, -.3))):
            orb(ic, x, y, .26, ((210, 240, 255), (80, 150, 255), (20, 40, 140)), (100, 180, 255))
    elif n == 29:   # Zhonya's Hourglass
        frame = union(rect(mask(), -.5, -.72, .5, -.58, .03), rect(mask(), -.5, .58, .5, .72, .03),
                      line(mask(), [(-.42, -.6), (-.42, .6)], .06), line(mask(), [(.42, -.6), (.42, .6)], .06))
        glass = poly(mask(), [(-.32, -.56), (.32, -.56), (.04, 0), (.32, .56), (-.32, .56), (-.04, 0)])
        ic.glow(glass, (255, 210, 90), 16, .9)
        ic.paint(glass, ((255, 255, 230), (255, 220, 120), (190, 130, 40)))
        ic.paint(frame, GOLD)
    elif n == 30:   # Void Staff
        staff(ic, 0, ((150, 110, 190), (70, 40, 110), (24, 10, 44)), 1.05, 0, .05, head=VOID, glow=(190, 60, 255))
        ic.paint(arc(mask(), 0, -.58, .34, 200, 340, .06), AMETH, outline=False)
    elif n == 31:   # Liandry's Torment
        mask_face = poly(mask(), [(-.46, -.56), (.46, -.56), (.5, .1), (0, .66), (-.5, .1)])
        ic.glow(mask_face, (255, 120, 40), 22, 1.0)
        ic.paint(mask_face, ((255, 240, 220), (220, 200, 180), (120, 100, 90)))
        for x in (-.2, .2):
            eye = poly(mask(), [(x - .14, -.14), (x + .14, -.14), (x, .02)])
            ic.img.paste(Image.new("RGBA", (S, S), (255, 110, 30, 255)), (0, 0), eye)
    elif n == 32:   # Rylai's Crystal Scepter
        staff(ic, 20, ((230, 240, 255), (150, 180, 220), (60, 80, 120)), 1.05, head=ICE, glow=(160, 230, 255))
        ic.paint(poly(mask(), star_pts(-.42, -.38, .16, .3, 6)), ICE, outline=False)
    elif n == 33:   # Shadowflame
        flame(ic, 0, .1, 1.15, ((255, 220, 255), (200, 60, 255), (60, 10, 120)), (170, 60, 255))
    elif n == 34:   # Archangel's Staff
        wings(ic, ((255, 255, 255), (200, 220, 255), (100, 120, 170)), 0, -.48, .7)
        staff(ic, 0, GOLD, 1.0, 0, .1, head=SAPPH, glow=(140, 200, 255))
    elif n == 35:   # Malignance
        crescent(ic, 0, 0, .6, ((255, 200, 200), (220, 40, 80), (90, 6, 30)), (255, 50, 90))
        ic.sparkle(.32, -.1, .14, (255, 200, 200))
    elif n == 36:   # Nashor's Tooth
        tooth = poly(mask(), [(-.34, -.6), (.34, -.6), (.2, .1), (0, .72), (-.2, .1)])
        ic.glow(tooth, (200, 100, 255), 16, .9)
        ic.paint(tooth, BONE)
        ic.paint(rect(mask(), -.4, -.68, .4, -.48, .05), AMETH)
    elif n == 37:   # Sunfire Aegis
        shield(ic, GOLD, .95)
        flame(ic, 0, .05, .6)
    elif n == 38:   # Thornmail
        vest(ic, ((150, 190, 150), (70, 110, 70), (20, 44, 24)), STEEL)
        for x, y, a in ((-.5, -.2, 180), (.5, -.2, 0), (-.46, .3, 180), (.46, .3, 0), (0, .1, -90)):
            ic.paint(poly(mask(), rot([(x, y - .07), (x + .26, y), (x, y + .07)], a - (0 if a in (0, 180) else 0), x, y)), BONE)
    elif n == 39:   # Warmog's Armor
        vest(ic, ((140, 230, 140), (50, 150, 70), (10, 60, 24)), GOLD)
        heart(ic, RUBY, 0, -.05, .4, (255, 80, 80))
    elif n == 40:   # Heartsteel
        heart(ic, ((240, 250, 255), (150, 170, 200), (60, 70, 100)), 0, 0, 1.0)
        heart(ic, RUBY, 0, .02, .5, (255, 60, 80))
    elif n == 41:   # Randuin's Omen
        m = circ(mask(), 0, 0, .66)
        ic.paint(m, ((230, 220, 200), (160, 140, 110), (70, 60, 40)))
        ic.paint(circ(mask(), 0, 0, .24), GOLD)
        for a in range(0, 360, 45):
            x, y = .46 * math.cos(math.radians(a)), .46 * math.sin(math.radians(a))
            ic.paint(circ(mask(), x, y, .06), STEEL, outline=False)
    elif n == 42:   # Force of Nature
        leaf = poly(mask(), [(0, -.74), (.46, -.2), (.36, .34), (0, .7), (-.36, .34), (-.46, -.2)])
        ic.glow(leaf, (120, 255, 140), 18, .9)
        ic.paint(leaf, LEAF)
        ic.img.paste(Image.new("RGBA", (S, S), (30, 80, 30, 255)), (0, 0), line(mask(), [(0, -.6), (0, .6)], .04))
    elif n == 43:   # Spirit Visage
        face = poly(mask(), [(-.44, -.6), (.44, -.6), (.54, .0), (.26, .62), (-.26, .62), (-.54, 0)])
        ic.glow(face, (120, 255, 220), 20, 1.0)
        ic.paint(face, ((200, 255, 240), (90, 200, 190), (20, 80, 90)))
        for x in (-.2, .2):
            ic.img.paste(Image.new("RGBA", (S, S), (230, 255, 255, 255)), (0, 0), circ(mask(), x, -.12, .08))
    elif n == 44:   # Frozen Heart
        m = poly(mask(), star_pts(0, 0, .72, .38, 6, -90))
        ic.glow(m, (150, 220, 255), 18, 1.0)
        ic.paint(m, ICE)
        heart(ic, SAPPH, 0, 0, .34)
    elif n == 45:   # Jak'Sho, The Protean
        shield(ic, ((220, 200, 255), (120, 90, 200), (40, 24, 90)), .95)
        for i, ramp in enumerate((RUBY, SAPPH, EMER)):
            gem(ic, -.26 + i * .26, -.05, .12, ramp)
    elif n == 46:   # Iceborn Gauntlet
        fist = union(rect(mask(), -.44, -.36, .44, .44, .14), rect(mask(), -.3, .36, .3, .72, .06))
        ic.glow(fist, (150, 220, 255), 18, .9)
        ic.paint(fist, ICE)
        ic.paint(rect(mask(), -.44, -.06, .44, .08), STEEL, outline=False)
    elif n == 47:   # Moonstone Renewer
        crescent(ic, -.05, 0, .62, ((240, 255, 255), (170, 220, 240), (60, 110, 150)), (160, 230, 255))
        gem(ic, .3, .2, .16, EMER, 6, (120, 255, 180))
    elif n == 48:   # Redemption
        ring = circ(mask(), 0, -.1, .52, .1)
        ic.glow(ring, (255, 230, 140), 22, 1.0)
        ic.paint(ring, GOLD)
        ic.paint(poly(mask(), [(-.06, -.4), (.06, -.4), (.06, .74), (-.06, .74)]), GOLD)
        ic.paint(poly(mask(), [(-.32, .28), (.32, .28), (.32, .38), (-.32, .38)]), GOLD)
    elif n == 49:   # Mikael's Blessing
        cup = union(poly(mask(), [(-.5, -.5), (.5, -.5), (.32, .02), (-.32, .02)]), rect(mask(), -.07, 0, .07, .5),
                    rect(mask(), -.34, .48, .34, .62, .04))
        ic.glow(cup, (180, 255, 230), 18, .9)
        ic.paint(cup, ((240, 255, 250), (180, 220, 210), (80, 120, 120)))
        ic.paint(rect(mask(), -.44, -.5, .44, -.4, .03), EMER, outline=False)
    elif n == 50:   # Locket of the Iron Solari
        circle = circ(mask(), 0, .05, .56)
        ic.paint(circle, GOLD)
        ic.paint(poly(mask(), star_pts(0, .05, .38, .5, 8)), ((255, 255, 230), (255, 210, 90), (180, 110, 20)), outline=False)
        ic.paint(arc(mask(), 0, -.56, .16, 180, 360, .06), GOLD)
    elif n == 51:   # Ardent Censer
        bowl = union(poly(mask(), [(-.48, -.06), (.48, -.06), (.3, .42), (-.3, .42)]), rect(mask(), -.24, .4, .24, .54, .04))
        ic.paint(bowl, GOLD)
        flame(ic, 0, -.32, .55, ((255, 240, 255), (255, 120, 200), (160, 30, 120)), (255, 110, 200))
    elif n == 52:   # Staff of Flowing Water
        staff(ic, 15, ((200, 240, 255), (80, 170, 210), (20, 70, 100)), 1.0, head=((220, 255, 255), (90, 220, 240), (20, 100, 140)), glow=(100, 230, 255))
        ic.paint(arc(mask(), .1, .2, .42, 200, 330, .07), ((220, 255, 255), (90, 220, 240), (20, 100, 140)), outline=False)
    elif n == 53:   # Knight's Vow
        shield(ic, CLOTH_BLUE, .95)
        sword(ic, 0, .6, 0, 0)
    elif n == 54:   # Zeke's Convergence
        m = union(circ(mask(), -.24, 0, .38, .1), circ(mask(), .24, 0, .38, .1))
        ic.glow(m, (255, 180, 90), 16, .9)
        ic.paint(m, GOLD)
        ic.sparkle(0, 0, .2, (255, 230, 160))
    elif n == 55:   # Shurelya's Battlesong
        horn = poly(mask(), [(-.62, .1), (.2, -.5), (.54, -.66), (.6, -.36), (.34, -.2), (-.5, .42)])
        ic.paint(horn, BONE)
        ic.paint(rect(mask(), -.6, .02, -.46, .48, .04), GOLD)
        for i in range(3):
            ic.paint(arc(mask(), .44, -.48, .2 + i * .14, 300, 380, .04), EMER, outline=False)
    elif n == 56:   # Echoes of Helia
        for x, y in ((-.3, .26), (.3, .26), (0, -.28)):
            m = poly(mask(), [(x, y - .3), (x + .2, y), (x, y + .3), (x - .2, y)])
            ic.glow(m, (120, 255, 200), 14, .9)
            ic.paint(m, EMER)
    elif n == 57:   # Boots
        boot(ic, LEATH, LEATH)
    elif n == 58:   # Berserker's Greaves
        boot(ic, ((255, 190, 150), (200, 80, 50), (90, 20, 10)), STEEL)
        sword(ic, 45, .45, .45, -.45, width=.09, length=.7)
    elif n == 59:   # Plated Steelcaps
        boot(ic, ((230, 236, 248), (150, 164, 190), (58, 66, 84)), STEEL)
        for y in (-.36, -.1):
            ic.paint(rect(mask(), -.36, y, .16, y + .14, .03), STEEL)
    elif n == 60:   # Mercury's Treads
        boot(ic, ((180, 190, 255), (90, 90, 200), (30, 30, 90)), GOLD, wing=((255, 255, 255), (200, 210, 240), (110, 120, 160)))
    elif n == 61:   # Sorcerer's Shoes
        boot(ic, ((230, 190, 255), (140, 70, 220), (50, 20, 100)), GOLD)
        ic.sparkle(.48, -.3, .18, (230, 200, 255))
    elif n == 62:   # Ionian Boots of Lucidity
        boot(ic, ((210, 250, 255), (80, 190, 210), (20, 80, 100)), GOLD)
        crescent(ic, .45, -.4, .22, GOLD)
    legendary = 17 <= n <= 56
    return ic.finish(role, legendary)


def role(n):
    return 0 if n <= 16 else 1 if n <= 26 else 2 if n <= 36 else 3 if n <= 46 else 4 if n <= 56 else 5


def main():
    sheet = Image.new("RGBA", (CELL * 8, CELL * 8), (0, 0, 0, 0))
    for n in range(1, 63):
        cell = n - 1
        sheet.paste(paint(n, role(n)), ((cell % 8) * CELL, (cell // 8) * CELL))
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    sheet.save(OUT)
    print("wrote", OUT)


if __name__ == "__main__":
    main()
