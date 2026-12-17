# The Raven's Jerkin (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a jerkin of black leather laced
# up the front, its skirt in six tabs to the thigh; two straps crossed over it and a belt with an iron buckle; dark
# wool sleeves to the wrist with laced leather bracers; and over the shoulders a mantle of raven feathers in three
# layers, its tips ragged, pinned at the throat with a silver clasp. Made on the game's skeleton as the Seafarer's
# vest is (_garment.py, _tailor.py), painted (_paint.py); on the ground folded, its feathers rolled on top.
#   blender --background --factory-startup --python models/ravenchest.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
from _tailor import Tailor, skirt
from _gear import proof
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
t = Tailor(body, g)

NECKBONES = {2, 3, 4, 7, 26}
TOP, NECK, BELT = 1.585, 1.628, 1.015
N = 18

# the jerkin to the neck, its collar standing a little
levels = [0.995, 1.08, 1.17, 1.26, 1.35, 1.43, 1.50, 1.545, TOP]
jerkin = [t.ring(y, 0.030, count=N) for y in levels]
ring_loft(g, "Leather", jerkin + [t.ring(NECK - 0.006, 0.022, count=N, bones=NECKBONES)], t.from_spine)
# six tabs below the belt, a little apart, flaring, edged
for k in range(6):
    centre = math.radians(30 + 60 * k)
    a0, a1 = centre - math.radians(28), centre + math.radians(28)
    rows = skirt(t.ring, t.centre_z, (1.00, 0.93, 0.86, 0.79), lambda y: 0.038 + (1.0 - y) * 0.22, a0, a1, 4)
    ring_loft(g, "Tabs", rows, t.from_spine, closed=False)
    t.trim([r[0] for r in rows] + list(rows[-1]) + [r[-1] for r in reversed(rows)], "Trim", r=0.0070)
# the lacing up the front (a cord crossing a seam from the belt to the breast)
def front_at(y, side):
    return t.ring(y, 0.034, start=side * math.radians(7), end=side * math.radians(7), count=1)[0]
for y0, y1 in ((1.08, 1.16), (1.16, 1.24), (1.24, 1.32), (1.32, 1.40)):
    t.trim([front_at(y0, 1), (front_at(y0, 1) + front_at(y1, -1)) / 2 + Vector((0, 0, 0.006)), front_at(y1, -1)], "Lacing", r=0.0045)
    t.trim([front_at(y0, -1), (front_at(y0, -1) + front_at(y1, 1)) / 2 + Vector((0, 0, 0.006)), front_at(y1, 1)], "Lacing", r=0.0045)
# the belt and its buckle
ring_loft(g, "Belt", [t.ring(0.985, 0.042, count=N), t.ring(1.040, 0.040, count=N)], t.from_spine)
front = t.ring(BELT - 0.003, 0.046, start=math.radians(-12), end=math.radians(-12), count=1)[0]
t.block("Iron", front + Vector((0, 0, 0.006)), (0.058, 0.050, 0.012))
t.block("Belt", front + Vector((0, 0, 0.012)), (0.028, 0.026, 0.010))

# the arms: wool sleeves to the wrist, a laced leather bracer on each forearm
for arm, fore, hand, shoulder in (("LeftArm", "LeftForeArm", "LeftHand", "LeftShoulder"), ("RightArm", "RightForeArm", "RightHand", "RightShoulder")):
    def frame(top, bottom, bones):
        a, b = body.at[top], body.at[bottom]
        axis = (b - a).normalized()
        upv = Vector((0, 1, 0)) - axis * axis.y
        upv.normalize()
        sidev = axis.cross(upv).normalized()
        def around(tt, ang, extra, least=0.040):
            here = a + (b - a) * tt
            d = upv * math.cos(ang) + sidev * math.sin(ang)
            r = body.outermost(here, d, bones, far=0.5)
            return here + d * (max(r, least) + extra)
        def from_axis(m):
            return a + axis * (m - a).dot(axis)
        return around, from_axis
    # (the elbow's skin is the forearm's too: measured without it, the sleeve's end went inside the arm, skin showing)
    up_around, up_axis = frame(arm, fore, {body.bones.index(arm), body.bones.index(shoulder), body.bones.index(fore), 3})
    lo_around, lo_axis = frame(fore, hand, {body.bones.index(fore), body.bones.index(arm), body.bones.index(hand)})
    ring_loft(g, "Sleeve", [[up_around(tt, math.tau * k / 10, 0.022) for k in range(10)] for tt in (-0.20, 0.05, 0.35, 0.62, 0.85, 1.02)], up_axis)
    ring_loft(g, "Sleeve", [[lo_around(tt, math.tau * k / 10, e, 0.032) for k in range(10)] for tt, e in ((-0.08, 0.026), (0.15, 0.022), (0.45, 0.019), (0.75, 0.018), (0.92, 0.017))], lo_axis)
    brace = [[lo_around(tt, math.tau * k / 10, e, 0.032) for k in range(10)] for tt, e in ((0.26, 0.026), (0.32, 0.031), (0.62, 0.031), (0.84, 0.028), (0.89, 0.024))]
    ring_loft(g, "Bracer", brace, lo_axis)

# the feather mantle: three layers round the shoulders from the neck, each further out and shorter than the one
# beneath it, their lower edges ragged (each feather's tip): measured round the torso, the shoulders and the arms'
# tops, standing off them
MANTLE = {0, 1, 2, 3, 4, 7, 26, 8, 27}
def reach_all(y, a):
    zc = t.centre_z(y)
    r = body.reach((0.0, zc), y, a, MANTLE)
    return r if r > 0 else 0.12
def mantle_point(a, y, out_by):
    zc = t.centre_z(y)
    r = reach_all(y, a)
    return Vector((math.sin(a) * (r + out_by), y, zc + math.cos(a) * (r + out_by)))
M = 24  # (fewer, broader feathers, their points some 6 cm wide: at 36 they read as shafts, Fable's eighth review)
def layer(low_front, low_side, out_by, tip, seed):
    # from the collar down to the ragged edge: at the sides (over the shoulders) it ends higher, at the front and back
    # lower; each tip longer or shorter by turns
    rings = []
    top = [mantle_point(math.tau * i / M, NECK - 0.020, 0.030 + out_by * 0.4) for i in range(M)]
    rings.append(top)
    for s in (0.35, 0.70, 1.0):
        row = []
        for i in range(M):
            a = math.tau * i / M
            side = abs(math.sin(a))
            low = low_front + (low_side - low_front) * side ** 1.5
            if s == 1.0:
                low -= tip * (1.0 if (i + seed) % 2 == 0 else 0.25)
            y = NECK - 0.020 + (low - (NECK - 0.020)) * s
            row.append(mantle_point(a, y, out_by * (0.6 + 0.4 * s)))
        rings.append(row)
    ring_loft(g, "Feathers", rings, t.from_spine)
    return rings
layers = [layer(1.385, 1.455, 0.034, 0.055, 0), layer(1.455, 1.500, 0.048, 0.050, 1), layer(1.520, 1.545, 0.060, 0.045, 0)]
# the silver clasp at the throat: two raven heads facing, a chain between (a chunky plate, the heads painted)
clasp = mantle_point(0.0, NECK - 0.035, 0.072)
t.block("Silver", clasp, (0.055, 0.030, 0.014))  # (smaller: a white domino at 0.08, Fable's eighth review)

NECK_ONLY = {2, 3, 4, 7, 26}
def jerkin_on_body(part, p, w):
    # round the neck: the neck's, the chest's and the shoulders' alone (never the head's or the jaw's)
    if p.y > 1.50 and abs(p.x) < 0.17 and part in ("Leather", "Feathers", "Silver"):
        sums = {}
        for bn, x in body.weights_at(p, bones=NECK_ONLY):
            if x > 0:
                bn = 4 if bn in (5, 6) else bn
                sums[bn] = sums.get(bn, 0.0) + x
        best = sorted(sums.items(), key=lambda kv: -kv[1])[:4]
        total = sum(x for bn, x in best) or 1.0
        best = [(bn, x / total) for bn, x in best]
        return best + [(0, 0.0)] * (4 - len(best))
    # the mantle elsewhere: the torso's and the shoulders' (its edge over an arm moved with the arm alone, and tore)
    if part == "Feathers":
        return body.weights_at(p, bones={1, 2, 3, 4, 7, 26})
    if p.y >= 1.02:
        return w
    # (each tab only its own side's thigh: the front tabs took both thighs' and crumpled in a stride, Fable's eighth review)
    return lean_to(own_thigh(p, w), 0, min(1.0, (1.02 - p.y) / 0.10) * 0.80)

def own_thigh(p, w):
    # the nearest tab's middle round the body decides the side (the left leg is at -x)
    a = math.atan2(p.x, p.z - t.centre_z(p.y))
    centres = [math.radians(30 + 60 * k) for k in range(6)]
    c = min(centres, key=lambda c: abs(math.atan2(math.sin(a - c), math.cos(a - c))))
    return body.weights_at(p, bones={0, 1, 45, 46} if math.sin(c) < 0 else {0, 1, 49, 50})

looks = {"Leather": material("IoV_RavenJerkinLeather", (0.24, 0.22, 0.21), 0.80),
         "Tabs": material("IoV_RavenTabsLeather", (0.24, 0.22, 0.21), 0.80),
         "Trim": material("IoV_RavenTrimLeather", (0.21, 0.18, 0.17), 0.85),
         "Lacing": material("IoV_RavenLacingCord", (0.40, 0.36, 0.32), 1.0),
         "Belt": material("IoV_RavenBeltLeather", (0.24, 0.17, 0.12), 0.80),  # (warm brown against the black, as the concept, Fable's eighth review)
         "Iron": material("IoV_RavenBuckleIron", (0.40, 0.41, 0.43), 0.5, 0.6),
         "Sleeve": material("IoV_RavenSleeveWool", (0.21, 0.21, 0.22), 0.95),  # (neutral: denim blue in the sun)
         "Bracer": material("IoV_RavenBracerLeather", (0.28, 0.24, 0.22), 0.80),
         "Feathers": material("IoV_RavenFeathers", (0.20, 0.20, 0.22), 0.85),
         "Silver": material("IoV_RavenClaspSilver", (0.48, 0.49, 0.51), 0.55, 0.4)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: the jerkin folded, its feather mantle rolled on top, the belt round it (made apart) ----
G = Vector((4.0, 0.0, 0.0))
link("Leather", merge([slab(G + Vector((0, 0, 0.000)), 0.40, 0.30, 0.032, sag=0.02), slab(G + Vector((0.01, 0.005, 0.032)), 0.37, 0.28, 0.030, sag=0.02)]), looks["Leather"])
link("Sleeve", slab(G + Vector((-0.02, -0.01, 0.020)), 0.41, 0.305, 0.012), looks["Sleeve"])
link("Tabs", slab(G + Vector((0.0, -0.140, 0.004)), 0.37, 0.09, 0.018), looks["Tabs"])
fe = tube([tuple(G + Vector((-0.18 + 0.36 * i / 8, 0.105, 0.085 + 0.006 * math.sin(i * 1.7)))) for i in range(9)], 0.040, 8)
for v in fe.verts:
    k = 1.0 + 0.20 * math.sin(v.co.x * 70.0) * math.cos(v.co.z * 150.0 + v.co.y * 60.0)
    c = Vector((v.co.x, G.y + 0.105, G.z + 0.085))
    v.co = c + (v.co - c) * k
link("Feathers", fe, looks["Feathers"])
belt = [tuple(G + Vector((0.10 + 0.012 * math.sin(TAU * i / 12), 0.17 * math.cos(TAU * i / 12), 0.034 + 0.040 * math.sin(TAU * i / 12)))) for i in range(12)]
link("Belt", flat_tube(belt, 0.020, normal=(1.0, 0.0, 0.0), sides=4, closed=True), looks["Belt"])
link("Iron", box(tuple(G + Vector((0.10, -0.03, 0.076))), (0.048, 0.040, 0.010)), looks["Iron"])
link("Silver", box(tuple(G + Vector((-0.02, 0.105, 0.130))), (0.070, 0.030, 0.014)), looks["Silver"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: each feather of the mantle (a dark vane with a pale quill down it, lying down and out), the crossed straps
# over the jerkin with their buckles, the bracers' lacing, the clasp's two raven heads, the leather's scuffs
marks = []
for li, rings in enumerate(layers):
    for i in range(0, M, 1):
        top, low = rings[1][i], rings[-1][i]
        if i % 2 == li % 2:
            marks.append(stroke([tuple(top + (low - top) * 0.3), tuple(top + (low - top) * 0.92)], 0.0035, (0.30, 0.30, 0.32), part="Feathers", depth=0.03))
        mid = rings[2][i]
        nxt = rings[2][(i + 1) % M]
        marks.append(stroke([tuple(mid + (nxt - mid) * 0.5), tuple(rings[-1][i] + (rings[-1][(i + 1) % M] - rings[-1][i]) * 0.5)], 0.0080, (0.10, 0.10, 0.11), part="Feathers", depth=0.03))
def strap(from_a, from_y, to_a, to_y, steps=14):
    pts = []
    for k in range(steps + 1):
        s = k / steps
        a = from_a + (to_a - from_a) * s
        y = from_y + (to_y - from_y) * s
        pts.append(tuple(t.ring(y, 0.031, start=a, end=a, count=1)[0]))
    return pts
for side in (-1, 1):
    pts = strap(side * math.radians(40), 1.52, -side * math.radians(55), 1.05)
    marks.append(stroke(pts, 0.034, (0.24, 0.17, 0.12), part="JerkinLeather", depth=0.03))
    marks.append(stroke(pts, 0.004, (0.40, 0.31, 0.22), part="JerkinLeather", depth=0.03))
    back = strap(math.pi - side * math.radians(40), 1.52, math.pi + side * math.radians(55), 1.05)
    marks.append(stroke(back, 0.034, (0.24, 0.17, 0.12), part="JerkinLeather", depth=0.03))
    mid = Vector(pts[len(pts) // 2])
    marks.append(dots(tuple(mid), 0.0005, 1, 0.022, (0.50, 0.51, 0.53), part="JerkinLeather"))
heads = [[(-0.9, 0.0), (0.9, 0.0)]]  # (one line: the two heads read as a domino's eyes, Fable's eighth review)
marks += glyph(tuple(clasp + Vector((0, 0, 0.009))), (1, 0, 0), (0, 1, 0), heads, 0.024, 0.0040, (0.30, 0.30, 0.32), part="Silver", facing=(0, 0, 1))
marks.append(band((0, 1, 0), 1.30, 1.70, (0.36, 0.37, 0.42), 0.30, part="Feathers", facing=(0, 1, 0), facing_min=0.2))
paint(out, "ravenchest", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.4, shine=True)
g.write_objects(out, "ravenchest", body, worn, adjust=jerkin_on_body)

proof(body, "rchest", ground, (("front", (0.0, 1.25, 4.0), (0.0, 1.25, 0.0)), ("back", (0.0, 1.25, -4.0), (0.0, 1.25, 0.0)), ("three", (2.6, 1.6, 3.0), (0.0, 1.25, 0.0)), ("side", (4.0, 1.3, 0.0), (0.0, 1.3, 0.0))), 1.25, (700, 900))

export_icon_shape(out, "ravenchest", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "ravenchest", icon_from=(0.30, -1.0, 0.12), icon_roll=0.0, length=0.48, painted=True)
pictures(out, "ravenchest", (0.0, 0.0, 0.05), 0.5)
