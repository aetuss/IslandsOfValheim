# Hafgufa, Rán's beast, keeper of the net of the drowned: her own body (the user's choice for the bosses, 2026-12-12:
# no one should know the game's serpent in her), made on the Serpent's skeleton so its swimming and its bite still
# work. Concept: the user's (fable_reviews\hafgufa_concept_v1.webp). A long eel-like body, an abyss-blue back, grey-green
# sides, a bone-pale belly; a row of spined fins down the back; a broad crocodilian head with crooked teeth and small
# sea-green eyes, crowned with the broken masts and oars of the ships she swallowed, kelp hanging from her jaw; a torn
# tarred net wound round her middle, its three knots alight with the drowned's cold light.
# Its skeleton and body mesh's space: models/_creature.py (the rig dump). The body is measured on the game's serpent
# (how thick it is along its spine) and weighted from it (the nearest points of the game's body: the weights its
# animations were made for); the head is our own, on its two jaw bones.
#   blender --background --factory-startup --python models/hafgufa.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Hafgufa", "Serpant")
idx = rig.index
V = Vector
rnd = random.Random(9)

def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

# ---- the game's serpent, measured: its spine (the bones' line), and how far its body reaches round it ----
J = {n: rig.bone_world(i).to_translation() for i, n in enumerate(rig.bones)}
chain = ["Head", "Tail1", "Main", "Tail3", "Tail4", "Tail5", "Tail6", "Tail7", "Tail8", "Tail9", "Tail10", "Tail11", "Tail12", "Tail13"]
spine_pts = [(J[n].z, J[n].y) for n in chain] + [(-33.0, J["Tail13"].y - 0.06)]
def spine_y(z):
    pts = sorted(spine_pts)
    if z <= pts[0][0]:
        return pts[0][1]
    for (z0, y0), (z1, y1) in zip(pts, pts[1:]):
        if z0 <= z <= z1:
            return y0 + (y1 - y0) * (z - z0) / (z1 - z0)
    return pts[-1][1]
HEADBONES = {idx["Bone.004"], idx["Bone.005"], idx["l.fin"], idx["r.fin"]}
body_pts = [p for i, p in enumerate(rig.points) if rig.bone_of(i) not in HEADBONES]
def measure(z, band=0.45):
    sl = [p for p in body_pts if abs(p.z - z) < band]
    if not sl:
        return None
    w = max(abs(p.x) for p in sl)
    side = [p for p in sl if abs(p.x) > 0.25 * w] or sl  # (not the thin fin on its back)
    return w, max(p.y for p in side), min(p.y for p in sl)
profile = {}
for k in range(0, 96):
    z = -1.0 - k * 0.33
    m = measure(z)
    if m:
        profile[round(z, 2)] = m
zs = sorted(profile)
def prof(z):
    # (half width, top, bottom) at z, smoothed along the body
    near = [profile[q] for q in zs if abs(q - z) < 1.0]
    if not near:
        return (0.3, spine_y(z) + 0.3, spine_y(z) - 0.3)
    return tuple(sum(n[i] for n in near) / len(near) for i in range(3))
print("IoV serpent: measured", len(profile), "slices; at -5:", [round(x, 2) for x in prof(-5.0)], "at -20:", [round(x, 2) for x in prof(-20.0)])

# ---- materials (Fable's boss method: saturation at most 0.4, values 0.15-0.75; one accent: the drowned's sea-green
# light, under 2% of her surface) ----
MAT = {
    "Back": material("IoV_HafgufaBackScales", (0.17, 0.21, 0.25), 0.7),
    "Hide": material("IoV_HafgufaHideScales", (0.30, 0.36, 0.35), 0.75),
    "Belly": material("IoV_HafgufaBellyShell", (0.60, 0.60, 0.52), 0.85),
    "Fins": material("IoV_HafgufaFinsSkin", (0.27, 0.32, 0.31), 0.8),
    "Teeth": material("IoV_HafgufaTeethBone", (0.66, 0.60, 0.47), 0.6),  # (yellowed: whiter, they went sea-blue in the game's light)
    "Mouth": material("IoV_HafgufaMouthFlesh", (0.28, 0.18, 0.18), 0.6),  # (less red: a lipstick mouth, Fable's seventh review)
    "Masts": material("IoV_HafgufaMastsDriftwood", (0.30, 0.27, 0.24), 0.9),  # (grey driftwood: brown, the sun made it orange lumber, Fable)
    "Rope": material("IoV_HafgufaNetTarred", (0.22, 0.19, 0.16), 1.0),  # (tarred: at 0.45 saturation it was orange tape, Fable)
    "Membrane": material("IoV_HafgufaFinMembrane", (0.22, 0.27, 0.27), 0.8),
    "Kelp": material("IoV_HafgufaKelpWeed", (0.24, 0.29, 0.19), 0.9),
    "Knots": material("IoV_HafgufaKnotsLight", (0.50, 0.72, 0.64), 0.8, 0.0, (0.55, 0.95, 0.80)),  # (half again: the knots never showed at night, Fable)  # (dimmer: white balls, they were)
}

parts_w = {}
def thicken(bm, thick):
    # a back face for each, thick in along each point's own normal, open edges closed: Blender's solidify threw the
    # fin's near-flat corners out tens of metres, the long dark triangle behind her (Fable's sixth review)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    faces0 = list(bm.faces)
    open_ = [tuple(e.verts) for e in bm.edges if e.is_boundary]
    inner = {v: bm.verts.new(v.co - v.normal * thick) for v in list(bm.verts)}
    for f_ in faces0:
        bm.faces.new([inner[v] for v in reversed(f_.verts)])
    for a_, b_ in open_:
        try:
            bm.faces.new((a_, b_, inner[b_], inner[a_]))
        except ValueError:
            pass
def part(name, mat, bm, weigh, thick=None):
    if thick:
        thicken(bm, thick)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = link(name, bm, MAT[mat] if isinstance(mat, str) else MAT[mat[0]])
    if not isinstance(mat, str):
        for m in mat[1:]:
            o.data.materials.append(m)
    parts_w[name] = [norm4(weigh(v.co.copy())) for v in o.data.vertices]
    return o

def grid(rings, closed=True):
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    for r0, r1 in zip(vs, vs[1:]):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    return bm

# the game's weights right under a point (the body's bones only; near the neck, the head's too)
BODY = {idx[n] for n in chain + ["Tail2", "Root"]}
def body_w(p):
    w = rig.weights_near(p, BODY if p.z < -1.6 else BODY | {idx["Bone.004"]})
    return dict((b, x) for b, x in w if x > 0) if w else {idx["Main"]: 1.0}
def mix(a, b, k):
    out_ = {}
    for d, f in ((a, 1.0 - k), (b, k)):
        t = sum(d.values()) or 1.0
        for bone, w in d.items():
            out_[bone] = out_.get(bone, 0.0) + w / t * f
    return out_
def only(name):
    return {idx[name]: 1.0}

# ---- the body: a tube down the spine, as thick as the game's serpent, its cross-section an eel's (taller than wide, a
# keel of a belly); from the neck into the head and out to a point ----
SIDES = 16
def section(z, grow=1.35):  # (thicker than the game's: hers is a longship's hull, the concept's)
    w, top, bot = prof(z)
    w, hh0 = max(w, 0.14), max((top - bot) / 2, 0.12)
    yc, hh = (top + bot) / 2, hh0
    ring = []
    for i in range(SIDES):
        a = math.tau * i / SIDES  # (0: the top)
        s, c = math.sin(a), math.cos(a)
        e = 2.4  # (a squarer section than an ellipse: a heavy body)
        x = math.copysign(abs(s) ** (2 / e), s) * w * grow
        y = math.copysign(abs(c) ** (2 / e), c) * hh * grow
        ring.append(V((x, yc + y, z)))
    return ring
def on_body(z, a, off):
    # a point on the tube's surface at z, round angle a (0: the top), off beyond it
    w, top, bot = prof(z)
    w, hh = max(w, 0.14) * 1.35, max((top - bot) / 2, 0.12) * 1.35
    yc = (top + bot) / 2
    s, c = math.sin(a), math.cos(a)
    e = 2.4
    x = math.copysign(abs(s) ** (2 / e), s) * (w + off)
    y = math.copysign(abs(c) ** (2 / e), c) * (hh + off)
    return V((x, yc + y, z))

body_z = [-0.9 - k * 0.36 for k in range(0, 87)]  # (-0.9 .. -31.9)
rings = [section(z) for z in body_z]
bm = grid(rings)
tip = bm.verts.new((0.0, spine_y(-33.0) + 0.0, -33.0))
last = list(bm.verts)[-(SIDES + 1):-1]
for i in range(SIDES):
    bm.faces.new((last[i], last[(i + 1) % SIDES], tip))
first = list(bm.verts)[:SIDES]
bm.faces.new(list(reversed(first)))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
body = link("Body", bm, MAT["Back"])
for m in ("Hide", "Belly"):
    body.data.materials.append(MAT[m])
for poly in body.data.polygons:
    ny = poly.normal.y
    poly.material_index = 0 if ny > 0.55 else (2 if ny < -0.35 else 1)
def body_weight(p):
    w = body_w(p)
    if p.z > -1.3:  # (into the head)
        w = mix(w, only("Bone.004"), smooth01((p.z + 1.3) / 0.4))
    return w
parts_w["Body"] = [norm4(body_weight(v.co.copy())) for v in body.data.vertices]

# ---- the head: a broad flat skull (on the upper jaw's bone) and a heavy lower jaw (on its own), the mouth's line
# where the jaw hinges; crooked teeth; small eyes; a crown of broken masts and oars; kelp from the jaw ----
HINGE = J["Bone.005"]
mouth_y = HINGE.y + 0.02
def skull_w(z):
    return 0.92 - 0.10 * smooth01((z + 0.6) / 1.2) - 0.45 * smooth01((z - 0.7) / 0.95)
skull_rings = []
for k in range(13):
    z = -1.25 + 2.87 * k / 12
    w = skull_w(z)
    top = mouth_y + 0.95 - 0.35 * smooth01((z + 0.3) / 1.6) - 0.35 * smooth01((z - 0.9) / 0.75)
    ring = []
    for i in range(14):
        a = math.pi * i / 13  # (from one side of the mouth's line, over the top, to the other)
        x = -math.cos(a) * w
        y = mouth_y + max(0.0, math.sin(a)) ** 0.8 * (top - mouth_y)
        if 0 < i < 13 and i % 2 == 0:
            y += 0.0
        ring.append(V((x, y, z)))
    # the palate: a vault from the gums up (flat, open, it was a cardboard model's, the user saw)
    for x_, dy in ((w - 0.07, -0.01), (w * 0.5, 0.13), (0.0, 0.17), (-w * 0.5, 0.13), (-(w - 0.07), -0.01)):
        ring.append(V((x_, mouth_y + dy * smooth01((1.5 - z) / 0.5), z)))
    skull_rings.append(ring)
NS = len(skull_rings[0])
bm = grid(skull_rings)
tipv = bm.verts.new((0.0, mouth_y + 0.12, 1.72))
lastr = list(bm.verts)[-(NS + 1):-1]
for i in range(NS):
    bm.faces.new((lastr[i], lastr[(i + 1) % NS], tipv))
bm.faces.new(list(reversed(list(bm.verts)[:NS])))
skull = part("Skull", ("Back", MAT["Hide"], MAT["Mouth"]), bm, lambda p: mix(only("Bone.004"), body_w(p), smooth01((-0.9 - p.z) / 0.35)))
for poly in skull.data.polygons:
    c = poly.center
    poly.material_index = 2 if (poly.normal.y < -0.35 and abs(c.x) < skull_w(c.z) - 0.05) else (0 if poly.normal.y > 0.45 else 1)

jaw_rings = []
for k in range(11):
    z = -0.78 + 2.3 * k / 10
    w = skull_w(z) * 0.9
    bot = mouth_y - 0.78 + 0.30 * smooth01((z - 0.2) / 1.3)
    ring = []
    for i in range(12):
        a = math.pi * i / 11
        x = math.cos(a) * w
        y = mouth_y - 0.03 - max(0.0, math.sin(a)) ** 0.7 * (mouth_y - 0.03 - bot)
        ring.append(V((x, y, z)))
    # its inside: gums along the edges, a trough with the tongue lying in it
    for x_, dy in ((-(w - 0.06), 0.0), (-w * 0.5, -0.17), (0.0, -0.09), (w * 0.5, -0.17), (w - 0.06, 0.0)):
        ring.append(V((x_, mouth_y - 0.01 + dy * smooth01((1.45 - z) / 0.5), z)))
    jaw_rings.append(ring)
NJ = len(jaw_rings[0])
bm = grid(jaw_rings)
tipv = bm.verts.new((0.0, mouth_y - 0.2, 1.6))
lastr = list(bm.verts)[-(NJ + 1):-1]
for i in range(NJ):
    bm.faces.new((lastr[i], lastr[(i + 1) % NJ], tipv))
bm.faces.new(list(reversed(list(bm.verts)[:NJ])))
jaw = part("Jaw", ("Hide", MAT["Belly"], MAT["Mouth"]), bm, lambda p: only("Bone.005"))
for poly in jaw.data.polygons:
    poly.material_index = 2 if (poly.normal.y > 0.35 and abs(poly.center.x) < skull_w(poly.center.z) * 0.9 - 0.03) else (1 if poly.normal.y < -0.5 else 0)

def cone(base, direction, length, r, sides=5, bend=None):
    d = V(direction).normalized()
    u = d.cross(V((0, 0, 1)))
    if u.length < 1e-3:
        u = d.cross(V((1, 0, 0)))
    u.normalize()
    v = d.cross(u)
    bm = bmesh.new()
    ring = [bm.verts.new(base + (u * math.cos(math.tau * i / sides) + v * math.sin(math.tau * i / sides)) * r) for i in range(sides)]
    tipp = base + d * length + (V(bend) if bend else V((0, 0, 0)))
    t = bm.verts.new(tipp)
    for i in range(sides):
        bm.faces.new((ring[i], ring[(i + 1) % sides], t))
    bm.faces.new(list(reversed(ring)))
    return bm
up_teeth, low_teeth = [], []
for s in (1, -1):
    for k in range(9):
        z = -0.35 + 1.85 * k / 8
        x = s * (skull_w(z) - 0.07)
        ln = (0.17 + 0.12 * (1.0 if k in (6, 7) else rnd.random() * 0.5)) * (0.45 + 0.55 * smooth01((z + 0.4) / 0.7))  # (small at the back: a big one there hung out of the shut mouth, the user saw)
        up_teeth.append(cone(V((x, mouth_y + 0.04, z)), (s * 0.15 * rnd.uniform(-1, 1), -1.0, 0.1), ln, 0.05))
    for k in range(8):
        z = -0.2 + 1.65 * k / 7 + 0.1
        x = s * (skull_w(z) * 0.9 - 0.075)
        ln = (0.2 + 0.1 * rnd.random()) * (0.55 + 0.45 * smooth01((z + 0.2) / 0.6))  # (as big as the upper ones: small, they were studs)
        low_teeth.append(cone(V((x, mouth_y - 0.03, z)), (s * 0.12 * rnd.uniform(-1, 1), 1.0, -0.05), ln, 0.05))
part("TeethUp", "Teeth", merge(up_teeth), lambda p: only("Bone.004"))
# the eyes: modelled, half sunk in her skull under a heavy brow, glowing the drowned's sea-green (painted on, they
# were a few centimetres on a 75 m beast, and fell in the wrong place when the head grew: the user saw none)
MAT["Eyes"] = material("IoV_HafgufaEyesLight", (0.30, 0.55, 0.46), 0.3, 0.0, (0.25, 0.60, 0.48))  # (sea-green and dim: pale and bright, they were a cartoon's, white)
eyes, brows = [], []
for s in (1, -1):
    ez = 0.15
    c = V((s * (skull_w(ez) * 0.84), mouth_y + 0.46, ez))
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.16)  # (0.13 small on her head, 0.2 a cartoon's)
    for v in bm.verts:
        v.co = c + V((v.co.x * 0.75, v.co.y * 0.85, v.co.z * 1.15))
    eyes.append(bm)
    brows.append(tube([tuple(c + V((-s * 0.08, 0.19, 0.28))), tuple(c + V((s * 0.05, 0.23, 0.0))), tuple(c + V((-s * 0.03, 0.18, -0.28)))], 0.1, sides=6))
part("Eyes", "Eyes", merge(eyes), lambda p: only("Bone.004"))
part("Brows", "Back", merge(brows), lambda p: only("Bone.004"))
part("TeethLow", "Teeth", merge(low_teeth), lambda p: only("Bone.005"))

# the crown: a splayed wreck of broken timbers grown into her skull: spars, oars and planks of different lengths and
# thicknesses in two rows, leaning every way, three snapped in the middle, lashed at their feet with one thick rope
# (nine poles of one kind in a row were a comb, a fence, Fable's sixth review)
crown, bands = [], []
feet = []
for k in range(15):
    row = k % 2
    f = (k / 14.0) * 2.0 - 1.0
    base = V((f * 0.6, mouth_y + 0.86 - 0.15 * abs(f) - 0.05 * row, -0.5 - 0.35 * row + 0.2 * math.cos(f * 2.0)))
    jit = math.radians(25)
    d = V((f * 0.55 + rnd.uniform(-jit, jit), 1.0, -0.7 - 0.2 * abs(f) + rnd.uniform(-jit, jit))).normalized()
    ln = rnd.uniform(0.8, 2.6)
    r = rnd.uniform(0.07, 0.16)
    kind = k % 3
    mid = base + d * (ln * 0.5)
    end = base + d * ln
    if k in (2, 7, 11):  # (snapped in the middle)
        end = mid + (d + V((rnd.choice((-1, 1)) * 0.6, -0.3, 0.2))).normalized() * (ln * 0.3)
    pts = [base - d * 0.15, mid, end]
    if kind == 0:
        crown.append(tube([tuple(p) for p in pts], r, sides=6))
    elif kind == 1:
        side_n = d.cross(V((0, 0, 1))).normalized() if abs(d.z) < 0.9 else V((1, 0, 0))
        crown.append(flat_tube([tuple(base - d * 0.15), tuple(mid), tuple(base + d * ln * 0.8), tuple(end)], [0.05, 0.05, 0.16, 0.14], normal=tuple(side_n), sides=4))
    else:
        crown.append(tube([tuple(p) for p in pts], r * 1.2, sides=4))
    feet.append(base + d * 0.2)
cen = sum(feet, V((0, 0, 0))) / len(feet)
lash = [cen + V((math.cos(math.tau * i / 16) * 0.75, 0.0, math.sin(math.tau * i / 16) * 0.5)) for i in range(16)]
bands.append(tube([tuple(p) for p in lash], 0.07, sides=5, closed=True))
lp = cen + V((0.7, -0.05, 0.0))
bands.append(tube([tuple(lp), tuple(lp + V((0.15, -0.5, 0.1))), tuple(lp + V((0.05, -0.8, 0.25)))], 0.05, sides=5))  # (a loop hanging)
part("Masts", "Masts", merge(crown), lambda p: only("Bone.004"))
part("MastRope", "Rope", merge(bands), lambda p: only("Bone.004"))
# barnacles, modelled: blunt cones in four clusters on her skull and at the crown's foot (dots were confetti, Fable)
MAT["Barnacle"] = material("IoV_HafgufaBarnacles", (0.50, 0.48, 0.42), 0.9)
barn = []
for (cx, cy, cz), n_ in (((0.45, mouth_y + 0.78, 0.6), 4), ((-0.4, mouth_y + 0.8, 0.3), 4), ((0.15, mouth_y + 0.9, -0.2), 3), ((-0.2, mouth_y + 0.86, -0.75), 4)):
    for _ in range(n_):
        c_ = V((cx + rnd.uniform(-0.15, 0.15), cy + rnd.uniform(-0.03, 0.05), cz + rnd.uniform(-0.15, 0.15)))
        cb = bmesh.new()
        bmesh.ops.create_cone(cb, cap_ends=True, segments=6, radius1=0.06, radius2=0.022, depth=0.05)
        bmesh.ops.rotate(cb, cent=(0, 0, 0), matrix=Matrix.Rotation(-math.pi / 2, 3, "X"), verts=cb.verts)
        bmesh.ops.translate(cb, vec=c_, verts=cb.verts)
        barn.append(cb)
part("Barnacles", "Barnacle", merge(barn), lambda p: only("Bone.004"))
# the head's planes: a hard ridge from each brow down to the nostril, two nostril bumps, a pale lip band along the upper
# jaw's edge, so the mouth's line reads shut
ridges = []
for s in (1, -1):
    ridges.append(tube([(s * (skull_w(0.15) * 0.8), mouth_y + 0.62, 0.05), (s * (skull_w(0.8) * 0.6), mouth_y + 0.5, 0.8), (s * 0.12, mouth_y + 0.3, 1.45)], 0.06, sides=5))
    nb = bmesh.new()
    bmesh.ops.create_icosphere(nb, subdivisions=1, radius=0.07)
    bmesh.ops.translate(nb, vec=(s * 0.1, mouth_y + 0.25, 1.55), verts=nb.verts)
    ridges.append(nb)
part("Ridges", "Back", merge(ridges), lambda p: only("Bone.004"))
MAT["Lip"] = material("IoV_HafgufaLipBand", (0.48, 0.48, 0.42), 0.8)
lip = []
for s in (1, -1):
    lip.append(tube([(s * (skull_w(z_) - 0.02), mouth_y + 0.06, z_) for z_ in (-0.4, 0.2, 0.8, 1.3, 1.55)], 0.04, sides=4))
part("Lip", "Lip", merge(lip), lambda p: only("Bone.004"))
# kelp from the lower jaw and the chin, flat strips swaying down
kelp = []
for k in range(11):
    f = (k - 5) / 5.0
    z = 0.1 + 1.0 * (1 - abs(f)) * 0.8
    x = f * skull_w(z) * 0.85
    yb = mouth_y - 0.72 + 0.3 * smooth01((z - 0.2) / 1.3)
    ln = rnd.uniform(0.6, 1.25)
    pts = [V((x, yb + 0.05, z)), V((x * 1.05, yb - ln * 0.45, z + 0.06)), V((x * 1.1, yb - ln, z - 0.04))]
    kelp.append(flat_tube([tuple(p) for p in pts], [0.07, 0.06, 0.02], normal=(math.copysign(1, x) if abs(x) > 0.1 else 0.0, 0.0, 1.0 if abs(x) <= 0.1 else 0.3), sides=4))
part("Kelp", "Kelp", merge(kelp), lambda p: only("Bone.005"))

# ---- the fin down her back: one ragged sail, spines leaning back (tallest behind the head, smaller to the tail, each
# its own height), a membrane between them sagging, torn or missing here and there (26 paper triangles, Fable) ----
spines, membranes, mem_bone = [], [], []
prev = None
for k in range(28):
    z = -1.4 - k * 1.02
    if z < -30.5:
        break
    top = on_body(z, 0.0, 0.0).y
    h = (1.6 - 1.2 * (k / 27.0)) * rnd.uniform(0.7, 1.3)
    base = V((0.0, top - 0.06, z))
    tipf = V((0.0, top + h, z - 0.45 * h))
    spines.append(cone(base, tipf - base, (tipf - base).length, 0.09, sides=3))
    if prev is not None and k % 4 != 3:
        pb, pt_, ph = prev
        sag = 0.35 if k % 7 != 5 else 0.18  # (torn to half)
        top0 = pb.lerp(pt_, 0.92)
        top1 = base.lerp(tipf, 0.92)
        mid = top0.lerp(top1, 0.5)
        mid.y = min(top0.y, top1.y) - (min(top0.y, top1.y) - base.y) * (1 - sag)
        bm = bmesh.new()
        # (its corners a little in from the spines: on them, two membranes shared points, the paint's welding of
        # points joined them and every later point took another's weights, flinging the fin out tens of metres)
        pb_, b_ = pb.lerp(base, 0.04), base.lerp(pb, 0.04)
        top0, top1 = top0.lerp(top1, 0.04), top1.lerp(top0, 0.04)
        vs = [bm.verts.new(pb_), bm.verts.new(top0), bm.verts.new(mid), bm.verts.new(top1), bm.verts.new(b_)]
        bm.faces.new(vs)
        membranes.append(bm)
        cen = (pb + base) * 0.5
        w_ = body_w(V((0.0, spine_y(cen.z), cen.z)))
        mem_bone.append((cen, max(w_, key=w_.get)))
    prev = (base, tipf, h)
part("Fins", "Fins", merge(spines), lambda p: body_w(V((p.x, spine_y(p.z), p.z))))
def membrane_w(p):
    # (each membrane on one bone, its middle's: its corners on two tail bones stretched it in the game into a flat
    # wing tens of metres wide, the dark triangle Fable saw)
    c_, b_ = min(mem_bone, key=lambda cb: abs(cb[0].z - p.z) + 0.3 * abs(cb[0].y - p.y))
    return {b_: 1.0}
part("FinMembrane", "Membrane", merge(membranes), membrane_w, thick=0.04)
# ---- the net: thick tarred rope wound round her middle, two ways crossed, over her back and down her sides; its three
# knots, where the drowned's light shows (the mod puts its soul lights there), on Tail3, Tail6, Tail9 ----
ropes = []
Z0, Z1 = -6.0, -18.0
span = math.radians(115)
for fam in (1, -1):
    for k in range(-6, 32):
        z_start = Z0 - k * 0.5
        pts = []
        for i in range(9):
            t = i / 8.0
            a = -span + 2 * span * t
            z = z_start - fam * (t - 0.5) * 1.2
            if z > Z0 + 0.2 or z < Z1 - 0.2:
                continue
            pts.append(on_body(z, a, 0.07))
        if len(pts) >= 3:
            ropes.append(tube([tuple(p) for p in pts], 0.03, sides=5))  # (thin and in half-metre diamonds: thick and a metre wide, straps, Fable)
# its torn edges: a few strands hanging loose down her sides
for k in range(7):
    z = Z0 - 1.5 - k * 2.4
    s = 1 if k % 2 else -1
    p0 = on_body(z, s * span, 0.07)
    L_ = rnd.uniform(1.2, 2.0)
    ropes.append(tube([tuple(p0), tuple(p0 + V((s * 0.15, -0.5 * L_, -0.2))), tuple(p0 + V((s * 0.1, -L_, -0.35)))], 0.03, sides=5))
part("Net", "Rope", merge(ropes), lambda p: body_w(V((p.x * 0.8, p.y, p.z))))
# (a knot: three rings of the net's rope crossed, the light inside showing between them; glowing balls, they were
# "so-so", the user said)
knots, knot_rope, knot_at = [], [], []
for name, a in (("Tail3", 1.1), ("Tail6", -1.1), ("Tail9", 1.1)):
    z = J[name].z - 0.6
    c = on_body(z, a, 0.22)
    knot_at.append((name, c))
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.15)
    for v in bm.verts:
        v.co = c + v.co
    knots.append(bm)
    for axis in (V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))):
        u_ = axis.cross(V((0.3, 0.5, 0.8))).normalized()
        v_ = axis.cross(u_).normalized()
        knot_rope.append(tube([tuple(c + (u_ * math.cos(math.tau * i / 10) + v_ * math.sin(math.tau * i / 10)) * 0.2) for i in range(10)], 0.055, sides=5, closed=True))
def knot_w(p):
    return only(min(knot_at, key=lambda kc: (kc[1] - p).length)[0])
part("Knots", "Knots", merge(knots), knot_w)
part("KnotRope", "Rope", merge(knot_rope), knot_w)

# the head half again as big from the jaw's hinge (small, it read as a fish's, not the concept's crocodile's)
HS = 1.3
for o in scene().objects:
    if o.type == "MESH" and o.name in ("Skull", "Jaw", "TeethUp", "TeethLow", "Masts", "MastRope", "Kelp", "Eyes", "Brows", "Barnacles", "Ridges", "Lip"):
        for v in o.data.vertices:
            v.co = HINGE + (v.co - HINGE) * HS
objects = [o for o in scene().objects if o.type == "MESH"]
print("IoV parts:", ", ".join("%s %d" % (o.name, len(o.data.polygons)) for o in objects))

# ---- previews (IOV_LOOK) ----
preview = os.environ.get("IOV_LOOK")
def look_at(cam, eye, target):
    f = (Vector(target) - Vector(eye)).normalized()
    zc = -f
    upv = Vector((0, 1, 0)) if abs(f.y) < 0.95 else Vector((0, 0, -1))
    xc = upv.cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = Vector(eye)
    cam.matrix_world = m
def shots(prefix, views, colour="MATERIAL"):
    sc = scene()
    cd = bpy.data.cameras.new("Cam")
    cd.type = "ORTHO"
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = colour
    sc.display.shading.show_backface_culling = True
    sc.display.shading.show_cavity = True
    for nm, eye, target, scale, rx, ry in views:
        cd.ortho_scale = scale
        sc.render.resolution_x, sc.render.resolution_y = rx, ry
        look_at(cam, eye, target)
        sc.render.filepath = os.path.join(preview, prefix + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
VIEWS = (("0side", (40.0, 1.0, -15.0), (0.0, 0.5, -15.0), 36.0, 1600, 500),
         ("1top", (0.0, 40.0, -15.0), (0.0, 0.0, -15.0), 36.0, 1600, 500),
         ("2head", (5.0, 2.5, 3.5), (0.0, 0.4, 0.0), 6.0, 700, 600),
         ("3front", (0.0, 1.0, 12.0), (0.0, 0.4, 0.0), 5.0, 600, 600))
if preview:
    shots("hafgufa_", VIEWS)

# ---- painted: her own density (the game's serpent's is about 11 texels a metre; hers, a 1024 picture, about twice:
# Fable's "less for serpents") ----
smooth_shading()
for nm_ in ("Masts", "Net", "MastRope", "KnotRope", "Fins"):  # (flat: wood and rope catch the light in planes, Fable)
    o_ = bpy.data.objects.get(nm_)
    if o_ is not None:
        for p_ in o_.data.polygons:
            p_.use_smooth = False
from _paint import paint
glow = (0.55, 0.95, 0.80)
marks = []
for s in (1, -1):
    eye = HINGE + (V((s * 0.62, mouth_y + 0.52, 0.2)) - HINGE) * HS  # (where the eye is on the head as made bigger)
    marks.append(patch(tuple(eye), 0.13, (0.12, 0.14, 0.15), 1.0, part="Back"))  # (the socket)
    eye_c = HINGE + (V((s * (skull_w(0.15) * 0.84), mouth_y + 0.46, 0.15)) - HINGE) * HS
    # (its pupil: a dark slit down the eye)
    marks.append(patch(tuple(eye_c + V((s * 0.17, 0.0, 0.0))), 0.1, (0.05, 0.08, 0.07), 1.0, part="Eyes", glow=(0.0, 0.0, 0.0)))  # (bigger, on the eye's side: at 0.2 out it barely touched it, a plain cyan ball, Fable's seventh review)  # (a dark pupil, round: a stroke through a small island came out a lightning bolt, Fable)
    marks.append(patch(tuple(HINGE + (V((0.0, mouth_y - 0.12, 0.5)) - HINGE) * HS), 0.55, (0.20, 0.13, 0.13), 0.8, part="Mouth"))  # (the throat darker, deep: a pink smudge in a flat slab read as a stain, Fable's seventh review)
# barnacles: on her skull and the front of her back, pale; a few on the masts
# scales: rows of dark arcs down her sides and back (the game's own scales are painted so, at its size)
# (one arc every 0.8, wider, on the upper flank only; the back plain dark with a lighter line down the spine: thin and
# everywhere they read as a knitted chevron, Fable)
for k in range(40):
    z = -1.2 - k * 0.8
    if z < -31.5:
        break
    for a0 in (-1.5, -0.95, 0.95, 1.5):
        a = a0 + (0.27 if k % 2 else 0.0) * (1 if a0 > 0 else -1)
        pts = [on_body(z + 0.3 * math.cos(t), a + 0.25 * (t - 1.57) / 1.57, 0.0) for t in (0.0, 0.8, 1.57, 2.35, 3.14)]
        marks.append(stroke([tuple(p) for p in pts], 0.07, (0.20, 0.24, 0.25), part="Hide", depth=0.15, outline=False))  # (scale shadow, not near-black dashes: tyre tracks, Fable's seventh review)
marks.append(stroke([tuple(on_body(-1.0 - k * 1.0, 0.0, 0.0)) for k in range(31)], 0.12, (0.30, 0.36, 0.36), part="Back", depth=0.15, outline=False))
# the belly's plates across, the jaw's underside the same
for k in range(78):
    z = -1.0 - k * 0.4
    marks.append(stroke([tuple(on_body(z, math.pi + d, 0.0)) for d in (-0.9, -0.45, 0.0, 0.45, 0.9)], 0.025, (0.44, 0.44, 0.38), part="Belly", depth=0.15, outline=False))
paint(out, "hafgufa", 1024, up=(0.0, 1.0, 0.0), marks=marks, grain=1.6, density=0.15)
if preview:
    shots("hafgufa_tex_", VIEWS, colour="TEXTURE")

def part_name(m):
    return m.name.replace("IoV_Hafgufa", "")
write_skin(out, "hafgufa", rig, objects, lambda o, vi: parts_w[o.name][vi], part_of=part_name)
for o in objects:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "hafgufa", icon_from=(1.0, -0.3, 0.4), icon_roll=0.0, painted=True, size=3.0)
with open(os.path.join(out, "hafgufa_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where the net's knots are, in her body mesh's space: the mod puts the drowned's lights there, RanNet)
    for name, c in knot_at:
        f.write("@knot_%s %.7g %.7g %.7g\n" % ((name,) + tuple(rig.to_mesh @ c)))
