# Kólga, Rán's daughter, the coldest of the nine wave-sisters: she raised the storm the light was lost in; she tests the
# wanderer at sea, speaks, and lets them go. Her own body (the user's choice for the bosses, 2026-12-12) on the
# BonemawSerpent's skeleton, so its swimming and its bite still work. Concept: the user's (fable_reviews/
# kolga_concept_v1.webp, from Fable's sixth review: started from her story, not the host): a long storm-blue serpent,
# a bony narrow skull with swept-back horns and ice-shard teeth, and rising from her skull like a ship's figurehead the
# upper body of a young woman of clear ice, a circlet on her brow, her hair streaming back into a mane of sea-foam down
# the serpent's back; ragged ice blades for fins; icicles at the jaw. Only cold colours; the only light her eyes'.
# The BonemawSerpent's skeleton and bind are the Serpent's to the bone (compared, 2026-12-13), and its own body could
# not be read back: so the body is measured and weighted from the Serpent's dump (Hafgufa's), its space the same.
#   blender --background --factory-startup --python models/kolga.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Hafgufa", "Serpant")  # (the same skeleton and bind as hers: see above)
idx = rig.index
V = Vector
rnd = random.Random(19)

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
    "Back": material("IoV_KolgaBackStorm", (0.16, 0.20, 0.26), 0.7),       # dark storm-blue
    "Hide": material("IoV_KolgaHideSlate", (0.27, 0.32, 0.38), 0.75),      # slate grey-blue
    "Belly": material("IoV_KolgaBellyFrost", (0.50, 0.54, 0.58), 0.85),    # pale grey-blue
    "Blades": material("IoV_KolgaBladesIce", (0.62, 0.74, 0.82), 0.3, 0.1),  # her fins: ragged ice
    "Teeth": material("IoV_KolgaTeethIce", (0.80, 0.86, 0.90), 0.4),
    "Mouth": material("IoV_KolgaMouthCold", (0.18, 0.17, 0.22), 0.6),
    "Ice": material("IoV_KolgaMaidenIce", (0.66, 0.78, 0.88), 0.25, 0.1, (0.06, 0.10, 0.14)),  # her figure: clear ice, a faint cold light in it
    "Face": material("IoV_KolgaMaidenFace", (0.70, 0.81, 0.90), 0.25, 0.1, (0.06, 0.10, 0.14)),
    "Foam": material("IoV_KolgaFoamMane", (0.82, 0.86, 0.88), 1.0),        # her hair, sea-foam
    "Horn": material("IoV_KolgaHornBone", (0.46, 0.50, 0.55), 0.6),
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
    # (narrower than Hafgufa's crocodile's: a long bony skull)
    return 0.74 - 0.10 * smooth01((z + 0.6) / 1.2) - 0.38 * smooth01((z - 0.7) / 0.95)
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
MAT["Eyes"] = material("IoV_KolgaEyesIce", (0.72, 0.86, 0.95), 0.3, 0.0, (0.40, 0.58, 0.72))  # (ice-white, dim)
eyes, brows = [], []
for s in (1, -1):
    ez = 0.15
    c = V((s * (skull_w(ez) * 0.84), mouth_y + 0.46, ez))
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.12)
    for v in bm.verts:
        v.co = c + V((v.co.x * 0.75, v.co.y * 0.85, v.co.z * 1.15))
    eyes.append(bm)
    brows.append(tube([tuple(c + V((-s * 0.08, 0.19, 0.28))), tuple(c + V((s * 0.05, 0.23, 0.0))), tuple(c + V((-s * 0.03, 0.18, -0.28)))], 0.1, sides=6))
part("Eyes", "Eyes", merge(eyes), lambda p: only("Bone.004"))
part("Brows", "Back", merge(brows), lambda p: only("Bone.004"))
part("TeethLow", "Teeth", merge(low_teeth), lambda p: only("Bone.005"))

# her horns: swept back from her brows, bone-grey; a ridge down from each brow to the snout
horns, ridges = [], []
for s in (1, -1):
    base = V((s * skull_w(-0.1) * 0.6, mouth_y + 0.78, -0.15))
    horns.append(cone(base, (s * 0.35, 0.45, -1.0), 1.15, 0.13, sides=6, bend=(s * 0.1, 0.25, 0.0)))
    horns.append(cone(base + V((s * 0.18, -0.12, -0.25)), (s * 0.6, 0.15, -1.0), 0.6, 0.07, sides=5))
    ridges.append(tube([(s * skull_w(0.15) * 0.75, mouth_y + 0.55, 0.05), (s * skull_w(0.8) * 0.55, mouth_y + 0.45, 0.8), (s * 0.1, mouth_y + 0.28, 1.4)], 0.05, sides=5))
part("Horns", "Horn", merge(horns), lambda p: only("Bone.004"))
part("Ridges", "Back", merge(ridges), lambda p: only("Bone.004"))
# icicles under her jaw's edges
icl = []
for s in (1, -1):
    for k in range(6):
        z = -0.5 + 1.6 * k / 5 + rnd.uniform(-0.08, 0.08)
        x = s * (skull_w(z) * 0.88 - 0.02)
        bot = mouth_y - 0.62 + 0.28 * smooth01((z - 0.2) / 1.3)
        icl.append(cone(V((x, bot + 0.1, z)), (0.0, -1.0, 0.05), rnd.uniform(0.15, 0.35), 0.04, sides=4))
part("JawIcicles", "Blades", merge(icl), lambda p: only("Bone.005"))

# ---- the ice maiden: from the top of her skull, as a ship's figurehead, the upper body of a young woman of clear ice,
# leaning a little back, her arms held back along the serpent's neck; on the skull's bone (models/_face.py for her face)
from _face import shape_face, split_faces, lock
MZ = -0.38  # (her middle, over the back of the skull)
mpts, mrad, medges = [], [], []
def mpt(p, r, link_=None):
    mpts.append(V(p)); mrad.append(r if isinstance(r, tuple) else (r, r))
    if link_ is not None:
        medges.append((link_, len(mpts) - 1))
    return len(mpts) - 1
m0 = mpt((0.0, mouth_y + 0.82, MZ + 0.02), (0.2, 0.16))
m1 = mpt((0.0, mouth_y + 0.98, MZ), (0.12, 0.09), m0)
m2 = mpt((0.0, mouth_y + 1.2, MZ - 0.02), (0.16, 0.11), m1)
m3 = mpt((0.0, mouth_y + 1.38, MZ - 0.04), (0.13, 0.09), m2)
m4 = mpt((0.0, mouth_y + 1.47, MZ - 0.04), 0.045, m3)  # (a shorter neck, a bigger head: a long neck and a small head, first)
# (her head made apart below: an egg narrowing to her chin; the skin's points made a tube of it, then a box)
for s in (1, -1):
    sh_ = mpt((s * 0.17, mouth_y + 1.36, MZ - 0.05), 0.055, m3)
    el_ = mpt((s * 0.3, mouth_y + 1.12, MZ - 0.28), 0.045, sh_)
    wr_ = mpt((s * 0.33, mouth_y + 0.93, MZ - 0.55), 0.035, el_)
    mpt((s * 0.33, mouth_y + 0.86, MZ - 0.68), (0.04, 0.02), wr_)
me = bpy.data.meshes.new("Maiden")
me.from_pydata([tuple(p) for p in mpts], medges, [])
mob = bpy.data.objects.new("MaidenSk", me)
scene().collection.objects.link(mob)
sk = mob.modifiers.new("Skin", "SKIN")
sk.branch_smoothing = 0.5
for i, r in enumerate(mrad):
    sv = me.skin_vertices[0].data[i]
    sv.radius = r
    sv.use_root = (i == m0)
sb_ = mob.modifiers.new("Smooth", "SUBSURF")
sb_.levels = sb_.render_levels = 2
dg = bpy.context.evaluated_depsgraph_get()
mme = bpy.data.meshes.new_from_object(mob.evaluated_get(dg))
bpy.data.objects.remove(mob)
bm = bmesh.new()
bm.from_mesh(mme)
# her head: an egg, narrowing to the chin, its face's planes cut in (models/_face.py)
HEAD_C = V((0.0, mouth_y + 1.575, MZ - 0.01))
hb = bmesh.new()
bmesh.ops.create_icosphere(hb, subdivisions=3, radius=1.0)
for v in hb.verts:
    x, y, z = v.co
    y_ = y * 0.112
    taper = 1.0 - 0.32 * max(0.0, -y) ** 1.3  # (narrower to the chin)
    v.co = HEAD_C + V((x * 0.084 * taper, y_, z * 0.094 * (1.0 - 0.15 * max(0.0, -y))))
M_EYE_Y = HEAD_C.y + 0.012
fz_ = max(v.co.z for v in hb.verts if abs(v.co.x) < 0.012 and abs(v.co.y - M_EYE_Y) < 0.015)
M_EYE = V((0.0, M_EYE_Y, fz_))
shape_face([v.co for v in hb.verts], M_EYE, 0.22, (0, 0, 1), (0, 1, 0),
           dict(brow=0.05, socket=0.05, nose=0.11, nose_w=0.075, cheek=0.035, hollow=0.015, chin=0.03, mouth=0.03, nose_len=0.24))
# (a woman's shape: her chest)
for v in bm.verts:
    p = v.co
    if abs(p.y - (mouth_y + 1.22)) < 0.08 and p.z > MZ:
        for s in (1, -1):
            d = ((p.x - s * 0.07) ** 2 + ((p.y - (mouth_y + 1.22)) * 1.2) ** 2) ** 0.5
            if d < 0.08:
                p.z += (0.08 - d) * 0.6
face_polys = [f_ for f_ in hb.faces if f_.calc_center_median().z > M_EYE.z - 0.07 and f_.calc_center_median().y > HEAD_C.y - 0.105]
fbm = bmesh.new()
remap = {}
for f_ in face_polys:
    vs = []
    for v in f_.verts:
        if v.index not in remap:
            remap[v.index] = fbm.verts.new(v.co)
        vs.append(remap[v.index])
    fbm.faces.new(vs)
bmesh.ops.delete(hb, geom=face_polys, context="FACES_ONLY")
part("MaidenHead", "Ice", hb, lambda p: only("Bone.004"))
part("Maiden", "Ice", bm, lambda p: only("Bone.004"))
part("MaidenFace", "Face", fbm, lambda p: only("Bone.004"))
bpy.data.meshes.remove(mme)
# her eyes: pale, lit; her circlet of ice; her hair streaming back from her head into the foam
MAT["MaidenEyes"] = material("IoV_KolgaMaidenEyes", (0.80, 0.90, 0.97), 0.2, 0.0, (0.55, 0.72, 0.85))
meyes = []
for s in (1, -1):
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=1, radius=0.0095)
    bmesh.ops.scale(e, vec=(1.0, 0.6, 0.5), verts=e.verts)
    bmesh.ops.translate(e, vec=(s * 0.03, M_EYE_Y, M_EYE.z - 0.004), verts=e.verts)
    meyes.append(e)
part("MaidenEyes", "MaidenEyes", merge(meyes), lambda p: only("Bone.004"))
HC_ = HEAD_C + V((0.0, 0.0, -0.01))
circ = [HC_ + V((math.sin(math.tau * i / 16) * 0.083, 0.05 + 0.015 * math.cos(math.tau * i / 16), math.cos(math.tau * i / 16) * 0.093)) for i in range(16)]  # (on her brow: wider, it hung round her head as a halo)
part("Circlet", "Blades", tube([tuple(p) for p in circ], 0.012, sides=4, closed=True), lambda p: only("Bone.004"))
hair = []
for k in range(14):
    a = math.pi * (0.55 + 0.9 * k / 13)  # (round the back of her head, from ear to ear)
    root = HC_ + V((math.sin(a) * 0.075, 0.04 - 0.03 * abs(math.cos(a)), math.cos(a) * 0.075))
    out_ = V((math.sin(a), 0.0, min(0.0, math.cos(a))))
    pts = [root, root + out_ * 0.04 + V((0.0, -0.1, -0.1)), root + out_ * 0.08 + V((0.0, -0.3, -0.32)), root + out_ * 0.1 + V((0.0, -0.5, -0.62)), root + out_ * 0.1 + V((0.0, -0.62, -0.95))]
    hair.append(lock(pts, [0.03, 0.05, 0.055, 0.045, 0.025], lambda p: V((p.x - HC_.x, 0.3, p.z - HC_.z)), depth=0.45))  # (full and falling down her back: thin, they were ribbons)
part("Hair", "Foam", merge(hair), lambda p: only("Bone.004"))
GLOW_AT = V((0.0, mouth_y + 1.25, MZ + 0.25))
# (a third bigger about where she rises from the skull: small, she was a doll on the serpent's head)
MSC, MBASE = 1.35, V((0.0, mouth_y + 0.8, MZ))
for o in scene().objects:
    if o.type == "MESH" and o.name in ("Maiden", "MaidenHead", "MaidenFace", "MaidenEyes", "Circlet", "Hair"):
        for v in o.data.vertices:
            v.co = MBASE + (v.co - MBASE) * MSC
GLOW_AT = MBASE + (GLOW_AT - MBASE) * MSC
M_EYE_Y = MBASE.y + (M_EYE_Y - MBASE.y) * MSC
M_EYE = MBASE + (M_EYE - MBASE) * MSC
# ---- her fins: ragged blades of ice down her back, each its own height and lean, some cracked; no two share a point
# (Hafgufa's membranes did, and the paint's welding flung them out) ----
blades, bice = [], []
for k in range(30):
    z = -2.8 - k * 0.92 + rnd.uniform(-0.12, 0.12)  # (from behind her figure: the first stood up behind her head as a pillar)
    if z < -29.5:
        break
    top = on_body(z, 0.0, 0.0).y
    h = (1.5 - 1.1 * (k / 29.0)) * rnd.uniform(0.6, 1.3)
    if k % 9 == 4:
        h *= 0.45  # (broken off)
    lean_ = rnd.uniform(0.35, 0.7)
    b0, b1 = V((0.0, top - 0.08, z + 0.32)), V((0.0, top - 0.08, z - 0.32))
    tip_ = V((rnd.uniform(-0.05, 0.05), top + h, z - lean_ * h))
    bm = bmesh.new()
    vs = [bm.verts.new(b0), bm.verts.new(b1), bm.verts.new(tip_)]
    if k % 5 == 2:  # (cracked: a notch in its back edge)
        nv = bm.verts.new(b1.lerp(tip_, 0.5) + V((0.0, -0.05, 0.12)))
        bm.faces.new((vs[0], vs[1], nv, vs[2]))
    else:
        bm.faces.new(vs)
    blades.append(bm)
    if k % 3 == 1:
        bice.append(cone(b1.lerp(tip_, 0.3) + V((0.0, 0.0, -0.03)), (0.0, -1.0, -0.2), rnd.uniform(0.12, 0.25), 0.03, sides=4))
part("Blades", "Blades", merge(blades), lambda p: body_w(V((p.x, spine_y(p.z), p.z))), thick=0.05)
part("BladeIcicles", "Blades", merge(bice), lambda p: body_w(V((p.x, spine_y(p.z), p.z))))
# ---- the foam: her hair's mane running on down her back from her neck, tufts of white sea-foam, thinning to the tail ----
foam = []
for k in range(26):
    z = -0.9 - k * 0.5 + rnd.uniform(-0.1, 0.1)
    for side_ in (-1, 1):
        a = side_ * rnd.uniform(0.25, 0.55)
        base = on_body(z, a, -0.04)
        n_ = (base - V((0.0, spine_y(z), z))).normalized()
        L = (0.55 - 0.4 * k / 25.0) * rnd.uniform(0.7, 1.2)
        d = (n_ * 0.6 + V((0.0, 0.25, -0.75))).normalized()
        foam.append(cone(base, d, L, 0.11 * (1 - 0.5 * k / 25.0), sides=4, bend=(side_ * 0.05, -0.05, -0.1)))
part("Foam", "Foam", merge(foam), lambda p: body_w(V((p.x, spine_y(p.z), p.z))))
# the head half again as big from the jaw's hinge (small, it read as a fish's, not the concept's crocodile's)
HS = 1.3
for o in scene().objects:
    if o.type == "MESH" and o.name in ("Skull", "Jaw", "TeethUp", "TeethLow", "Eyes", "Brows", "Ridges", "Horns", "JawIcicles", "Maiden", "MaidenHead", "MaidenFace", "MaidenEyes", "Circlet", "Hair"):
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
    shots("kolga_", VIEWS)

# ---- painted: her own density (the game's serpent's is about 11 texels a metre; hers, a 1024 picture, about twice:
# Fable's "less for serpents") ----
smooth_shading()
for nm_ in ("Blades", "BladeIcicles", "JawIcicles", "MaidenFace", "Horns", "Foam"):  # (flat: ice and bone catch the light in planes)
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
    marks.append(patch(tuple(eye_c + V((s * 0.2, 0.0, 0.0))), 0.07, (0.05, 0.08, 0.07), 1.0, part="Eyes", glow=(0.0, 0.0, 0.0)))  # (a dark pupil, round: a stroke through a small island came out a lightning bolt, Fable)
    marks.append(patch(tuple(HINGE + (V((0.0, mouth_y - 0.12, 0.5)) - HINGE) * HS), 0.45, (0.30, 0.28, 0.34), 0.8, part="Mouth"))  # (the tongue, cold)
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
        marks.append(stroke([tuple(p) for p in pts], 0.07, (0.12, 0.14, 0.15), part="Hide", depth=0.15, outline=False))
marks.append(stroke([tuple(on_body(-1.0 - k * 1.0, 0.0, 0.0)) for k in range(31)], 0.14, (0.58, 0.66, 0.72), part="Back", depth=0.15, outline=False))  # (frost down her spine)
# the belly's plates across, the jaw's underside the same
for k in range(78):
    z = -1.0 - k * 0.4
    marks.append(stroke([tuple(on_body(z, math.pi + d, 0.0)) for d in (-0.9, -0.45, 0.0, 0.45, 0.9)], 0.025, (0.40, 0.44, 0.48), part="Belly", depth=0.15, outline=False))
# her face: brows a darker blue, lids, the nose's bridge lit, pale lips (models/_face.py; at its own density)
def mz(x, y):
    p = HINGE + (V((x, y, 0.0)) - HINGE) * HS
    return tuple(V((p.x, p.y, HINGE.z + (M_EYE.z + 0.01 - HINGE.z) * HS)))
# (no painted lines on her face: at its size they came out as dark smudges; her face is its planes, her eyes lit)
paint(out, "kolga", 1024, up=(0.0, 1.0, 0.0), marks=marks, grain=0.8, density=0.15, grain_cap=(0.3, 0.12), densities={"MaidenFace": 6.0, "Maiden": 2.5, "Eyes": 2.0})
if preview:
    shots("kolga_tex_", VIEWS, colour="TEXTURE")
    shots("kolga_texmaiden_", (("0front", (0.0, 2.2, 8.0), (0.0, 2.0, -0.4), 2.2, 600, 700), ("1side", (6.0, 2.2, 1.0), (0.0, 2.0, -0.4), 2.2, 600, 700), ("2face", (0.0, 2.35, 6.0), (0.0, 2.3, -0.4), 0.7, 600, 600)), colour="TEXTURE")

def part_name(m):
    return m.name.replace("IoV_Kolga", "")
write_skin(out, "kolga", rig, objects, lambda o, vi: parts_w[o.name][vi], part_of=part_name)
for o in objects:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "kolga", icon_from=(1.0, -0.3, 0.4), icon_roll=0.0, painted=True, size=3.0)
with open(os.path.join(out, "kolga_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where her figure's heart is, in her body mesh's space: the mod puts her cold light there)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ (HINGE + (GLOW_AT - HINGE) * HS)))
