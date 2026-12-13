# Ketill's sea-sword: broad, one-handed, long in the sea: its iron rusted, barnacles grown on it near the guard and along
# its back, its edge nicked; a heavy iron guard and pommel, the grip bound in tarred rope. Held as the Elite Draugr held
# its sword (a clone of the game's draugr sword, his alone: src/KetillBoss.cs), made in that sword's "attach" space as
# the rig dump has it (draugr_sword: its grip along +z through x 0.078, y -0.021; its pommel at -0.09, its point at
# 1.39); the mod puts it where the game's was (@held).
# Blender's axes here: Unity's (x, y, z) is Blender's (x, -z, y), as the harpoon's.
#   blender --background --factory-startup --python models/ketillsword.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()
rnd = random.Random(3)
GX, GY = 0.078, -0.021  # the grip's line in the attach space

def U(x, y, z):
    return Vector((x, -z, y))

def rings_mesh(rings, cap_start=True, tip=None):
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(rings[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if cap_start:
        bm.faces.new(list(reversed(vs[0])))
    if tip is not None:
        t = bm.verts.new(tip)
        for i in range(n):
            bm.faces.new((vs[-1][i], vs[-1][(i + 1) % n], t))
    else:
        bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def round_along(z0, z1, profile, sides=8):
    # a round thing along the grip's line: profile [(t 0..1, radius)]
    rings = []
    for t, r in profile:
        z = z0 + (z1 - z0) * t
        rings.append([U(GX + math.cos(math.tau * i / sides) * r, GY + math.sin(math.tau * i / sides) * r, z) for i in range(sides)])
    return rings_mesh(rings)

# the blade: broad and leaf-swelled, a ridge down its middle (six sides), its point short; the edge nicked
blade_rings = []
Z0, Z1 = 0.15, 1.70  # (longer: a third of him, a cleaver, Fable's sixth review)
for k in range(13):
    t = k / 12.0
    z = Z0 + (Z1 - Z0 - 0.16) * t
    w = 0.125 + 0.024 * math.sin(math.pi * min(1.0, t * 1.1)) - 0.024 * t
    nick = rnd.uniform(0.0, 0.012) if 0 < k < 12 and rnd.random() < 0.5 else 0.0
    th = 0.021 - 0.006 * t
    pts = [(w - nick, 0.0), (w * 0.42, th), (-w * 0.42, th), (-(w - rnd.uniform(0.0, 0.006)), 0.0), (-w * 0.42, -th), (w * 0.42, -th)]
    blade_rings.append([U(GX + x, GY + y, z) for x, y in pts])
# the point
for k, (z, f) in enumerate(((Z1 - 0.10, 0.62), (Z1 - 0.045, 0.30))):
    prev = blade_rings[-1]
    blade_rings.append([U(GX + (p.x - GX) * f, GY + (p.z - GY) * f, z) for p in prev])
link("Blade", rings_mesh(blade_rings, tip=U(GX, GY, Z1)), material("IoV_KetillSwordBladeIron", (0.42, 0.39, 0.35), 0.55, 0.55))

# the guard: a heavy bar, its ends turned a little towards the blade
guard = bmesh.new()
gr = []
for k in range(9):
    s = -1.0 + 2.0 * k / 8
    x = s * 0.21
    zc = 0.125 + 0.025 * s * s
    h = 0.03 - 0.008 * abs(s)
    d = 0.034 - 0.008 * abs(s)
    gr.append([U(GX + x, GY + y, zc + zz) for y, zz in ((d, h), (-d, h), (-d, -h), (d, -h))])
bm = bmesh.new()
vs = [[bm.verts.new(p) for p in r] for r in gr]
for a, b in zip(vs, vs[1:]):
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((a[i], a[j], b[j], b[i]))
bm.faces.new(list(reversed(vs[0])))
bm.faces.new(vs[-1])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
link("Guard", bm, material("IoV_KetillSwordGuardIron", (0.33, 0.29, 0.26), 0.7, 0.4))

# the grip, bound in tarred rope; the pommel, a heavy iron disc
link("Grip", round_along(-0.065, 0.10, [(0.0, 0.028), (0.25, 0.025), (0.5, 0.027), (0.75, 0.025), (1.0, 0.028)], 8), material("IoV_KetillSwordGripRope", (0.45, 0.39, 0.29), 1.0))
link("Pommel", round_along(-0.125, -0.06, [(0.0, 0.02), (0.2, 0.045), (0.6, 0.05), (1.0, 0.03)], 10), material("IoV_KetillSwordPommelIron", (0.33, 0.29, 0.26), 0.7, 0.4))

smooth_shading()
from _paint import paint
marks = [
    # barnacles: clusters near the guard and along one flat; rust in patches; a dark fuller down the middle
    dots(tuple(U(GX + 0.04, GY + 0.02, 0.30)), 0.10, 12, 0.014, (0.66, 0.63, 0.55), part="Blade"),
    dots(tuple(U(GX - 0.05, GY - 0.02, 0.62)), 0.09, 8, 0.012, (0.64, 0.61, 0.53), part="Blade"),
    dots(tuple(U(GX + 0.02, GY + 0.02, 0.95)), 0.07, 5, 0.011, (0.62, 0.60, 0.52), part="Blade"),
    patch(tuple(U(GX, GY, 0.45)), 0.14, (0.36, 0.21, 0.12), 0.65, part="Blade"),
    patch(tuple(U(GX + 0.06, GY, 0.85)), 0.10, (0.34, 0.20, 0.11), 0.6, part="Blade"),
    patch(tuple(U(GX - 0.04, GY, 1.15)), 0.08, (0.36, 0.22, 0.12), 0.5, part="Blade"),
    stroke([tuple(U(GX, GY + 0.02, z)) for z in (0.18, 0.6, 1.05)], 0.02, (0.22, 0.20, 0.18), part="Blade", depth=0.03),
    stroke([tuple(U(GX, GY - 0.02, z)) for z in (0.18, 0.6, 1.05)], 0.02, (0.22, 0.20, 0.18), part="Blade", depth=0.03),
    dots(tuple(U(GX, GY, 0.125)), 0.16, 6, 0.012, (0.60, 0.57, 0.50), part="Guard"),
]
# its edges ground bright (a plank, without: Fable's fifth review)
for s in (1, -1):
    marks.append(stroke([tuple(U(GX + s * 0.10, GY, z)) for z in (0.18, 0.45, 0.75, 1.0, 1.12)], 0.014, (0.55, 0.55, 0.50), part="Blade", depth=0.03, outline=False))
paint(out, "ketillsword", 256, up=(0.0, 0.0, 1.0), marks=marks, grain=1.6, density=77.0 / 300.0)
export(out, "ketillsword", icon_from=(0.6, 0.1, 0.5), icon_roll=-30.0, painted=True, held=True)
pictures(out, "ketillsword", tuple(U(GX, GY, 0.6)), 1.5)
