"""Paint the tileable Mayhem forest floor textures.

Run from the project root:  python3 Authoring/Aram/ForestFloor.py
Writes Assets/ChudSelect/Frontend/Resources/Aram/Floor/{Grass,Path,Slabs,Bank}.png,
1024 x 1024 RGBA each. RGB is a hand-painted albedo (sRGB) with soft baked light.
Alpha is height (0 low, 255 high) for height blending and normals.

Art direction: a muted, painterly MOBA lane. Olive grass laid in with broad
directional brush strokes, grey-olive packed earth with fine cracks, and angular
worn stone slabs with lit top edges and dark joints. Low saturation and low
contrast so champions and effects read on top. Everything is generated here
from noise and simple shapes and every texture wraps seamlessly.
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

N = 1024
OUT = os.path.join("Assets", "ChudSelect", "Frontend", "Resources", "Aram", "Floor")
rng = np.random.default_rng(20261221)


def rgb8(*c):
    return np.array(c, np.float32) / 255


def fnoise(scale, power=2.0, stretch=1.0, angle=0.0):
    """Periodic fractal noise in [0,1]. Stretch > 1 makes brush-like streaks."""
    white = rng.standard_normal((N, N))
    f = np.fft.fftfreq(N)
    fx, fy = np.meshgrid(f, f)
    ca, sa = math.cos(angle), math.sin(angle)
    u, v = fx * ca + fy * sa, -fx * sa + fy * ca
    k = np.sqrt((u * stretch) ** 2 + (v / stretch) ** 2) * N / scale
    amp = 1 / (1 + k ** power)
    amp[0, 0] = 0
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * amp))
    out -= out.min()
    return out / out.max()


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    t = np.asarray(t)
    if t.ndim == 2:
        t = t[..., None]
    return np.asarray(a) * (1 - t) + np.asarray(b) * t


def wrap_draw(img, fn, x, y, r):
    """Call fn(draw, x, y) at every wrapped copy that touches the tile."""
    d = ImageDraw.Draw(img, "RGBA")
    for ox in (-N, 0, N):
        for oy in (-N, 0, N):
            if -r < x + ox < N + r and -r < y + oy < N + r:
                fn(d, x + ox, y + oy)


def to_img(rgb):
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB")


def arr(img):
    return np.asarray(img, np.float32) / 255


def wrap_blur(a, radius):
    """Gaussian blur that wraps around the tile edges."""
    big = np.tile(a, (3, 3)) if a.ndim == 2 else np.tile(a, (3, 3, 1))
    mode = "L" if a.ndim == 2 else "RGB"
    im = Image.fromarray((np.clip(big, 0, 1) * 255).astype(np.uint8), mode).filter(ImageFilter.GaussianBlur(radius))
    return arr(im)[N:2 * N, N:2 * N]


def bake(rgb, height, strength=1.0, ao=.6):
    """Soft top-left key light and cavity occlusion, painted into the albedo."""
    gy, gx = np.gradient(height)
    shade = 1 + strength * (gx + gy) * -5
    cavity = np.clip(1 - (wrap_blur(height, 8) - height) * 3.5 * ao, .55, 1.06)
    return rgb * np.clip(shade, .6, 1.3)[..., None] * cavity[..., None]


def brush(rgb, amount=.5):
    """Smear fine noise into soft paint patches."""
    im = to_img(rgb).filter(ImageFilter.ModeFilter(5)).filter(ImageFilter.SMOOTH_MORE)
    return mix(rgb, arr(im), amount)


def save(name, rgb, height):
    os.makedirs(OUT, exist_ok=True)
    img = to_img(rgb).convert("RGBA")
    img.putalpha(Image.fromarray((np.clip(height, 0, 1) * 255).astype(np.uint8), "L"))
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


def cracks(img, count, colour, length=(4, 10), step=10, width=2):
    for _ in range(count):
        x, y = rng.uniform(0, N, 2)
        pts = [(x, y)]
        a = rng.uniform(0, 2 * math.pi)
        for _ in range(rng.integers(*length)):
            a += rng.normal(0, .55)
            x, y = x + math.cos(a) * step, y + math.sin(a) * step
            pts.append((x, y))
            if rng.uniform() < .15:   # short branch
                b = a + rng.choice([-1, 1]) * rng.uniform(.6, 1.2)
                pb = [(x, y), (x + math.cos(b) * step * 1.4, y + math.sin(b) * step * 1.4)]

                def branch(d, sx, sy, p=pb):
                    ox, oy = sx - p[0][0], sy - p[0][1]
                    d.line([(u + ox, v + oy) for u, v in p], fill=colour, width=max(1, width - 1))
                wrap_draw(img, branch, pb[0][0], pb[0][1], 40)

        def line(d, sx, sy, p=pts):
            ox, oy = sx - p[0][0], sy - p[0][1]
            d.line([(u + ox, v + oy) for u, v in p], fill=colour, width=width, joint="curve")
        wrap_draw(img, line, pts[0][0], pts[0][1], 160)


# ------------------------------------------------------------------ grass

def grass():
    macro = fnoise(3, 2.4)
    streak = fnoise(22, 2.3, stretch=1.7, angle=.5)
    streak2 = fnoise(50, 2.1, stretch=1.9, angle=-.3)
    fine = fnoise(140, 1.6)
    dark = rgb8(38, 54, 28)
    mid = rgb8(58, 74, 33)
    light = rgb8(82, 94, 42)
    warm = rgb8(92, 90, 48)
    rgb = mix(dark, mid, ss(.25, .62, macro * .55 + streak * .45))
    rgb = mix(rgb, light, ss(.55, .85, streak * .6 + streak2 * .4) * .75)
    rgb = mix(rgb, warm, ss(.7, .9, macro * .7 + fine * .3) * .3)
    rgb = rgb * (.94 + .1 * fine)[..., None]
    img = to_img(rgb).convert("RGBA")
    # Small tufts: dark base, lighter tip, leaning with the brush direction.
    for _ in range(2600):
        x, y = rng.uniform(0, N, 2)
        tone = rng.uniform(0, 1)
        base = tuple(int(255 * c) for c in mix(dark * .85, mid, tone))
        tip = tuple(int(255 * c) for c in mix(mid, light * 1.1, tone))
        blades = [(rng.normal(-.5, .35), rng.uniform(6, 13)) for _ in range(rng.integers(2, 5))]

        def tuft(d, sx, sy, blades=blades, base=base, tip=tip):
            for a, l in blades:
                ex, ey = sx + math.sin(a) * l, sy - math.cos(a) * l
                d.line([(sx, sy), ((sx + ex) / 2, (sy + ey) / 2)], fill=base + (120,), width=2)
                d.line([((sx + ex) / 2, (sy + ey) / 2), (ex, ey)], fill=tip + (110,), width=1)
        wrap_draw(img, tuft, x, y, 20)
    # A few tiny pale-blue blossoms, very rare.
    for _ in range(14):
        x, y = rng.uniform(0, N, 2)

        def bloom(d, sx, sy):
            for k in range(4):
                a = k * math.pi / 2 + .3
                d.ellipse([sx + math.cos(a) * 2.4 - 1.8, sy + math.sin(a) * 2.4 - 1.8,
                           sx + math.cos(a) * 2.4 + 1.8, sy + math.sin(a) * 2.4 + 1.8], fill=(104, 124, 136, 160))
        wrap_draw(img, bloom, x, y, 8)
    rgb = brush(arr(img.convert("RGB")), .35)
    h = .35 + .35 * streak + .2 * fine
    rgb = bake(rgb, h, .5, .5)
    save("Grass", rgb, h)


# ------------------------------------------------------------------ earth path

def path():
    macro = fnoise(4, 2.3)
    smear = fnoise(14, 2.3, stretch=1.3, angle=1.1)
    fine = fnoise(120, 1.5)
    damp = rgb8(52, 50, 36)
    earth = rgb8(68, 66, 46)
    dust = rgb8(86, 82, 60)
    rgb = mix(damp, earth, ss(.25, .6, macro * .5 + smear * .5))
    rgb = mix(rgb, dust, ss(.6, .88, smear * .7 + fine * .3) * .6)
    rgb = rgb * (.94 + .1 * fine)[..., None]
    img = to_img(rgb).convert("RGBA")
    cracks(img, 30, (52, 48, 34, 130), step=11, width=1)
    # Small loose stones, muted and low.
    for _ in range(260):
        x, y = rng.uniform(0, N, 2)
        r = rng.uniform(2, 5)
        t = rng.uniform(.75, 1.15)
        col = tuple(int(min(255, c * t)) for c in (96, 98, 82))

        def stone(d, sx, sy, r=r, col=col):
            d.polygon([(sx - r, sy), (sx - r * .3, sy - r * .8), (sx + r, sy - r * .3), (sx + r * .6, sy + r * .6), (sx - r * .4, sy + r * .7)], fill=col + (230,))
            d.line([(sx - r, sy), (sx - r * .3, sy - r * .8), (sx + r, sy - r * .3)], fill=(130, 132, 112, 200), width=1)
        wrap_draw(img, stone, x, y, 8)
    rgb = brush(arr(img.convert("RGB")), .3)
    h = .3 + .3 * smear + .15 * fine
    rgb = bake(rgb, h, .6, .5)
    save("Path", rgb, h)


# ------------------------------------------------------------------ stone slabs

def slabs():
    """Angular worn slabs laid in staggered courses with chamfered corners."""
    fine = fnoise(110, 1.5)
    smear = fnoise(20, 2.0, stretch=2.0, angle=.4)
    moss_noise = fnoise(8, 2.2)
    joint = rgb8(40, 42, 32)
    base = mix(joint, rgb8(54, 54, 40), smear)
    # Irregular angular flagstones: Voronoi cells of a jittered grid, inset by a
    # joint whose width wobbles, so no two slabs line up into courses.
    cells = 8
    pts = []
    for gy_ in range(cells):
        for gx_ in range(cells):
            pts.append(((gx_ + .5 + rng.uniform(-.38, .38)) * N / cells, (gy_ + .5 + rng.uniform(-.38, .38)) * N / cells))
    pts = np.array(pts)
    ys, xs = np.mgrid[0:N, 0:N].astype(np.float32)
    d1 = np.full((N, N), 1e9, np.float32)
    d2 = np.full((N, N), 1e9, np.float32)
    ident = np.zeros((N, N), np.int32)
    ident2 = np.zeros((N, N), np.int32)
    for i, (px, py) in enumerate(pts):
        dx = np.abs(xs - px); dx = np.minimum(dx, N - dx)
        dy = np.abs(ys - py); dy = np.minimum(dy, N - dy)
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < d1
        second = ~closer & (d < d2)
        ident2 = np.where(closer, ident, np.where(second, i, ident2))
        d2 = np.where(closer, d1, np.where(second, d, d2))
        ident = np.where(closer, i, ident)
        d1 = np.where(closer, d, d1)
    # Merge some neighbouring cells into big slabs: a cell joins a random neighbour.
    label = np.arange(len(pts))
    for i in range(len(pts)):
        if rng.uniform() < .35:
            gx_, gy_ = i % cells, i // cells
            nx, ny = (gx_ + rng.choice([-1, 0, 1])) % cells, (gy_ + rng.choice([-1, 0, 1])) % cells
            label[i] = label[ny * cells + nx]
    for _ in range(4):
        label = label[label]
    lab1, lab2 = label[ident], label[ident2]
    edge = (d2 - d1) * .5
    gap = 2.6 + 3.0 * fnoise(30, 2.0)
    present = rng.uniform(0, 1, len(pts)) > .06
    mask = Image.fromarray((((edge > gap) | (lab1 == lab2)) & present[lab1]).astype(np.uint8) * 255, "L")
    tone_map = Image.fromarray((rng.uniform(.25, 1, len(pts))[lab1] * 255).astype(np.uint8), "L")
    m = arr(mask)
    tone = arr(tone_map)
    inner = wrap_blur(m, 5)          # rounded profile, high in the middle of a slab
    lightc = rgb8(84, 90, 72)
    darkc = rgb8(56, 62, 48)
    stone = mix(darkc, lightc, tone * .6 + smear * .25 + fine * .15)
    stone = stone * (.93 + .12 * fine)[..., None]
    # Lit top-left edge, shaded bottom-right edge, like painted bevels.
    gy, gx = np.gradient(inner)
    rim = np.clip(-(gx + gy) * 9, -1, 1)
    stone = stone * (1 + .28 * rim)[..., None]
    moss = ss(.55, .85, moss_noise) * (1 - inner) * .9
    stone = mix(stone, rgb8(52, 66, 32), moss * m)
    rgb = mix(base, stone, m)
    img = to_img(rgb).convert("RGBA")
    cracks(img, 60, (38, 40, 30, 200), length=(2, 6), step=9, width=1)
    rgb = brush(arr(img.convert("RGB")), .3)
    h = .15 + .7 * inner + .05 * fine
    rgb = bake(rgb, h, .4, .4)
    save("Slabs", rgb, h)


# ------------------------------------------------------------------ river bank

def bank():
    mid = fnoise(14, 2.0)
    fine = fnoise(90, 1.5)
    mud = mix(rgb8(52, 50, 38), rgb8(80, 76, 56), ss(.3, .75, mid * .7 + fine * .3))
    img = to_img(mud).convert("RGBA")
    hi = Image.fromarray((np.clip(.25 + .2 * mid, 0, 1) * 255).astype(np.uint8), "L")
    hd = ImageDraw.Draw(hi)
    for _ in range(420):
        x, y = rng.uniform(0, N, 2)
        r = rng.gamma(2.0, 4.5) + 4
        t = rng.uniform(.8, 1.25)
        col = tuple(int(min(255, c * t)) for c in (84, 88, 74))
        if rng.uniform() < .35:
            col = tuple(int(c * .85) for c in (64, 78, 44))
        a0 = rng.uniform(0, 6.3)
        sq = rng.uniform(.6, .9)
        pts = [(math.cos(a0 + k * 2 * math.pi / 7) * r * rng.uniform(.85, 1.1),
                math.sin(a0 + k * 2 * math.pi / 7) * r * sq * rng.uniform(.85, 1.1)) for k in range(7)]

        def stone(d, sx, sy, p=pts, col=col, r=r):
            d.polygon([(sx + u + 2, sy + v + 3) for u, v in p], fill=(28, 28, 22, 150))
            d.polygon([(sx + u, sy + v) for u, v in p], fill=col + (255,))
            top = sorted(p, key=lambda q: q[1])[:3]
            top = sorted(top, key=lambda q: q[0])
            d.line([(sx + u * .85, sy + v * .85) for u, v in top], fill=tuple(min(255, int(c * 1.3)) for c in col) + (160,), width=2)
        wrap_draw(img, stone, x, y, 40)
        hd.polygon([(x + u, y + v) for u, v in pts], fill=int(150 + 90 * min(1, r / 20)))
    h = np.asarray(hi.filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255
    rgb = brush(arr(img.convert("RGB")), .3)
    rgb = bake(rgb, h, .6, .6)
    save("Bank", rgb, h)


if __name__ == "__main__":
    grass()
    path()
    slabs()
    bank()
