"""Model and render the 62 ARAM shop item icons in Blender.

Run from the project root:
    blender -b -P Authoring/AramItems/IconsBlender.py -- Library/AramIcons
    python3 Authoring/AramItems/Icons.py Library/AramIcons

Each item is built from simple modelled parts (extruded outlines with bevels,
cylinders, spheres, low-poly gems, tori), lit with a warm key light and two
class-coloured rim lights, and rendered with Cycles on a transparent film.
Icons.py then composites every render on a dark glowing tile into the atlas.
All geometry and materials are original; no external artwork is used.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Euler

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "Library/AramIcons"
ONLY = [int(a) for a in sys.argv[sys.argv.index("--") + 2:]] if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 2 else None
SIZE = 320

RIM = [(0.6, 0.7, 0.9), (1.0, 0.45, 0.15), (0.65, 0.35, 1.0), (0.35, 0.65, 1.0), (0.35, 1.0, 0.65), (0.3, 0.9, 1.0)]


# ------------------------------------------------------------------ scene

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 96
    sc.cycles.use_denoising = False
    sc.render.resolution_x = sc.render.resolution_y = SIZE
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    names = [v.identifier for v in sc.view_settings.bl_rna.properties["view_transform"].enum_items]
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.exposure = -0.2
    for look in ("None",):
        try:
            sc.view_settings.look = look
            break
        except TypeError:
            pass
    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.022, 0.03, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.3
    sc.world = world
    cam = bpy.data.cameras.new("C")
    cam.type = "ORTHO"
    cam.ortho_scale = 2.35
    co = bpy.data.objects.new("C", cam)
    co.location = (0, 0, 10)
    sc.collection.objects.link(co)
    sc.camera = co
    return sc


def light(sc, kind, loc, energy, colour=(1, 1, 1), size=1.0, aim=(0, 0, 0)):
    ld = bpy.data.lights.new("L", kind)
    ld.energy = energy
    ld.color = colour
    if kind == "AREA":
        ld.size = size
    lo = bpy.data.objects.new("L", ld)
    lo.location = loc
    d = Vector(aim) - Vector(loc)
    lo.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.collection.objects.link(lo)


def lights(sc, role):
    rim = RIM[role]
    light(sc, "AREA", (-3, 3.5, 6), 520, (1.0, 0.9, 0.78), 2.5)     # warm key, upper left front
    light(sc, "AREA", (3.5, -1, 4), 50, (0.7, 0.8, 1.0), 4)         # faint cool fill
    light(sc, "AREA", (-4, -2, -2), 900, rim, 1.5)                 # rim, behind left
    light(sc, "AREA", (4, 3, -2), 800, rim, 1.5)                   # rim, behind right
    light(sc, "POINT", (0.6, 2.5, 3), 60, (1, 1, 1))              # small specular kicker


# ------------------------------------------------------------------ materials

MATS = {}


def mat(name, colour, metal=0.0, rough=0.5, emit=0.0, emit_colour=None, trans=0.0, coat=0.0):
    key = (name, colour, metal, rough, emit, emit_colour, trans)
    if key in MATS:
        return MATS[key]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*colour, 1)
    p.inputs["Metallic"].default_value = metal
    p.inputs["Roughness"].default_value = rough
    if metal < .5 and not trans:
        # Painted look: keep broad soft highlights from washing out the colour.
        for k in ("Specular IOR Level", "Specular"):
            if k in p.inputs:
                p.inputs[k].default_value = 0.18
                break
        p.inputs["Roughness"].default_value = max(rough, .55)
    for k in ("Transmission Weight", "Transmission"):
        if k in p.inputs:
            p.inputs[k].default_value = trans
            break
    for k in ("Coat Weight", "Clearcoat"):
        if k in p.inputs:
            p.inputs[k].default_value = coat
            break
    if emit:
        for k in ("Emission Color", "Emission"):
            if k in p.inputs:
                p.inputs[k].default_value = (*(emit_colour or colour), 1)
                break
        if "Emission Strength" in p.inputs:
            p.inputs["Emission Strength"].default_value = emit
    # Hand-made surface: a little colour drift and a fine bump on every material.
    nt = m.node_tree
    if emit or trans:
        MATS[key] = m
        return m
    tex = nt.nodes.new("ShaderNodeTexNoise")
    tex.inputs["Scale"].default_value = 3.5
    tex.inputs["Detail"].default_value = 6.0
    bump = nt.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.12 if metal > .5 else 0.2
    nt.links.new(tex.outputs["Fac"], bump.inputs["Height"])
    nt.links.new(bump.outputs["Normal"], p.inputs["Normal"])
    if True:
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].color = (*[c * .86 for c in colour], 1)
        ramp.color_ramp.elements[1].color = (*[min(1, c * 1.05) for c in colour], 1)
        nt.links.new(tex.outputs["Fac"], ramp.inputs["Fac"])
        nt.links.new(ramp.outputs["Color"], p.inputs["Base Color"])
    MATS[key] = m
    return m


def steel(): return mat("steel", (0.75, 0.78, 0.82), 1, 0.28)
def dark_steel(): return mat("dsteel", (0.18, 0.19, 0.22), 1, 0.35)
def gold(): return mat("gold", (1.0, 0.68, 0.28), 1, 0.25)
def bronze(): return mat("bronze", (0.62, 0.38, 0.18), 1, 0.35)
def wood(): return mat("wood", (0.32, 0.17, 0.08), 0, 0.6)
def leather(): return mat("leather", (0.28, 0.13, 0.06), 0, 0.55)
def bone(): return mat("bone", (0.85, 0.8, 0.66), 0, 0.45)
def cloth(c): return mat("cloth", c, 0, 0.7)
def gem(c, e=2.0): return mat("gem", c, 0, 0.06, min(e, 3) * .18, c, 0.55, 1)
def glow(c, e=8.0): return mat("glow", c, 0, 0.3, min(e, 10) * .35, c)
def lacquer(c): return mat("lacquer", c, 0.2, 0.38, 0, None, 0, 0.3)


# ------------------------------------------------------------------ geometry

def link(ob):
    bpy.context.scene.collection.objects.link(ob)
    return ob


def finish_obj(ob, material, bevel=0.0, segments=3, smooth=True):
    ob.data.materials.append(material)
    if bevel:
        mod = ob.modifiers.new("B", "BEVEL")
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = "ANGLE"
    if smooth:
        for poly in ob.data.polygons:
            poly.use_smooth = True
        if hasattr(ob.data, "use_auto_smooth"):
            ob.data.use_auto_smooth = True
            ob.data.auto_smooth_angle = math.radians(40)
    return ob


def slab(points, depth, material, bevel=0.03, z=0.0, pinch=0.0):
    """Extrude a 2D outline (list of (x, y)) into a slab of the given depth.
    pinch > 0 sharpens the outline edge toward a blade ridge."""
    me = bpy.data.meshes.new("S")
    bm = bmesh.new()
    front = [bm.verts.new((x, y, z + depth / 2)) for x, y in points]
    back = [bm.verts.new((x, y, z - depth / 2)) for x, y in points]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    n = len(points)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([front[i], front[j], back[j], back[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if pinch:
        cx = sum(p[0] for p in points) / n
        for v in front + back:
            pass
    bm.to_mesh(me)
    bm.free()
    ob = link(bpy.data.objects.new("S", me))
    return finish_obj(ob, material, bevel, 3, smooth=False)


def blade(length, width, material, tip=0.25, ridge=True, z=0.0, curve=0.0):
    """Double-edged blade along +Y with a diamond cross-section."""
    me = bpy.data.meshes.new("B")
    bm = bmesh.new()
    rows = 10
    ring = []
    for r in range(rows + 1):
        t = r / rows
        y = t * length
        w = width * (1 - max(0, (t - (1 - tip)) / tip) ** 1.2) if t > 1 - tip else width
        w = max(w, 0.002)
        x0 = curve * t * t
        th = 0.05 * max(w / width, 0.15)
        ring.append([bm.verts.new((x0 - w, y, z)), bm.verts.new((x0, y, z + th)), bm.verts.new((x0 + w, y, z)), bm.verts.new((x0, y, z - th))])
    for r in range(rows):
        a, b = ring[r], ring[r + 1]
        for k in range(4):
            bm.faces.new([a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]])
    bm.faces.new(list(reversed(ring[0])))
    bm.to_mesh(me)
    bm.free()
    ob = link(bpy.data.objects.new("B", me))
    return finish_obj(ob, material, 0, smooth=False)


def cyl(r, h, material, loc=(0, 0, 0), rot=(0, 0, 0), verts=24, r2=None, bevel=0.01):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, vertices=verts, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r2, depth=h, vertices=verts, location=loc, rotation=rot)
    return finish_obj(bpy.context.object, material, bevel, 2)


def ball(r, material, loc=(0, 0, 0), scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=loc, segments=32, ring_count=16)
    ob = bpy.context.object
    ob.scale = scale
    return finish_obj(ob, material)


def jewel(r, material, loc=(0, 0, 0), facets=1, scale=(1, 1, 0.7)):
    bpy.ops.mesh.primitive_ico_sphere_add(radius=r, subdivisions=facets, location=loc)
    ob = bpy.context.object
    ob.scale = scale
    return finish_obj(ob, material, smooth=False)


def ring(r, t, material, loc=(0, 0, 0), rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=t, location=loc, rotation=rot, major_segments=48, minor_segments=12)
    return finish_obj(bpy.context.object, material)


def box(sx, sy, sz, material, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.scale = (sx, sy, sz)
    bpy.ops.object.transform_apply(scale=True)
    return finish_obj(ob, material, bevel, 3, smooth=False)


def group(obs, loc=(0, 0, 0), rot=(0, 0, 0), scale=1.0):
    """Parent parts to an empty so the whole item can be posed."""
    e = link(bpy.data.objects.new("G", None))
    for o in obs:
        o.parent = e
    e.location = loc
    e.rotation_euler = Euler([math.radians(a) for a in rot])
    e.scale = (scale, scale, scale)
    return e


def circle(cx, cy, r, n=24, sq=1.0, a0=0.0):
    return [(cx + math.cos(a0 + 2 * math.pi * k / n) * r, cy + math.sin(a0 + 2 * math.pi * k / n) * r * sq) for k in range(n)]


def star(cx, cy, r, inner, n=5, a0=math.pi / 2):
    pts = []
    for k in range(2 * n):
        rr = r if k % 2 == 0 else r * inner
        a = a0 + k * math.pi / n
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    return pts


# ------------------------------------------------------------------ reusable items

def sword(length=1.5, width=0.13, metal=None, grip=None, guard=None, pommel=None, curve=0.0):
    parts = [blade(length, width, metal or steel(), curve=curve)]
    gw = width * 3.2
    parts.append(box(gw, 0.1, 0.12, guard or gold(), loc=(0, -0.02, 0)))
    parts.append(cyl(0.045, 0.38, grip or leather(), loc=(0, -0.26, 0), rot=(math.pi / 2, 0, 0)))
    parts.append(ball(0.07, pommel or gold(), loc=(0, -0.47, 0)))
    return parts


def staff(length=2.0, shaft=None, head=None, head_r=0.2, crown=None):
    parts = [cyl(0.045, length, shaft or wood(), loc=(0, 0, 0), rot=(math.pi / 2, 0, 0))]
    top = length / 2
    parts.append(ball(head_r, head or gem((0.2, 0.5, 1.0)), loc=(0, top + head_r * .8, 0)))
    if crown:
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            parts.append(cyl(0.025, 0.34, crown, loc=(math.cos(a) * head_r * .9, top + head_r * .5, math.sin(a) * head_r * .9),
                             rot=(0, -math.cos(a) * .4, math.sin(a) * .4)))
        parts.append(ring(head_r * 1.05, 0.03, crown, loc=(0, top + 0.02, 0), rot=(math.pi / 2, 0, 0)))
    return parts


def book(cover, sigil):
    parts = [box(1.1, 1.35, 0.32, cover, bevel=0.05)]
    parts.append(box(1.02, 1.27, 0.27, bone(), loc=(0.06, 0, 0), bevel=0.01))
    parts.append(box(0.12, 1.37, 0.34, gold(), loc=(-0.52, 0, 0), bevel=0.02))
    for y in (-0.6, 0.6):
        parts.append(box(0.22, 0.12, 0.34, gold(), loc=(0.46, y, 0), bevel=0.02))
    parts.append(slab(star(0.05, 0, 0.32, 0.42, 4), 0.06, sigil, 0.015, z=0.17))
    return parts


def shield(face, trim=None, s=1.0):
    outline = [(-0.6, 0.62), (0, 0.76), (0.6, 0.62), (0.56, -0.02), (0.32, -0.48), (0, -0.76), (-0.32, -0.48), (-0.56, -0.02)]
    pts = [(x * s, y * s) for x, y in outline]
    parts = [slab(pts, 0.14, trim or gold(), 0.04)]
    parts.append(slab([(x * .84, y * .84) for x, y in pts], 0.16, face, 0.03, z=0.02))
    return parts


def vest(body, trim):
    pts = [(-0.36, 0.62), (-0.14, 0.5), (0.14, 0.5), (0.36, 0.62), (0.66, 0.36), (0.52, 0.12), (0.46, -0.64),
           (-0.46, -0.64), (-0.52, 0.12), (-0.66, 0.36)]
    parts = [slab(pts, 0.22, body, 0.06)]
    parts.append(box(0.94, 0.1, 0.26, trim, loc=(0, -0.58, 0)))
    parts.append(box(0.08, 0.6, 0.26, trim, loc=(0, 0.12, 0.01)))
    return parts


def boot(body, trim, extra=None):
    pts = [(-0.38, 0.66), (0.18, 0.66), (0.2, -0.1), (0.36, -0.24), (0.68, -0.32), (0.76, -0.56), (0.7, -0.66), (-0.46, -0.66), (-0.42, -0.2)]
    parts = [slab(pts, 0.42, body, 0.1)]
    parts.append(box(0.66, 0.16, 0.48, trim, loc=(-0.1, 0.62, 0), bevel=0.04))
    parts.append(box(1.26, 0.1, 0.48, leather(), loc=(0.15, -0.66, 0), bevel=0.03))
    return parts


def heart_pts(s=1.0, cx=0.0, cy=0.0):
    pts = []
    for k in range(40):
        t = 2 * math.pi * k / 40
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x / 17 * s, cy + y / 17 * s))
    return pts


def cape(face, clasp):
    pts = [(-0.3, 0.62), (0.3, 0.62), (0.62, -0.6), (0.3, -0.5), (0, -0.66), (-0.3, -0.5), (-0.62, -0.6)]
    return [slab(pts, 0.12, face, 0.05), jewel(0.12, clasp, loc=(0, 0.56, 0.1))]


def wings(material, cx=0.0, cy=0.0, s=1.0):
    parts = []
    for side in (-1, 1):
        top = [(cx, cy), (cx + side * .72 * s, cy + .58 * s), (cx + side * .8 * s, cy + .12 * s), (cx + side * .22 * s, cy - .04 * s)]
        low = [(cx, cy - .02 * s), (cx + side * .56 * s, cy - .2 * s), (cx + side * .4 * s, cy - .58 * s)]
        if side < 0:
            top, low = list(reversed(top)), list(reversed(low))
        parts.append(slab(top, 0.06, material, 0.02))
        parts.append(slab(low, 0.06, material, 0.02))
    return parts


# ------------------------------------------------------------------ items

RED, BLUE, PURPLE, GREEN, CYAN, ICE = (1, .08, .12), (.15, .4, 1), (.6, .2, 1), (.15, .9, .4), (.2, .9, 1), (.6, .9, 1)


def item(n):
    G = []
    T = (-12, 18, -30)
    if n == 1:      # Long Sword
        G = sword(1.45); T = (0, 15, -40)
    elif n == 2:    # Amplifying Tome
        G = book(lacquer((.1, .18, .55)), glow((.7, .4, 1), 4)); T = (-15, 25, 8)
    elif n == 3:    # Ruby Crystal
        G = [jewel(0.8, gem(RED, 1.5), facets=1, scale=(.8, 1, .6))]; T = (35, 30, 10)
    elif n == 4:    # Cloth Armor
        G = vest(cloth((.62, .5, .34)), leather()); T = (-10, 20, 0)
    elif n == 5:    # Null-Magic Mantle
        G = cape(cloth((.32, .16, .6)), gem(BLUE)); T = (-10, 20, 0)
    elif n == 6:    # Dagger
        G = sword(1.0, 0.11); T = (0, 15, 40)
    elif n == 7:    # Sapphire Crystal
        G = [jewel(0.78, gem(BLUE, 1.5), facets=1, scale=(.7, 1, .6))]; T = (35, -30, -10)
    elif n == 8:    # Faerie Charm
        G = wings(gem((.4, 1, .7), .6), 0, 0, 1) + [ball(0.16, glow((.4, 1, .7), 6))]; T = (-10, 20, 0)
    elif n == 9:    # Vampiric Scepter
        G = staff(1.9, lacquer((.25, .02, .05)), gem(RED, 3), 0.18, gold()); T = (0, 15, -35)
    elif n == 10:   # B. F. Sword
        G = sword(1.6, 0.22); T = (0, 15, -40)
    elif n == 11:   # Needlessly Large Rod
        G = staff(2.2, wood(), gem(PURPLE, 4), 0.24, gold()); T = (0, 15, -30)
    elif n == 12:   # Giant's Belt
        G = [box(1.9, 0.42, 0.2, leather(), bevel=0.04)]
        G += [slab(circle(0, 0, .3, 4, 1.1, math.pi / 4), 0.14, gold(), 0.03, z=0.12)]
        G += [ball(0.05, steel(), loc=(x, 0, .1)) for x in (-0.7, -0.45, 0.45, 0.7)]; T = (-20, 20, 0)
    elif n == 13:   # Chain Vest
        G = vest(steel(), dark_steel())
        G += [ring(0.05, 0.015, steel(), loc=(-0.3 + (k % 6) * 0.12, 0.2 - (k // 6) * 0.13, 0.13)) for k in range(36)]; T = (-10, 20, 0)
    elif n == 14:   # Cloak of Agility
        G = cape(cloth((.8, .45, .08)), gem(RED)); T = (-10, 20, 0)
    elif n == 15:   # Blasting Wand
        G = staff(1.5, wood(), glow((1, .45, .1), 6), 0.18); T = (0, 15, -35)
    elif n == 16:   # Pickaxe
        head = [(-0.7, 0.3), (-0.3, 0.55), (0.3, 0.55), (0.7, 0.3), (0.3, 0.42), (-0.3, 0.42)]
        G = [slab(head, 0.12, steel(), 0.03), cyl(0.06, 1.5, wood(), loc=(0, -0.2, 0), rot=(math.pi / 2, 0, 0))]; T = (0, 20, -35)
    elif n == 17:   # Infinity Edge
        G = sword(1.6, 0.18, gold(), lacquer((.3, .02, .04)), gold(), gem(RED, 3)) + [jewel(0.1, gem(RED, 4), loc=(0, 0.0, 0.08))]; T = (0, 18, 0)
    elif n == 18:   # The Bloodthirster
        G = sword(1.55, 0.17, mat("bt", (.55, .05, .08), 0.8, 0.25, 1.2, (1, .05, .1)), dark_steel(), gold(), gem(RED, 3)); T = (0, 15, -28)
    elif n == 19:   # Kraken Slayer
        G = [ring(0.6, 0.09, mat("kr", (.1, .6, .65), .6, .3, 0.8, (.2, .9, 1)), rot=(0, 0, 0))]
        G += [slab([(0, 0), (0.22, 0.3), (0, 0.6)], 0.1, steel(), 0.02) for _ in range(1)]
        for k in range(3):
            a = k * 2 * math.pi / 3
            G.append(cyl(0.12, 0.38, steel(), loc=(math.cos(a) * .6, math.sin(a) * .6, 0), rot=(0, math.pi / 2, a + math.pi / 2), r2=0.0, verts=8))
        T = (20, 20, 0)
    elif n == 20:   # Black Cleaver
        head = [(0.02, 0.6), (0.5, 0.5), (0.72, 0.0), (0.5, -0.32), (0.08, -0.02)]
        G = [slab(head, 0.12, mat("bc", (.06, .06, .07), 1, .35), 0.03), cyl(0.06, 2.0, wood(), loc=(0, -0.1, 0), rot=(math.pi / 2, 0, 0)),
             slab([(0.28, 0.26), (0.5, 0.2), (0.56, 0.0), (0.32, 0.04)], 0.14, glow(RED, 5), 0.01)]
        T = (0, 15, -25)
    elif n == 21:   # Trinity Force
        G = [ring(0.6, 0.07, gold())]
        for a, c in zip((90, 210, 330), ((1, .7, .2), BLUE, RED)):
            r = math.radians(a)
            G.append(jewel(0.22, gem(c, 3), loc=(math.cos(r) * .6, math.sin(r) * .6, 0.05), scale=(1, 1, .6)))
        T = (15, 15, 0)
    elif n == 22:   # Lord Dominik's Regards
        G = sword(1.6, 0.13, steel(), leather(), dark_steel(), dark_steel())
        G += [slab(circle(0.0, 0.9, 0.26, 3, 1, math.pi / 2), 0.08, lacquer((.7, .05, .08)), 0.02)]; T = (0, 15, -35)
    elif n == 23:   # Youmuu's Ghostblade
        G = sword(1.5, 0.12, mat("gb", (.1, .6, .5), .5, .2, 2.5, (.2, 1, .8)), dark_steel(), dark_steel(), gem(CYAN, 3), curve=0.15); T = (0, 15, -30)
    elif n == 24:   # Death's Dance
        G = []
        for a in (-35, 35):
            parts = sword(1.3, 0.12, mat("dd", (.5, .25, .55), .7, .25, 0.6, (.8, .3, 1)), dark_steel(), dark_steel())
            G.append(group(parts, rot=(0, 0, a)))
        T = (0, 15, 180)
    elif n == 25:   # Blade of the Ruined King
        G = sword(1.6, 0.17, mat("rk", (.2, .7, .55), .6, .25, 1.5, (.2, 1, .75)), dark_steel(), mat("rkg", (.15, .25, .2), 1, .4)); T = (0, 15, -25)
    elif n == 26:   # Sterak's Gage
        G = [box(0.85, 0.7, 0.5, mat("sk", (.55, .32, .2), 0, .5), bevel=0.15)]
        G += [box(0.18, 0.3, 0.48, mat("sk", (.55, .32, .2), 0, .5), loc=(-0.3 + k * 0.2, 0.48, 0), bevel=0.08) for k in range(4)]
        G += [box(0.92, 0.18, 0.56, gold(), loc=(0, -0.38, 0), bevel=0.04)]; T = (-15, 20, 0)
    elif n == 27:   # Rabadon's Deathcap
        G = [cyl(0.62, 0.08, lacquer((.3, .08, .6)), loc=(0, -0.3, 0), rot=(math.pi / 2, 0, 0), bevel=0.03),
             cyl(0.42, 1.0, lacquer((.3, .08, .6)), loc=(0, 0.2, 0), rot=(-math.pi / 2, 0, 0.2), r2=0.02, bevel=0.0),
             ring(0.42, 0.05, gold(), loc=(0, -0.24, 0), rot=(math.pi / 2, 0, 0)),
             jewel(0.09, gem(PURPLE, 5), loc=(0.0, -0.2, 0.42))]
        T = (15, 0, 10)
    elif n == 28:   # Luden's Companion
        G = [ball(0.26, gem(BLUE, 3), loc=(math.cos(a) * .44, math.sin(a) * .44, 0)) for a in (math.pi / 2, math.pi * 7 / 6, math.pi * 11 / 6)]
        G += [ring(0.44, 0.04, gold())]; T = (15, 15, 0)
    elif n == 29:   # Zhonya's Hourglass
        G = [cyl(0.5, 0.1, gold(), loc=(0, 0.66, 0), rot=(math.pi / 2, 0, 0)), cyl(0.5, 0.1, gold(), loc=(0, -0.66, 0), rot=(math.pi / 2, 0, 0))]
        G += [cyl(0.04, 1.3, gold(), loc=(math.cos(a) * .42, 0, math.sin(a) * .42), rot=(math.pi / 2, 0, 0)) for a in (0, 2.1, 4.2)]
        G += [cyl(0.38, 0.6, gem((1, .8, .3), 2), loc=(0, 0.3, 0), rot=(math.pi / 2, 0, 0), r2=0.04),
              cyl(0.38, 0.6, gem((1, .8, .3), 2), loc=(0, -0.3, 0), rot=(-math.pi / 2, 0, 0), r2=0.04)]; T = (15, 25, 0)
    elif n == 30:   # Void Staff
        G = staff(2.1, dark_steel(), glow((.55, .1, 1), 8), 0.2, mat("vs", (.3, .1, .5), 1, .3)); T = (0, 15, -25)
    elif n == 31:   # Liandry's Torment
        face = [(-0.46, 0.56), (0.46, 0.56), (0.5, -0.1), (0, -0.66), (-0.5, -0.1)]
        G = [slab(face, 0.18, bone(), 0.08)]
        G += [slab([(x - .14, .14), (x + .14, .14), (x, -.04)], 0.22, glow((1, .4, .05), 10), 0.01) for x in (-.2, .2)]; T = (-10, 20, 0)
    elif n == 32:   # Rylai's Crystal Scepter
        G = staff(1.9, mat("ry", (.6, .75, .9), 1, .25), gem(ICE, 3), 0.18, steel())
        G += [jewel(0.12, gem(ICE, 3), loc=(math.cos(a) * .3, 1.15 + math.sin(a) * .3, 0)) for a in (0.5, 2.6)]; T = (0, 15, -30)
    elif n == 33:   # Shadowflame
        G = [slab(star(0, 0.05, 0.75, 0.38, 6), 0.1, dark_steel(), 0.03),
             ball(0.32, glow((.75, .3, 1), 10), scale=(1, 1.3, 1))]; T = (0, 15, 15)
    elif n == 34:   # Archangel's Staff
        G = staff(2.0, gold(), gem(BLUE, 4), 0.2) + [group(wings(mat("wg", (.9, .92, 1), 0, .4)), loc=(0, 1.1, -0.05), scale=.65)]; T = (0, 15, 0)
    elif n == 35:   # Malignance
        pts = [(math.cos(a) * .7, math.sin(a) * .7) for a in [math.radians(40 + k * 10) for k in range(29)]]
        pts += [(math.cos(a) * .48 + .18, math.sin(a) * .48 + .1) for a in [math.radians(320 - k * 10) for k in range(29)]]
        G = [slab(pts, 0.18, mat("mg", (.6, .03, .1), .6, .3, 1.5, (1, .1, .2)), 0.04)]; T = (0, 20, 0)
    elif n == 36:   # Nashor's Tooth
        tooth = [(-0.32, 0.6), (0.32, 0.6), (0.2, -0.1), (0, -0.74), (-0.2, -0.1)]
        G = [slab(tooth, 0.26, bone(), 0.08), box(0.8, 0.18, 0.34, lacquer((.4, .1, .6)), loc=(0, 0.6, 0)),
             jewel(0.09, gem(PURPLE, 4), loc=(0, 0.6, 0.18))]; T = (-10, 25, -15)
    elif n == 37:   # Sunfire Aegis
        G = shield(lacquer((.7, .3, .04))) + [ball(0.24, glow((1, .5, .1), 10), loc=(0, 0.05, 0.14), scale=(1, 1.2, .5))]; T = (-10, 25, 0)
    elif n == 38:   # Thornmail
        G = vest(mat("tm", (.18, .3, .14), .3, .5), dark_steel())
        G += [cyl(0.08, 0.36, bone(), loc=(x, y, 0.06), rot=(0, math.pi / 2, a), r2=0, verts=8) for x, y, a in
              ((-0.62, 0.3, math.pi), (0.62, 0.3, 0), (-0.55, -0.2, math.pi), (0.55, -0.2, 0))]; T = (-10, 25, 0)
    elif n == 39:   # Warmog's Armor
        G = vest(mat("wm", (.1, .45, .15), .2, .45), gold()) + [slab(heart_pts(0.32, 0, 0.1), 0.14, gem(RED, 2), 0.04, z=0.12)]; T = (-10, 25, 0)
    elif n == 40:   # Heartsteel
        G = [slab(heart_pts(0.95), 0.3, steel(), 0.08), slab(heart_pts(0.5, 0, 0.02), 0.34, gem(RED, 3), 0.05)]; T = (-10, 25, 0)
    elif n == 41:   # Randuin's Omen
        G = [cyl(0.72, 0.16, bronze(), rot=(0, 0, 0), bevel=0.05), ball(0.24, gold(), loc=(0, 0, 0.08), scale=(1, 1, .6))]
        G += [ball(0.06, steel(), loc=(math.cos(a) * .52, math.sin(a) * .52, 0.08)) for a in [k * math.pi / 4 for k in range(8)]]; T = (25, 20, 0)
    elif n == 42:   # Force of Nature
        leaf = [(0, 0.78), (0.46, 0.22), (0.36, -0.36), (0, -0.74), (-0.36, -0.36), (-0.46, 0.22)]
        G = [slab(leaf, 0.12, mat("fn", (.15, .6, .2), 0, .4, 1.0, (.3, 1, .4)), 0.05), box(0.04, 1.3, 0.16, mat("fv", (.08, .3, .1), 0, .5))]; T = (-10, 25, -15)
    elif n == 43:   # Spirit Visage
        face = [(-0.44, 0.6), (0.44, 0.6), (0.54, 0.0), (0.26, -0.62), (-0.26, -0.62), (-0.54, 0)]
        G = [slab(face, 0.2, mat("sv", (.2, .7, .6), .5, .3, .8, (.3, 1, .8)), 0.08)]
        G += [ball(0.08, glow((.7, 1, 1), 10), loc=(x, 0.12, 0.1)) for x in (-0.2, 0.2)]; T = (-10, 20, 0)
    elif n == 44:   # Frozen Heart
        G = [slab(star(0, 0, 0.8, 0.4, 6), 0.14, gem(ICE, 1), 0.04), slab(heart_pts(0.36), 0.2, gem(BLUE, 3), 0.04)]; T = (-10, 25, 0)
    elif n == 45:   # Jak'Sho, The Protean
        G = shield(lacquer((.35, .2, .6)), steel()) + [jewel(0.12, gem(c, 3), loc=(x, 0, 0.12)) for x, c in ((-.26, RED), (0, BLUE), (.26, GREEN))]; T = (-10, 25, 0)
    elif n == 46:   # Iceborn Gauntlet
        G = [box(0.85, 0.8, 0.5, gem(ICE, .6), bevel=0.15), box(0.62, 0.5, 0.42, steel(), loc=(0, -0.6, 0), bevel=0.06),
             box(0.9, 0.12, 0.56, steel(), loc=(0, 0.05, 0))]; T = (-15, 25, 0)
    elif n == 47:   # Moonstone Renewer
        pts = [(math.cos(a) * .7, math.sin(a) * .7) for a in [math.radians(60 + k * 10) for k in range(25)]]
        pts += [(math.cos(a) * .52 + .22, math.sin(a) * .52 - .05) for a in [math.radians(300 - k * 10) for k in range(25)]]
        G = [slab(pts, 0.2, mat("ms", (.7, .85, .95), .3, .2, 1.0, (.6, .9, 1)), 0.06), jewel(0.16, gem(GREEN, 3), loc=(0.3, -0.25, 0.1))]; T = (0, 20, 0)
    elif n == 48:   # Redemption
        G = [ball(0.3, glow((1, .85, .4), 6)), ring(0.5, 0.06, gold(), rot=(math.pi / 2, 0, 0)), ring(0.62, 0.035, gold(), rot=(1.2, 0.5, 0))]
        G += [group(wings(mat("wg", (.95, .9, .75), .4, .35)), loc=(0, 0.05, -0.2), scale=.95)]; T = (0, 10, 0)
    elif n == 49:   # Mikael's Blessing
        G = [cyl(0.5, 0.6, mat("mk", (.8, .85, .85), 1, .2), loc=(0, 0.3, 0), rot=(math.pi / 2, 0, 0), r2=0.3), cyl(0.07, 0.6, steel(), loc=(0, -0.2, 0), rot=(math.pi / 2, 0, 0)),
             cyl(0.32, 0.1, steel(), loc=(0, -0.52, 0), rot=(math.pi / 2, 0, 0)), cyl(0.44, 0.04, glow((.4, 1, .7), 6), loc=(0, 0.58, 0), rot=(math.pi / 2, 0, 0))]; T = (25, 20, 0)
    elif n == 50:   # Locket of the Iron Solari
        G = [cyl(0.66, 0.16, gold(), bevel=0.05), slab(star(0, 0, 0.5, 0.5, 8), 0.2, glow((1, .8, .3), 3), 0.02), ring(0.14, 0.04, gold(), loc=(0, 0.74, 0))]; T = (15, 20, 0)
    elif n == 51:   # Ardent Censer
        G = [cyl(0.5, 0.5, gold(), loc=(0, -0.2, 0), rot=(math.pi / 2, 0, 0), r2=0.3), ball(0.32, glow((1, .4, .8), 8), loc=(0, 0.22, 0), scale=(1, 1.4, 1))]; T = (20, 15, 0)
    elif n == 52:   # Staff of Flowing Water
        G = staff(2.0, mat("sf", (.2, .5, .6), .7, .3), gem(CYAN, 4), 0.2) + [ring(0.35, 0.04, gem(CYAN, 2), loc=(0, 0.9, 0), rot=(1.2, 0, 0))]; T = (0, 15, -25)
    elif n == 53:   # Knight's Vow
        G = shield(lacquer((.12, .22, .6)), steel()) + [group(sword(0.9, 0.08), loc=(0, -0.05, 0.14), scale=.9)]; T = (-10, 25, 0)
    elif n == 54:   # Zeke's Convergence
        G = [ring(0.4, 0.08, gold(), loc=(-0.25, 0, 0), rot=(0, .4, 0)), ring(0.4, 0.08, gold(), loc=(0.25, 0, 0), rot=(0, -.4, 0)),
             ball(0.14, glow((1, .7, .3), 8))]; T = (15, 0, 0)
    elif n == 55:   # Shurelya's Battlesong
        G = [cyl(0.4, 1.5, bone(), rot=(0, math.pi / 2, 0.5), r2=0.08), ring(0.4, 0.05, gold(), loc=(math.cos(.5) * .74, math.sin(.5) * .74, 0), rot=(0, math.pi / 2, .5)),
             ball(0.12, glow(GREEN, 8), loc=(math.cos(.5) * .9, math.sin(.5) * .9, 0))]; T = (15, 20, 0)
    elif n == 56:   # Echoes of Helia
        G = [jewel(0.26, gem(GREEN, 3), loc=(x, y, 0), scale=(.7, 1.1, .5)) for x, y in ((-.36, -.25), (.36, -.25), (0, .35))]; T = (10, 20, 0)
    elif n == 57:   # Boots
        G = boot(leather(), leather()); T = (-10, 25, 0)
    elif n == 58:   # Berserker's Greaves
        G = boot(lacquer((.5, .1, .05)), steel()) + [cyl(0.08, 0.4, steel(), loc=(x, 0.3, 0.22), rot=(0, 0, 0), r2=0, verts=6) for x in (-0.25, 0.0)]; T = (-10, 25, 0)
    elif n == 59:   # Plated Steelcaps
        G = boot(steel(), dark_steel()) + [box(0.6, 0.14, 0.5, dark_steel(), loc=(-0.1, y, 0)) for y in (0.25, -0.05)]; T = (-10, 25, 0)
    elif n == 60:   # Mercury's Treads
        G = boot(lacquer((.12, .14, .5)), gold()) + [group(wings(mat("wg", (.9, .92, 1), 0, .4)), loc=(-0.45, 0.45, -0.1), scale=.55, rot=(0, 30, 0))]; T = (-10, 25, 0)
    elif n == 61:   # Sorcerer's Shoes
        G = boot(lacquer((.35, .08, .55)), gold()) + [jewel(0.12, gem(PURPLE, 5), loc=(-0.1, 0.62, 0.26))]; T = (-10, 25, 0)
    elif n == 62:   # Ionian Boots of Lucidity
        G = boot(lacquer((.1, .45, .5)), gold()) + [slab(circle(-0.1, 0.62, 0.12, 4, 1, math.pi / 4), 0.08, glow(CYAN, 6), 0.01, z=0.26)]; T = (-10, 25, 0)
    root = group(G, rot=T)
    tilt = group([root], rot=(-14, 16, 0))
    return tilt


def role(n):
    return 0 if n <= 16 else 1 if n <= 26 else 2 if n <= 36 else 3 if n <= 46 else 4 if n <= 56 else 5


def fit(root):
    """Frame the item: scale its world bounds to fill about 80% of the view."""
    bpy.context.view_layer.update()
    lo = Vector((1e9, 1e9, 1e9)); hi = Vector((-1e9, -1e9, -1e9))
    for ob in bpy.context.scene.objects:
        if ob.type != "MESH":
            continue
        for c in ob.bound_box:
            w = ob.matrix_world @ Vector(c)
            lo = Vector(map(min, lo, w)); hi = Vector(map(max, hi, w))
    size = max(hi.x - lo.x, hi.y - lo.y)
    centre = (lo + hi) / 2
    s = 1.9 / max(size, 1e-3)
    root.scale = root.scale * s
    root.location = root.location - Vector((centre.x, centre.y, 0)) * s


def main():
    os.makedirs(OUT, exist_ok=True)
    for n in (ONLY or range(1, 63)):
        MATS.clear()
        sc = reset()
        lights(sc, role(n))
        root = item(n)
        fit(root)
        sc.render.filepath = os.path.abspath(os.path.join(OUT, "%02d.png" % n))
        bpy.ops.render.render(write_still=True)
        print("rendered", n)


main()
