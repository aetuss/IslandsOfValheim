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
    "Ice": material("IoV_KolgaMaidenIce", (0.80, 0.77, 0.72), 0.6, 0.0),  # (matt, and warmer than she should look: the game's cyan shade made her pale grey a saturated blue doll; this lands as pale ice)  # her figure: pale ice (with a light of its own and bluer, the game's sky made her a saturated blue doll)
    "Face": material("IoV_KolgaMaidenFace", (0.82, 0.79, 0.74), 0.6, 0.0),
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

# ---- the head: a dragon's, the concept's (made again, 2026-12-13: the first was Hafgufa's long flat crocodile's
# again, the user saw): broad at the cheeks, a heavy brow, a short snout stepping down from it; a skull on the upper
# jaw's bone and a jaw on its own, the mouth's line where the jaw hinges; fangs; horns swept back from behind the brow
HINGE = J["Bone.005"]
mouth_y = HINGE.y + 0.02
SNOUT = 1.2
def nape(z):
    # (the back of her skull narrowing into the neck: it ended square, a box's back, the user's concept has none)
    return smooth01((-0.75 - z) / 0.5)
def skull_w(z):
    return (0.72 - 0.06 * smooth01((z + 0.4) / 0.8) - 0.30 * smooth01((z - 0.35) / 0.85)) * (1.0 - 0.3 * nape(z))
def skull_top(z):
    return mouth_y + 0.86 + 0.14 * smooth01((z + 1.1) / 0.9) - 0.20 * smooth01((z - 0.05) / 0.35) - 0.22 * smooth01((z - 0.5) / 0.7) - 0.3 * nape(z)
skull_rings = []
for k in range(13):
    z = -1.25 + (SNOUT + 1.25) * k / 12
    w = skull_w(z)
    top = skull_top(z)
    ring = []
    for i in range(14):
        a = math.pi * i / 13  # (from one side of the mouth's line, over the top, to the other)
        x = -math.cos(a) * w * (1.0 - 0.28 * math.sin(a))  # (a wedge: the crown narrower than the jaws, a dragon's, not a ball)
        y = mouth_y + max(0.0, math.sin(a)) ** 0.7 * (top - mouth_y)
        ring.append(V((x, y, z)))
    # the palate: a vault from the gums up
    for x_, dy in ((w - 0.07, -0.01), (w * 0.5, 0.13), (0.0, 0.17), (-w * 0.5, 0.13), (-(w - 0.07), -0.01)):
        ring.append(V((x_, mouth_y + dy * smooth01((SNOUT + 0.1 - z) / 0.4), z)))
    skull_rings.append(ring)
NS = len(skull_rings[0])
bm = grid(skull_rings)
tipv = bm.verts.new((0.0, mouth_y + 0.2, SNOUT + 0.12))
lastr = list(bm.verts)[-(NS + 1):-1]
for i in range(NS):
    bm.faces.new((lastr[i], lastr[(i + 1) % NS], tipv))
bm.faces.new(list(reversed(list(bm.verts)[:NS])))
skull = part("Skull", ("Back", MAT["Hide"], MAT["Mouth"]), bm, lambda p: mix(only("Bone.004"), body_w(p), smooth01((-0.9 - p.z) / 0.35)))
for poly in skull.data.polygons:
    c = poly.center
    poly.material_index = 2 if (poly.normal.y < -0.35 and abs(c.x) < skull_w(c.z) - 0.05) else (0 if poly.normal.y > 0.45 else 1)

def jaw_bot(z):
    return mouth_y - 0.74 + 0.36 * smooth01((z - 0.1) / 1.0)
jaw_rings = []
for k in range(11):
    z = -0.78 + 1.88 * k / 10
    w = skull_w(z) * 0.9
    bot = jaw_bot(z)
    ring = []
    for i in range(12):
        a = math.pi * i / 11
        x = math.cos(a) * w
        y = mouth_y - 0.03 - max(0.0, math.sin(a)) ** 0.7 * (mouth_y - 0.03 - bot)
        ring.append(V((x, y, z)))
    # its inside: gums along the edges, a trough with the tongue lying in it
    for x_, dy in ((-(w - 0.06), 0.0), (-w * 0.5, -0.17), (0.0, -0.09), (w * 0.5, -0.17), (w - 0.06, 0.0)):
        ring.append(V((x_, mouth_y - 0.01 + dy * smooth01((1.15 - z) / 0.4), z)))
    jaw_rings.append(ring)
NJ = len(jaw_rings[0])
bm = grid(jaw_rings)
tipv = bm.verts.new((0.0, mouth_y - 0.2, 1.18))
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
    for k in range(8):
        z = -0.3 + 1.35 * k / 7
        x = s * (skull_w(z) - 0.07)
        ln = (0.15 + 0.1 * rnd.random()) * (0.5 + 0.5 * smooth01((z + 0.4) / 0.7))
        if k == 6:
            ln = 0.42  # (her fangs, the concept's)
        up_teeth.append(cone(V((x, mouth_y + 0.04, z)), (s * 0.12 * rnd.uniform(-1, 1), -1.0, 0.08), ln, 0.05 if k != 6 else 0.07))
    for k in range(7):
        z = -0.2 + 1.2 * k / 6
        x = s * (skull_w(z) * 0.9 - 0.075)
        ln = (0.18 + 0.1 * rnd.random()) * (0.55 + 0.45 * smooth01((z + 0.2) / 0.6))
        if k == 5:
            ln = 0.32
        low_teeth.append(cone(V((x, mouth_y - 0.03, z)), (s * 0.12 * rnd.uniform(-1, 1), 1.0, -0.05), ln, 0.05 if k != 5 else 0.065))
part("TeethUp", "Teeth", merge(up_teeth), lambda p: only("Bone.004"))
part("TeethLow", "Teeth", merge(low_teeth), lambda p: only("Bone.005"))
# the eyes: half sunk under the heavy brow, ice-white, dim; brows over them
MAT["Eyes"] = material("IoV_KolgaEyesIce", (0.72, 0.86, 0.95), 0.3, 0.0, (0.40, 0.58, 0.72))
EYE_Z = 0.12
EYE_C = {}
eyes, brows = [], []
for s in (1, -1):
    c = V((s * skull_w(EYE_Z) * 0.72, mouth_y + 0.62, EYE_Z))  # (in the wedge's side)
    EYE_C[s] = c
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.13)
    for v in bm.verts:
        v.co = c + V((v.co.x * 0.7, v.co.y * 0.72, v.co.z * 1.2))
    eyes.append(bm)
    brows.append(tube([tuple(c + V((-s * 0.07, 0.17, 0.34))), tuple(c + V((s * 0.05, 0.23, 0.02))), tuple(c + V((-s * 0.02, 0.2, -0.32)))], 0.11, sides=6))
part("Eyes", "Eyes", merge(eyes), lambda p: only("Bone.004"))
part("Brows", "Back", merge(brows), lambda p: only("Bone.004"))
# her horns: two great ones swept back and up from behind the brow, a smaller pair under them; spikes back from the
# cheeks and the jaw's corners; a ridge from each brow down the snout
horns, ridges, cheek, jspikes = [], [], [], []
for s in (1, -1):
    horns.append(cone(V((s * 0.66, mouth_y + 0.62, 0.0)), (s * 0.4, 0.5, -1.0), 1.85, 0.17, sides=7, bend=(s * 0.06, 0.45, 0.0)))  # (beside her hips, as the concept's: behind her they were lost; clear of her fists)
    horns.append(cone(V((s * 0.56, mouth_y + 0.55, -0.5)), (s * 0.6, 0.15, -1.0), 0.9, 0.1, sides=6))
    cheek.append(cone(V((s * 0.66, mouth_y + 0.25, -0.5)), (s * 0.7, -0.1, -1.0), 0.6, 0.08, sides=5))
    cheek.append(cone(V((s * 0.62, mouth_y + 0.42, -0.85)), (s * 0.6, 0.15, -1.0), 0.5, 0.07, sides=5))
    jspikes.append(cone(V((s * 0.56, mouth_y - 0.45, -0.6)), (s * 0.5, -0.45, -1.0), 0.45, 0.07, sides=5))
    ridges.append(tube([(s * 0.3, skull_top(0.3) - 0.03, 0.3), (s * 0.2, skull_top(0.8) - 0.02, 0.8), (s * 0.12, skull_top(1.12) - 0.01, 1.12)], 0.045, sides=5))
part("Horns", "Horn", merge(horns), lambda p: only("Bone.004"))
part("CheekSpikes", "Horn", merge(cheek), lambda p: only("Bone.004"))
part("JawSpikes", "Horn", merge(jspikes), lambda p: only("Bone.005"))
part("Ridges", "Back", merge(ridges), lambda p: only("Bone.004"))
# icicles under her jaw's edges
icl = []
for s in (1, -1):
    for k in range(6):
        z = -0.5 + 1.4 * k / 5 + rnd.uniform(-0.08, 0.08)
        x = s * (skull_w(z) * 0.88 - 0.02)
        icl.append(cone(V((x, jaw_bot(z) + 0.16, z)), (0.0, -1.0, 0.05), rnd.uniform(0.15, 0.35), 0.04, sides=4))
part("JawIcicles", "Blades", merge(icl), lambda p: only("Bone.005"))

# ---- the ice maiden (made again, 2026-12-13: the first was a small doll of soft lumps, nothing of the concept's, the
# user saw). Built at a woman's size in her own frame (her waist at 0, y up, her front +z), faceted ice as the concept
# draws her: a slender waist, a woman's chest, broad shoulders, her arms down and a little out and back, a strong
# face, long hair falling down her back and blown to one side, a pointed circlet; then set on the back of the skull
# a giant's size, leaning a little back. All on the skull's bone (models/_face.py for her face)
from _face import shape_face, lock, lids
MAT["Hair"] = material("IoV_KolgaMaidenHair", (0.82, 0.80, 0.76), 0.65, 0.0)
MAT["Circlet"] = material("IoV_KolgaCirclet", (0.50, 0.62, 0.74), 0.25, 0.2)
TORSO = [  # (y, half width, half depth, front-back shift, chest)
    (-0.16, 0.165, 0.115, -0.010, 0.0),
    (-0.06, 0.142, 0.099, 0.000, 0.0),
    (0.00, 0.117, 0.084, 0.000, 0.0),   # (her waist)
    (0.07, 0.111, 0.083, 0.000, 0.0),
    (0.14, 0.121, 0.087, 0.005, 0.006),
    (0.185, 0.132, 0.093, 0.008, 0.022),
    (0.225, 0.141, 0.095, 0.008, 0.034),
    (0.262, 0.150, 0.095, 0.006, 0.024),
    (0.300, 0.160, 0.092, 0.002, 0.009),
    (0.340, 0.166, 0.086, -0.004, 0.0),
    (0.370, 0.163, 0.079, -0.008, 0.0),  # (her shoulders: the arms' tops round them)
    (0.390, 0.146, 0.069, -0.010, 0.0),
    (0.408, 0.118, 0.062, -0.010, 0.0),
    (0.426, 0.087, 0.057, -0.008, 0.0),   # (the slope of her neck into her shoulders)
    (0.446, 0.062, 0.052, -0.006, 0.0),
    (0.470, 0.051, 0.048, -0.005, 0.0),
    (0.520, 0.046, 0.045, 0.000, 0.0),
    (0.580, 0.043, 0.043, 0.000, 0.0),   # (up into her head)
]
TS, TE = 24, 2.15
def torso_ring(y, a, b, zc, chest):
    ring = []
    for i in range(TS):
        t = math.tau * i / TS  # (0: her front)
        s_, c_ = math.sin(t), math.cos(t)
        x = math.copysign(abs(s_) ** (2 / TE), s_) * a
        z = zc + math.copysign(abs(c_) ** (2 / TE), c_) * b
        if c_ > 0 and chest:
            for sd in (-1, 1):
                z += chest * math.exp(-((x - sd * 0.066) / 0.056) ** 2) * c_ ** 0.5
        ring.append(V((x, y, z)))
    return ring
def torso_r(phi, y):
    # how far her body reaches from her middle at height y, round angle phi (0: her front)
    if y <= TORSO[0][0]:
        a, b = TORSO[0][1], TORSO[0][2]
    elif y >= TORSO[-1][0]:
        a, b = TORSO[-1][1], TORSO[-1][2]
    else:
        for r0, r1 in zip(TORSO, TORSO[1:]):
            if r0[0] <= y <= r1[0]:
                f = (y - r0[0]) / (r1[0] - r0[0])
                a, b = r0[1] + (r1[1] - r0[1]) * f, r0[2] + (r1[2] - r0[2]) * f
                break
    s_, c_ = abs(math.sin(phi)), abs(math.cos(phi))
    return 1.0 / ((s_ / a) ** TE + (c_ / b) ** TE) ** (1.0 / TE)
# ---- her pose (2026-12-22: the same on both sides and straight up, "like a pole", the user): she leans out over the
# serpent's brow from her hips, her back arched, her right shoulder forward and up with that arm, her head turned back
# level to look ahead; made straight, then bent: her middle's line, turned a little at each height (degrees)
BEND = {  # height: how far she leans forward, tilts to her left, turns (her right shoulder forward)
    "lean": ((-0.16, 16.0), (0.0, 13.0), (0.14, 3.0), (0.30, -9.0), (0.40, -3.0), (0.48, 7.0), (0.90, 7.0)),
    "tilt": ((-0.16, -8.0), (0.02, -6.0), (0.18, 3.0), (0.34, 9.0), (0.42, 5.0), (0.48, -6.0), (0.90, -6.0)),
    "turn": ((-0.16, 4.0), (0.05, -4.0), (0.33, -23.0), (0.41, -16.0), (0.48, 6.0), (0.90, 6.0)),
}
def bend(which, y):
    k = BEND[which]
    if y <= k[0][0]:
        return k[0][1]
    for (y0, a0), (y1, a1) in zip(k, k[1:]):
        if y <= y1:
            return a0 + (a1 - a0) * smooth01((y - y0) / (y1 - y0))
    return k[-1][1]
def turn_at(y):
    return (Matrix.Rotation(math.radians(bend("turn", y)), 3, "Y") @ Matrix.Rotation(math.radians(bend("tilt", y)), 3, "Z")
            @ Matrix.Rotation(math.radians(bend("lean", y)), 3, "X"))
MID, MSTEP, MLO = [], 0.005, -0.2
_c = V((0.0, 0.0, 0.0))
for _k in range(40, 0, -1):  # (down from her waist, which stays where it was)
    _c = _c - turn_at(MLO + (_k - 0.5) * MSTEP) @ V((0.0, MSTEP, 0.0))
for _k in range(0, 221):
    MID.append(_c.copy())
    _c = _c + turn_at(MLO + (_k + 0.5) * MSTEP) @ V((0.0, MSTEP, 0.0))
def middle(y):
    q = max(0.0, min(len(MID) - 1.001, (y - MLO) / MSTEP))
    return MID[int(q)].lerp(MID[int(q) + 1], q - int(q))
def pose(p):
    return middle(p.y) + turn_at(p.y) @ V((p.x, 0.0, p.z))
def height_of(p):
    # the height a posed point of her body had before (its nearest on her middle's line)
    return MLO + MSTEP * min(range(len(MID)), key=lambda k: (MID[k] - p).length_squared)
# her own joints (bones the serpent hasn't: the mod hangs them on its skull and moves them, src/KolgaMaiden.cs): her
# waist, her chest, her head, her hair, her right arm's shoulder and elbow
MB = {n: len(rig.bones) + i for i, n in enumerate(("Waist", "Chest", "Head", "Hair", "Arm", "Fore"))}
def w_up(y):
    # which of them a point at this height goes with
    w = mix(only("Bone.004"), {MB["Waist"]: 1.0}, smooth01((y + 0.05) / 0.13))
    w = mix(w, {MB["Chest"]: 1.0}, smooth01((y - 0.11) / 0.16))
    return mix(w, {MB["Head"]: 1.0}, smooth01((y - 0.42) / 0.07))
mparts = {}
bm = grid([torso_ring(*r) for r in TORSO])
lo = bm.verts.new((0.0, TORSO[0][0] - 0.02, TORSO[0][3]))
hi = bm.verts.new((0.0, TORSO[-1][0] + 0.01, 0.0))
vl = list(bm.verts)
first, last = vl[:TS], vl[len(TORSO) * TS - TS:len(TORSO) * TS]
for i in range(TS):
    bm.faces.new((first[(i + 1) % TS], first[i], lo))
    bm.faces.new((last[i], last[(i + 1) % TS], hi))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for v in bm.verts:
    v.co = pose(v.co)
torso_bm = bm

def limb(path, sides=8):
    # a tube along path [(point, across, through)], its broad side across her front-back (z)
    bm = bmesh.new()
    rings = []
    n = len(path)
    for k, (p, a, b) in enumerate(path):
        p = V(p)
        d = (V(path[min(k + 1, n - 1)][0]) - V(path[max(k - 1, 0)][0])).normalized()
        w = V((0.0, 0.0, 1.0))
        w = (w - d * w.dot(d)).normalized()
        o = d.cross(w)
        rings.append([bm.verts.new(p + w * math.cos(math.tau * i / sides) * a + o * math.sin(math.tau * i / sides) * b) for i in range(sides)])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
# her left arm bent down, its fist at her hip holding the serpent's mane; her right raised and out over the sea, bent, its
# hand open: she commands the waves (the user's: both out and open she stood in a T, a doll in a shop window; both at her
# hips, the same on both sides, she was a pole)
FIST = V((0.178, -0.024, 0.05))
def moved(s):
    a = V((s * 0.148, 0.355, -0.012))
    return pose(a) - a
ARM_L = [((0.148, 0.366, -0.012), 0.050, 0.048), ((0.184, 0.338, -0.020), 0.050, 0.047), ((0.208, 0.280, -0.045), 0.042, 0.040),
         ((0.228, 0.215, -0.070), 0.036, 0.035), ((0.238, 0.165, -0.084), 0.032, 0.031), ((0.230, 0.112, -0.062), 0.035, 0.032),
         ((0.213, 0.060, -0.022), 0.029, 0.026), ((0.196, 0.014, 0.020), 0.022, 0.020), ((0.184, -0.012, 0.040), 0.022, 0.021)]
path_l = []
for k, (p, a, b) in enumerate(ARM_L):  # (its shoulder with her body, its fist where the mane is)
    path_l.append((V((-p[0], p[1], p[2])) + moved(-1) * (1.0 - smooth01(k / (len(ARM_L) - 1.0))), a, b))
SHO = pose(V((0.150, 0.352, -0.012)))
# (2026-12-22, the user: "will one arm always stay up?": it is made low, her hand easy before her over the sea; the mod
# lifts it for her blow and her wave, src/KolgaMaiden.cs, which knows this way of the upper arm)
ELB = SHO + V((0.66, -0.66, 0.30)).normalized() * 0.195
WRI = ELB + V((0.10, -0.34, 0.92)).normalized() * 0.180
IN_R = pose(V((0.085, 0.350, -0.010)))  # (from inside her chest: begun at the shoulder, the arm was a pipe set against it)
path_l.insert(0, (pose(V((-0.085, 0.350, -0.010))), 0.040, 0.044))
path_r = [(IN_R, 0.040, 0.044), (SHO, 0.050, 0.049), (SHO.lerp(ELB, 0.22), 0.049, 0.047), (SHO.lerp(ELB, 0.5), 0.041, 0.039), (SHO.lerp(ELB, 0.8), 0.034, 0.033),
          (ELB, 0.033, 0.032), (ELB.lerp(WRI, 0.3), 0.034, 0.031), (ELB.lerp(WRI, 0.7), 0.027, 0.024), (WRI, 0.020, 0.018)]
arms = [limb([(tuple(p), a, b) for p, a, b in path_l], 12), limb([(tuple(p), a, b) for p, a, b in path_r], 12)]
fist = bmesh.new()
bmesh.ops.create_icosphere(fist, subdivisions=2, radius=0.031)
bmesh.ops.scale(fist, vec=(0.85, 1.05, 1.2), verts=fist.verts)
bmesh.ops.translate(fist, vec=(-FIST.x, FIST.y, FIST.z), verts=fist.verts)
arms.append(fist)
for c_, way_ in ((SHO, ELB - SHO), (V(path_l[1][0]), V(path_l[3][0]) - V(path_l[1][0]))):  # (the round of each shoulder)
    ball = bmesh.new()
    bmesh.ops.create_icosphere(ball, subdivisions=3, radius=0.054)
    bmesh.ops.translate(ball, vec=c_ + way_.normalized() * 0.010, verts=ball.verts)
    arms.append(ball)
arms.append(tube([(-FIST.x + 0.016, FIST.y + 0.026, FIST.z + 0.004), (-FIST.x + 0.026, FIST.y + 0.012, FIST.z + 0.03), (-FIST.x + 0.014, FIST.y - 0.004, FIST.z + 0.042)], 0.011, sides=6))  # (her thumb round it)
# the open hand: its palm to the sea, four fingers a little spread and curled, the thumb apart
HD = V((0.05, -0.16, 0.98)).normalized()  # (its way)
HN = (V((-0.20, -0.95, 0.0)) - HD * HD.dot(V((-0.20, -0.95, 0.0)))).normalized()  # (its palm's)
HS_ = HD.cross(HN).normalized()
if HS_.x > 0:
    HS_ = -HS_  # (to her thumb's side: inwards)
palm_ = bmesh.new()
bmesh.ops.create_icosphere(palm_, subdivisions=2, radius=1.0)
for v in palm_.verts:
    c_ = v.co.copy()
    v.co = WRI + HD * (0.030 + c_.x * 0.036) + HS_ * c_.y * 0.030 + HN * c_.z * 0.013
arms.append(palm_)
for q, ln in ((-1.5, 0.80), (-0.5, 0.95), (0.5, 1.0), (1.5, 0.92)):
    b_ = WRI + HD * 0.054 + HS_ * q * 0.0150
    d_ = (HD + HS_ * q * 0.10).normalized()
    p1 = b_ + d_ * 0.028 * ln
    p2 = p1 + (d_ + HN * 0.30).normalized() * 0.022 * ln
    p3 = p2 + (d_ + HN * 0.75).normalized() * 0.018 * ln
    arms.append(limb([(tuple(b_ - d_ * 0.012), 0.0090, 0.0090), (tuple(p1), 0.0086, 0.0086), (tuple(p2), 0.0076, 0.0076), (tuple(p3), 0.0056, 0.0056)], 6))
t0 = WRI + HD * 0.018 + HS_ * 0.022
t1 = t0 + (HD * 0.55 + HS_ * 0.85).normalized() * 0.028
arms.append(limb([(tuple(t0 - HS_ * 0.012), 0.0110, 0.0110), (tuple(t1), 0.0095, 0.0095), (tuple(t1 + (HD + HS_ * 0.25 + HN * 0.2).normalized() * 0.026), 0.0062, 0.0062)], 6))
# all of her one skin: her arms were pieces laid against her, a doll's joints at the shoulders
tmp_me = bpy.data.meshes.new("tmpbody")
_b = merge([torso_bm] + arms)
bmesh.ops.triangulate(_b, faces=_b.faces)
_b.to_mesh(tmp_me)
_b.free()
tmp_ob = bpy.data.objects.new("tmpbody", tmp_me)
scene().collection.objects.link(tmp_ob)
rm_ = tmp_ob.modifiers.new("One", "REMESH")
rm_.mode, rm_.voxel_size, rm_.adaptivity = "VOXEL", 0.0042, 0.0
sm_ = tmp_ob.modifiers.new("Soft", "SMOOTH")
sm_.factor, sm_.iterations = 0.5, 4
# (then the shoulders and armpits smoothed much more than the rest: her hands would melt)
dg = bpy.context.evaluated_depsgraph_get()
_soft = bmesh.new()
_soft.from_mesh(tmp_ob.evaluated_get(dg).data)
for _r in range(26):
    _near = [v for v in _soft.verts if min((v.co - SHO).length, (v.co - V(path_l[1][0])).length) < 0.115 - 0.0015 * _r]
    bmesh.ops.smooth_vert(_soft, verts=_near, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
tmp_ob.modifiers.clear()
_soft.to_mesh(tmp_me)
_soft.free()
dm_ = tmp_ob.modifiers.new("Dec", "DECIMATE")
dg = bpy.context.evaluated_depsgraph_get()
_full = len(tmp_ob.evaluated_get(dg).data.polygons)
dm_.ratio = min(1.0, 5200.0 / (2 * max(1, _full)))  # (faceted ice again)
dg = bpy.context.evaluated_depsgraph_get()
fb = bmesh.new()
_ev = tmp_ob.evaluated_get(dg)
fb.from_mesh(_ev.to_mesh())
bpy.data.objects.remove(tmp_ob)
bpy.data.meshes.remove(tmp_me)
bmesh.ops.triangulate(fb, faces=fb.faces)
print("IoV maiden body: %d faces from %d" % (len(fb.faces), _full))
def along(path, p):
    # how far down an arm a point is (0 its shoulder .. 1 its end) and how far off the arm's line
    ps = [V(q[0]) for q in path]
    total = sum((b - a).length for a, b in zip(ps, ps[1:]))
    best, at_ = (1e9, 0.0), 0.0
    for a, b in zip(ps, ps[1:]):
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
        best = min(best, ((a + ab * t - p).length, (at_ + ab.length * t) / total))
        at_ += ab.length
    return best[1], best[0]
def body_joint(p):
    w = w_up(height_of(p))
    hand = (p - WRI).dot(HD) > 0 and (p - WRI).length < 0.16
    t, d = along(path_r, p)
    if hand:
        return {MB["Fore"]: 1.0}
    if p.x > SHO.x - 0.03 and d < 0.075 and (p - SHO).dot((ELB - SHO).normalized()) > -0.03:
        w = mix(w, {MB["Arm"]: 1.0}, smooth01(((p - SHO).dot((ELB - SHO).normalized()) + 0.03) / 0.07))
        return mix(w, {MB["Fore"]: 1.0}, smooth01((t - 0.53) / 0.12))
    t, d = along(path_l, p)
    if p.x < -0.15 and d < 0.07:  # (her left: its shoulder hers, its fist the mane's, so it holds on as she sways)
        return mix({MB["Chest"]: 1.0}, only("Bone.004"), smooth01((t - 0.10) / 0.8))
    return w
JOINTS = {"Maiden": [body_joint(v.co) for v in fb.verts]}
mparts["Maiden"] = ("Ice", fb)

# sea-foam about her: a band round her chest, torn at its lower edge, and locks of foam from it and round her hips down
# to the skull (bare from the hips up she was a shop's doll; and where she met the skull showed as a cut)
def torso_at(y):
    for r0, r1 in zip(TORSO, TORSO[1:]):
        if r0[0] <= y <= r1[0]:
            f = (y - r0[0]) / (r1[0] - r0[0])
            return [r0[i] + (r1[i] - r0[i]) * f for i in range(5)]
    return list(TORSO[0] if y < TORSO[0][0] else TORSO[-1])
wrap_rows = []
rag = [rnd.uniform(0.0, 0.028) for _ in range(TS)]
for q in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0):
    row = []
    for i in range(TS):
        t = math.tau * i / TS
        hi_ = 0.296 + 0.010 * math.cos(2 * t) + 0.018 * math.sin(t)
        lo_ = 0.150 - rag[i]
        y = lo_ + (hi_ - lo_) * q
        _, a, b, zc, ch = torso_at(y)
        row.append(torso_ring(y, a + 0.0085, b + 0.0085, zc, ch)[i])
    wrap_rows.append(row)
wrap = grid(wrap_rows)
wrap_w = [w_up(v.co.y) for v in wrap.verts]
for v in wrap.verts:
    v.co = pose(v.co)
foam_l, foam_w = [], []
# (wound in bands lying over one another, each thickest in its middle, every other one slanting the other way: one smooth
# band was a bucket with a blot on it, in the game)
for k in range(6):
    mid_, slant, ph_ = 0.166 + 0.023 * k, (0.014 if k % 2 else -0.012), rnd.uniform(-0.5, 0.5)
    rows_ = []
    for q, off_ in ((-1.0, 0.0085), (-0.55, 0.0135), (0.0, 0.0165), (0.55, 0.0135), (1.0, 0.0085)):
        row = []
        for i in range(TS):
            t = math.tau * i / TS
            y = mid_ + slant * math.sin(t + ph_) + q * (0.0165 + 0.004 * math.sin(3 * t + k * 1.7))
            y = min(y, 0.300 + 0.010 * math.cos(2 * t) + 0.018 * math.sin(t))
            _, a, b, zc, ch = torso_at(y)
            row.append(torso_ring(y, a + off_, b + off_, zc, ch)[i])
        rows_.append(row)
    band_ = grid(rows_)
    foam_w.extend(w_up(v.co.y) for v in band_.verts)
    for v in band_.verts:
        v.co = pose(v.co)
    foam_l.append(band_)
def foam_lock(phi, y0, y1, out_, w0):
    pts = []
    for k in range(6):
        f = k / 5.0
        y = y0 + (y1 - y0) * f
        ph = phi + 0.10 * math.sin(k * 1.3 + phi * 3.0)
        r = torso_r(ph, max(y, -0.15)) + 0.010 + out_ * f * f
        pts.append(V((math.sin(ph) * r, y, math.cos(ph) * r)))
    b_ = lock(pts, [w0 * 0.7, w0, w0, w0 * 0.8, w0 * 0.5, w0 * 0.06], lambda p: V((p.x, 0.0, p.z)), depth=0.35, sides=5)
    foam_w.extend(w_up(v.co.y) for v in b_.verts)
    for v in b_.verts:
        v.co = pose(v.co)
    foam_l.append(b_)
for k in range(11):
    foam_lock(math.tau * (k + rnd.uniform(-0.25, 0.25)) / 11, 0.172, rnd.uniform(0.02, 0.09), 0.006, rnd.uniform(0.014, 0.020))
for k in range(18):
    foam_lock(math.tau * (k + rnd.uniform(-0.2, 0.2)) / 18, 0.035 + rnd.uniform(-0.012, 0.02), -0.17 + rnd.uniform(-0.02, 0.03), 0.075, rnd.uniform(0.026, 0.036))
JOINTS["Wrap"] = wrap_w + foam_w
mparts["Wrap"] = ("Foam", merge([wrap] + foam_l))
# her head: squarer than an egg (a flat front, a jaw, a chin, a full skull behind); her face's planes cut in
HC = V((0.0, 0.600, 0.014))  # (nearer her shoulders: on a longer neck her head stood on a pipe)
RX, RY, RZ = 0.076, 0.134, 0.092
def egg(v, grow=0.0):
    x, y, z = v
    x = math.copysign(abs(x) ** 0.82, x)  # (squarer)
    z = math.copysign(abs(z) ** 0.82, z)
    if y < -0.55:  # (a jaw's flat underside, not an egg's point)
        y = -0.55 - (-y - 0.55) * 0.55
    ty = max(0.0, -y)
    xs = RX * (1.0 - 0.36 * ty ** 1.6) + grow  # (her jaw narrower than her cheekbones, her chin narrower still)
    zs = (RZ * (1.0 - 0.05 * ty ** 2) if z > 0 else RZ * (1.12 - 0.42 * ty ** 1.2)) + grow
    return HC + V((x * xs, y * (RY + grow), z * zs))
hb = bmesh.new()
bmesh.ops.create_icosphere(hb, subdivisions=7, radius=1.0)  # (fine enough for a nose, lips and lids: at 3 the nose was one point, the user saw no face)
for v in hb.verts:
    v.co = egg(v.co)
H_LO = min(v.co.y for v in hb.verts)
HEAD_H = max(v.co.y for v in hb.verts) - H_LO
EYE_Y = H_LO + HEAD_H * 0.5
EYE = V((0.0, EYE_Y, max(v.co.z for v in hb.verts if abs(v.co.x) < 0.012 and abs(v.co.y - EYE_Y) < 0.015)))
# (2026-12-22, the user: "her face is odd, like a balloon, her nose and mouth": the bosses' shape_face puts a mouth where a
# bearded man's is, on her small jaw it lay under her chin, with no lips. Hers is modelled apart: a woman's proportions
# (nose to two fifths of the way down from her eyes to her chin, mouth to three fifths), a straight narrow nose, lips, a
# chin, cheekbones over drawn-in cheeks. All in shares of her head's height)
def _bell(a, b):
    return math.exp(-(a * a + b * b))
def her_face(p):
    d = (p - EYE) / HEAD_H
    u, v, w = d.x, d.y, d.z
    if w < -0.75 or v > 0.32:
        return
    m = abs(u)
    ahead = smooth01((w + 0.30) / 0.22)
    f = 0.020 * _bell((m - 0.12) / 0.11, (v - 0.075 - 0.10 * (m - 0.12)) / 0.030)   # her brow
    f -= 0.066 * _bell((m - 0.137) / 0.080, (v - 0.004) / 0.048)                        # her eyes' sockets
    f -= 0.016 * _bell(u / 0.05, (v - 0.045) / 0.035)                                   # her nose's root
    if -0.225 < v < 0.075:                                                                # her nose: narrow, straight, its tip a little up
        q = max(0.0, min(1.0, (0.055 - v) / 0.235))
        wide = 0.030 + 0.022 * q ** 1.4
        high = 0.014 + 0.070 * q ** 1.25
        under = smooth01((v + 0.222) / 0.030)
        f += high * under * smooth01((0.075 - v) / 0.03) * max(0.0, 1.0 - (m / wide) ** 1.8)
    f += 0.034 * _bell((m - 0.040) / 0.017, (v + 0.187) / 0.018)                       # its wings
    f += 0.026 * _bell(u / 0.115, (v + 0.295) / 0.065)                                  # her mouth's round
    f -= 0.009 * _bell(u / 0.012, (v + 0.243) / 0.020)
    bow = 0.007 * (1.0 - math.exp(-(u / 0.018) ** 2)) - 0.10 * max(0.0, m - 0.03)      # (the upper lip's bow)
    f += 0.024 * _bell(u / 0.068, (v + 0.277 - bow) / 0.014)
    f += 0.032 * _bell(u / 0.056, (v + 0.322) / 0.017)
    f -= 0.019 * _bell(u / 0.080, (v + 0.299 - 0.25 * m * m) / 0.0105)                  # the line between her lips
    f -= 0.016 * _bell(u / 0.065, (v + 0.358) / 0.015)
    f += 0.092 * _bell(u / 0.090, (v + 0.425) / 0.058)                                  # her chin
    f += 0.030 * _bell((m - 0.205) / 0.065, (v + 0.085 - 0.25 * (m - 0.2)) / 0.042)    # her cheekbones
    f -= 0.034 * _bell((m - 0.195) / 0.062, (v + 0.235) / 0.085)                        # her cheeks drawn in under them
    p.z += f * HEAD_H * ahead
    low = EYE_Y - (0.485 - 0.17 * smooth01((-w - 0.10) / 0.34)) * HEAD_H                 # (under her jaw, up to her throat)
    if p.y < low:
        p.y = low - (low - p.y) * 0.2
    p.x *= 1.0 - 0.15 * smooth01((-0.13 - v) / 0.30)                                    # her jaw to her chin
for v in hb.verts:
    her_face(v.co)# then cut back to planes (the concept's faceted ice; and fewer points)
tmp_me = bpy.data.meshes.new("tmphead")
hb.to_mesh(tmp_me)
hb.free()
tmp_ob = bpy.data.objects.new("tmphead", tmp_me)
scene().collection.objects.link(tmp_ob)
dm_ = tmp_ob.modifiers.new("Dec", "DECIMATE")
dm_.ratio = 0.042
dg = bpy.context.evaluated_depsgraph_get()
hb = bmesh.new()
hb.from_mesh(tmp_ob.evaluated_get(dg).to_mesh())
bpy.data.objects.remove(tmp_ob)
bpy.data.meshes.remove(tmp_me)
bmesh.ops.triangulate(hb, faces=hb.faces)
print("IoV maiden head: height %.3f, chin %.3f, eyes %.3f, %d faces" % (HEAD_H, H_LO, EYE_Y, len(hb.faces)))
head_bvh = BVHTree.FromBMesh(hb)
head_pts = [v.co.copy() for v in hb.verts]
def surf_z(x, y, r=0.012):
    near = [p.z for p in head_pts if abs(p.x - x) < r and abs(p.y - y) < r and p.z > HC.z]
    return max(near) if near else HC.z + RZ
HAIRLINE = EYE_Y + 0.085
face_polys = [f_ for f_ in hb.faces if f_.calc_center_median().z > EYE.z - 0.065 and f_.calc_center_median().y < HAIRLINE]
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
# (her face one piece of the picture, laid flat as seen from before her, no two places of it on one another: she is
# modelled by pushing points out, never sideways, so what is before her stays apart; round her head it folded at her lips: cut by the unwrapping into bits, pale triangles stood on her
# brow and cheeks and her mouth's line came out in specks, seen in the game)
uv_ = fbm.loops.layers.uv.new("UVMap")
for f_ in fbm.faces:
    for l_ in f_.loops:
        d_ = l_.vert.co - HC
        l_[uv_].uv = (math.asin(max(-1.0, min(1.0, d_.x / 0.084))) * 0.084 + 0.3, d_.y + 0.3)
mparts["MaidenHead"] = ("Ice", hb)
mparts["MaidenFace"] = ("Face", fbm)
# her eyes: almond, pale, lit, in their sockets
MAT["MaidenEyes"] = material("IoV_KolgaMaidenEyes", (0.66, 0.80, 0.92), 0.2, 0.0, (0.30, 0.46, 0.60))
EYE_X = 0.032
meyes, mlids = [], []
for s in (1, -1):
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=2, radius=0.0140)  # (wider open: small and low under her brows she looked asleep, Fable's seventh review)
    bmesh.ops.scale(e, vec=(1.30, 0.58, 0.55), verts=e.verts)
    bmesh.ops.rotate(e, verts=e.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(s * 0.16, 3, "Z"))  # (a little raised at the outer corner)
    hit_ = head_bvh.ray_cast(V((s * EYE_X, EYE_Y - 0.002, HC.z + 0.3)), V((0.0, 0.0, -1.0)), 1.0)
    bmesh.ops.translate(e, vec=(s * EYE_X, EYE_Y - 0.002, hit_[0].z - 0.0015), verts=e.verts)
    meyes.append(e)
    mlids.append(lids(V((s * EYE_X, EYE_Y - 0.002, hit_[0].z - 0.0022)), (0.0140 * 1.36, 0.0140 * 0.66, 0.0140 * 0.64), s * 0.16, 1, upper=0.36, lower=-0.58, grow=1.18))  # (her lids, real: painted, they were pencil)
mparts["MaidenLids"] = ("Face", merge(mlids))
mparts["MaidenEyes"] = ("MaidenEyes", merge(meyes))
from _face import brows
def brow_z(x, y):
    h_ = head_bvh.ray_cast(V((x, y, HC.z + 0.3)), V((0.0, 0.0, -1.0)), 1.0)
    return h_[0].z if h_[0] is not None else HC.z + RZ
MAT["Brows"] = material("IoV_KolgaMaidenBrows", (0.50, 0.55, 0.62), 0.8, 0.0)  # (shapes: painted, they were two blue pencil lines)
mparts["MaidenBrows"] = ("Brows", merge(brows(brow_z, 1, EYE_X + 0.001, EYE_Y, 0.0200, 0.0150, 0.0065, 0.0036, random.Random(11), n=2)))
# her hair: a cap over the back and top of her head, the hairline above her brow, over her ears; locks combed back
# over her crown and down her back, and locks from round the back of her head, each in waves, clear of her
# shoulders, their ends lifted back and out to her left as if the wind took them (the first hung straight: planks)
cap = bmesh.new()
bmesh.ops.create_icosphere(cap, subdivisions=3, radius=1.0)
for v in cap.verts:
    v.co = egg(v.co, 0.010)
bare = []
for f_ in cap.faces:
    r_ = f_.calc_center_median() - HC
    if (r_.z > 0.0 and r_.y < HAIRLINE - HC.y and abs(r_.x) < 0.064) or (r_.y < EYE_Y - HC.y - 0.035 and r_.z > -0.03) or r_.y < H_LO - HC.y + 0.03:
        bare.append(f_)
bmesh.ops.delete(cap, geom=bare, context="FACES")
def head_r(phi, y, grow=0.010):
    # the hair's reach round her head at height y (from her cheekbones down it falls straight): a ray out from her
    # middle to her head's surface (the first, from the nearest points, threw her circlet's sides out as two pins)
    o_ = V((HC.x, min(max(y, HC.y), HC.y + RY * 0.97), HC.z))
    hit = head_bvh.ray_cast(o_, V((math.sin(phi), 0.0, math.cos(phi))), 1.0)
    return (hit[3] if hit[0] is not None else 0.0) + grow
def wind(f, phi):
    # how far out (and back) the wind takes a lock f of the way down it
    return 0.05 * f * f + 0.10 * f * f * max(0.0, -math.sin(phi))
def hang(phi, y, f, k, clear=0.018):
    r = max(head_r(phi, y) + clear, torso_r(phi, y) + clear + 0.006 if y < 0.45 else 0.0) + wind(f, phi)
    r += 0.012 * math.sin(f * 7.0 + k * 2.3) * f  # (waves in it: straight, they were planks)
    ph = phi + 0.2 * math.sin(f * 5.0 + k * 1.7) * f
    return V((math.sin(ph) * r, y, HC.z * (1.0 - f) + math.cos(ph) * r - 0.08 * f * f))
locks = []
NL = 13
for k in range(NL):
    phi = math.radians(132.0 + 96.0 * k / (NL - 1))  # (round her back, clear of her shoulders' rounds; nearer her face, they hung beside it as a hood's sides)
    side = abs(phi - math.pi) / math.radians(48.0)
    y_root = HC.y + 0.03 - 0.03 * side
    y_end = 0.07 + 0.2 * side ** 1.5 + rnd.uniform(-0.02, 0.02)
    hs = [y_root, HC.y - 0.03] + [0.46 + (y_end - 0.46) * f for f in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0)]
    pts = []
    for j, y in enumerate(hs):
        f = j / (len(hs) - 1)
        pts.append(hang(phi, y, f, k, 0.004 if j == 0 else 0.016))
    w0 = rnd.uniform(0.028, 0.036)
    locks.append(lock(pts, [w0 * 0.7, w0, w0 * 1.1, w0 * 1.1, w0, w0 * 0.85, w0 * 0.6, w0 * 0.25], lambda p: V((p.x, 0.0, p.z)), depth=0.6, sides=6))
NC = 9
for k in range(NC):  # (combed back over her crown, then down her back over the others)
    a = math.radians(-46.0 + 92.0 * k / (NC - 1))
    pts = []
    for psi in (58.0, 80.0, 102.0, 126.0, 150.0, 176.0):
        ps = math.radians(psi)
        u = V((math.sin(a), math.cos(a) * math.sin(ps), math.cos(a) * math.cos(ps)))
        q = egg(u, 0.004 + 0.007 * smooth01((psi - 58.0) / 50.0))  # (its root down in the cap: up, the roots stood round her brow as a hood's rim)
        pts.append(q)
    phi = math.pi - a * 0.9
    y_end = 0.10 + 0.08 * abs(a) + rnd.uniform(-0.02, 0.02)
    for f in (0.25, 0.5, 0.75, 1.0):
        y = HC.y - 0.06 + (y_end - HC.y + 0.06) * f
        pts.append(hang(phi, y, f, k + 20, 0.03))
    w0 = rnd.uniform(0.026, 0.032)
    locks.append(lock(pts, [w0 * 0.15, w0 * 0.7, w0, w0, w0, w0 * 1.05, w0 * 1.05, w0 * 0.9, w0 * 0.6, w0 * 0.25], lambda p: V((p.x - HC.x, (p.y - HC.y) * 0.6 if p.y > HC.y else 0.0, p.z - HC.z)), depth=0.3, sides=6))  # (its root thin, into the hairline: thick, the roots made a hood's rim round her face)
for s in (1, -1):  # (and short ones at her temples, framing her face down to her shoulders)
    for deg, y_end in ((86.0, 0.43), (99.0, 0.40)):
        phi = s * math.radians(deg)
        pts = []
        for j, y in enumerate((HC.y + 0.065, HC.y - 0.01, HC.y - 0.08, (HC.y - 0.08 + y_end) / 2, y_end)):
            r = head_r(phi, y) + (0.003 if j == 0 else 0.007) + 0.006 * j + 0.005 * math.sin(j * 1.9 + deg)
            pts.append(V((math.sin(phi) * r, y, HC.z + math.cos(phi) * r - 0.012 * j)))
        locks.append(lock(pts, [0.010, 0.019, 0.020, 0.015, 0.003], lambda p: V((p.x, 0.0, p.z - HC.z)), depth=0.5))
mparts["Hair"] = ("Hair", merge([cap] + locks))
# her circlet: a band round her brow, on her skin in front and on her hair behind, a point down to between her brows,
# three small points up
CY = HAIRLINE - 0.012
band_pts = []
for i in range(24):
    th = math.tau * i / 24  # (0: her front)
    at = abs(math.remainder(th, math.tau))
    y = CY + 0.02 * smooth01((at - 0.6) / 1.4)
    r = head_r(th if th <= math.pi else th - math.tau, y, 0.0) + 0.005 + 0.011 * smooth01((at - 0.8) / 0.5)
    band_pts.append(V((math.sin(th) * r, y, HC.z + math.cos(th) * r)))
cparts = [tube([tuple(p) for p in band_pts], 0.006, sides=4, closed=True)]
pv = bmesh.new()
def front_z(x, y):
    h_ = head_bvh.ray_cast(V((x, y, HC.z + 0.3)), V((0.0, 0.0, -1.0)), 1.0)
    return h_[0].z if h_[0] is not None else HC.z + RZ
vs = [pv.verts.new((-0.016, CY + 0.004, front_z(-0.016, CY) + 0.005)), pv.verts.new((0.016, CY + 0.004, front_z(0.016, CY) + 0.005)),
      pv.verts.new((0.0, CY - 0.022, front_z(0.0, CY - 0.022) + 0.005))]
pv.faces.new(vs)
thicken(pv, 0.006)
cparts.append(pv)
for i, ln in ((22, 0.016), (0, 0.026), (2, 0.016)):
    b_ = band_pts[i]
    th = math.tau * i / 24
    cparts.append(cone(b_ + V((0.0, 0.003, 0.0)), (math.sin(th) * 0.2, 1.0, math.cos(th) * 0.2), ln, 0.006, sides=4))
mparts["Circlet"] = ("Circlet", merge(cparts))
for k_ in ("Ice", "Face", "Hair", "Circlet", "MaidenEyes", "Brows"):
    MAT[k_]["iov_ao_span"] = 1.5  # (her shade from closing in at her own size, not the serpent's)
# bent into her pose, and which of her joints each point goes with; her hair's length blown to her left and back, and
# with a joint of its own from her nape down (it trails when she turns)
for nm_ in ("MaidenHead", "MaidenFace", "MaidenEyes", "MaidenLids", "MaidenBrows", "Circlet", "Hair"):
    ws_ = []
    for v in mparts[nm_][1].verts:
        y_ = v.co.y
        if nm_ == "Hair":
            f_ = smooth01((HC.y - 0.05 - y_) / 0.42)
            blown = V((-0.17 * f_ * f_ - 0.02 * math.sin(y_ * 26.0) * f_, 0.05 * f_ * f_, -0.07 * f_ * f_))
            ws_.append(mix({MB["Head"]: 1.0}, {MB["Hair"]: 1.0}, smooth01((HC.y - 0.04 - y_) / 0.20)))
            v.co = pose(v.co) + blown
        else:
            ws_.append({MB["Head"]: 1.0})
            v.co = pose(v.co)
    JOINTS[nm_] = ws_
# set on the skull: a giant's size, her waist just above the back of the skull
MS, LEAN = 2.75, -0.02
MBASE = V((0.0, mouth_y + 0.98, -0.42))
MM = Matrix.Translation(MBASE) @ Matrix.Rotation(LEAN, 4, "X") @ Matrix.Scale(MS, 4)
for nm_, (mat_, bm_) in mparts.items():
    bmesh.ops.transform(bm_, matrix=MM, verts=bm_.verts)
    _it = iter(JOINTS[nm_])
    o_ = part(nm_, mat_, bm_, lambda p: next(_it))
    if nm_ == "MaidenFace":
        o_["iov_keep_uv"] = True
GLOW_AT = MM @ pose(V((0.0, 0.25, 0.06)))
# ---- her fins: ragged blades of ice down her back, each its own height and lean, some cracked; no two share a point
# (Hafgufa's membranes did, and the paint's welding flung them out) ----
blades, bice = [], []
for k in range(30):
    z = -2.3 - k * 0.92 + rnd.uniform(-0.12, 0.12)  # (from behind her figure and her horns: the first, nearer, stood up behind her head as a pillar)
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
# ---- the foam: spray along her back behind the horns, tufts of white sea-foam, thinning to the tail ----
foam = []
for k in range(26):
    z = -1.8 - k * 0.5 + rnd.uniform(-0.1, 0.1)
    for side_ in (-1, 1):
        a = side_ * rnd.uniform(0.25, 0.55)
        base = on_body(z, a, -0.04)
        n_ = (base - V((0.0, spine_y(z), z))).normalized()
        L = (0.55 - 0.4 * k / 25.0) * rnd.uniform(0.7, 1.2)
        d = (n_ * 0.6 + V((0.0, 0.25, -0.75))).normalized()
        foam.append(cone(base, d, L, 0.11 * (1 - 0.5 * k / 25.0), sides=4, bend=(side_ * 0.05, -0.05, -0.1)))
part("Foam", "Foam", merge(foam), lambda p: body_w(V((p.x, spine_y(p.z), p.z))))
# the head a third bigger from the jaw's hinge (small, it read as a fish's), her figure with it
HS = 1.3
for o in scene().objects:
    if o.type == "MESH" and o.name in ("Skull", "Jaw", "TeethUp", "TeethLow", "Eyes", "Brows", "Ridges", "Horns", "CheekSpikes", "JawSpikes", "JawIcicles", "Maiden", "Wrap", "MaidenHead", "MaidenFace", "MaidenLids", "MaidenEyes", "MaidenBrows", "Circlet", "Hair"):  # (one left out stays its small self: her brows lay on her collarbone)
        for v in o.data.vertices:
            v.co = HINGE + (v.co - HINGE) * HS
# ---- her mane: white locks from the top of her skull on each side of the maiden, back down the neck into the foam;
# in each fist one, pulled up taut through it (the user's: she holds on by the mane) ----
from mathutils.bvhtree import BVHTree as _B
def _bvh(names):
    vs, fs = [], []
    for n_ in names:
        o_ = bpy.data.objects[n_]
        off = len(vs)
        vs += [v.co.copy() for v in o_.data.vertices]
        fs += [[off + i for i in p_.vertices] for p_ in o_.data.polygons]
    return _B.FromPolygons(vs, fs)
mane_bvh = _bvh(("Skull", "Body"))
def on_top(x, z, lift):
    for k_ in range(6):
        h_ = mane_bvh.ray_cast(V((x, 30.0, z)), V((0.0, -1.0, 0.0)), 60.0)
        if h_[0] is not None:
            return h_[0] + V((0.0, lift, 0.0))
        x *= 0.8
    return V((x, spine_y(z), z))
def to_big(p):
    return HINGE + (p - HINGE) * HS
mane = []
for s in (1, -1):
    fw = to_big(MM @ V((s * FIST.x, FIST.y, FIST.z)))
    held = [on_top(fw.x * 0.92, fw.z + 0.85, -0.02), on_top(fw.x * 0.98, fw.z + 0.4, 0.1), fw, on_top(fw.x * 1.04, fw.z - 0.45, 0.2),
            on_top(fw.x * 0.97, fw.z - 1.0, 0.12), on_top(fw.x * 0.88, fw.z - 1.6, 0.08), on_top(fw.x * 0.78, fw.z - 2.3, 0.04)]
    if s < 0:  # (her left holds on; her right is raised)
        mane.append(lock(held, [0.07, 0.1, 0.08, 0.12, 0.13, 0.1, 0.05], lambda p: V((0.0, 1.0, 0.0)), depth=0.6))
    # (full: thin and flat, they were white sticks; in front of her on her skull's sides, behind her down the neck)
    for i, (xf, z0, z1) in enumerate(((0.78, 0.9, -2.2), (0.9, 0.6, -2.6), (1.15, 0.75, -2.0), (1.3, 0.45, -1.6), (0.55, -0.7, -2.9), (0.28, -0.9, -3.1))):
        pts = [on_top(fw.x * xf * (1.0 - 0.12 * j / 6) * (1.0 + 0.06 * math.sin(j * 1.3 + i)), fw.z + z0 + (z1 - z0) * j / 6, 0.03 + 0.12 * math.sin(math.pi * j / 6)) for j in range(7)]
        mane.append(lock(pts, [0.07, 0.15, 0.19, 0.19, 0.16, 0.11, 0.04], lambda p: V((0.0, 1.0, 0.0)), depth=0.55))
def mane_w(p):
    zp = HINGE.z + (p.z - HINGE.z) / HS  # (where it lies on the head as made, before it grew)
    return mix(only("Bone.004"), body_w(p), smooth01((-0.95 - zp) / 0.5))
part("Mane", "Foam", merge(mane), mane_w)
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
for nm_ in ("Blades", "BladeIcicles", "JawIcicles", "Horns", "CheekSpikes", "JawSpikes", "Foam", "Mane", "Maiden", "Wrap", "MaidenHead", "MaidenFace", "MaidenLids", "Hair", "Circlet"):  # (flat: ice and bone catch the light in planes; her figure faceted, the concept's)
    o_ = bpy.data.objects.get(nm_)
    if o_ is not None:
        for p_ in o_.data.polygons:
            p_.use_smooth = False
from _paint import paint
glow = (0.55, 0.95, 0.80)
marks = []
def big(p):
    return tuple(HINGE + (V(p) - HINGE) * HS)
for s in (1, -1):

    marks.append(patch(big((s * 0.13, skull_top(1.12) - 0.02, 1.14)), 0.07, (0.07, 0.08, 0.10), 1.0, part="Back"))  # (her nostrils)
marks.append(patch(big((0.0, mouth_y - 0.12, 0.4)), 0.4, (0.30, 0.28, 0.34), 0.8, part="Mouth"))  # (the tongue, cold)
# frost: short pale cracks over her back, as the concept's
for k in range(55):
    z = rnd.uniform(-1.5, -30.0)
    a = rnd.uniform(-0.6, 0.6)
    pts = [on_body(z + 0.25 * j, a + rnd.uniform(-0.12, 0.12), 0.0) for j in range(3)]
    marks.append(stroke([tuple(p) for p in pts], 0.035, (0.52, 0.62, 0.70), part="Back", depth=0.15, outline=False))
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
    marks.append(stroke([tuple(on_body(z, math.pi + d, 0.0)) for d in (-0.9, -0.45, 0.0, 0.45, 0.9)], 0.04, (0.34, 0.38, 0.42), part="Belly", depth=0.15, outline=False))  # (the concept's plates up her throat)
# her face: brows, lids, the mouth's line, lips, shadows under the cheekbones, a darker blue in the ice (the concept's);
# placed on her face as made (the first ones, at her old size and not scaled with her, came out as smudges); at least a
# third of the serpent's texel wide, not two and a half (they came out 12 cm blots round her eyes and mouth)
FS = MS * HS
def onface(x, y, lift=0.001):
    return tuple(HINGE + (MM @ pose(V((x, y, front_z(x, y) + lift))) - HINGE) * HS)
FD = (0.40, 0.50, 0.62)
MY_ = EYE_Y - 0.299 * HEAD_H
for x_ in (-0.0095, 0.0, 0.0095):
    marks.append(patch(onface(x_, MY_ - 0.0005), 0.0078 * FS, (0.52, 0.56, 0.66), 0.42, part="MaidenFace"))  # (her lips, a shade bluer and darker)
# her chest: frost lines in the ice (her collarbones, a line down her middle, a crack): a plain column, Fable's seventh review
maiden_bvh = BVHTree.FromObject(bpy.data.objects["Maiden"], bpy.context.evaluated_depsgraph_get())
def onchest(x, y):
    w_ = HINGE + (MM @ pose(V((x, y, 0.0))) - HINGE) * HS
    h_ = maiden_bvh.ray_cast(w_ + V((0.0, 0.0, 3.0)), V((0.0, 0.0, -1.0)), 6.0)
    return tuple(h_[0] + V((0.0, 0.0, 0.005))) if h_[0] is not None else tuple(w_)
FROST = (0.86, 0.89, 0.90)
marks.append(stroke([onchest(0.05, 0.16), onchest(0.07, 0.12), onchest(0.06, 0.07), onchest(0.08, 0.03)], 0.003 * FS, FROST, part="MaidenIce", depth=0.06, outline=False, min_texels=0.3))
paint(out, "kolga", 1024, up=(0.0, 1.0, 0.0), marks=marks, grain=0.8, density=0.15, grains={"Foam": 0.45, "MaidenIce": 0.6, "MaidenFace": 0.3}, grain_cap=(0.3, 0.12), densities={"MaidenFace": 6.0, "MaidenLids": 3.0, "MaidenHead": 1.6, "Maiden": 1.6, "Wrap": 1.4, "Hair": 1.4, "Eyes": 2.0})
if preview:
    shots("kolga_tex_", VIEWS, colour="TEXTURE")
    mp = [v.co for n_ in ("Maiden", "Wrap", "MaidenHead", "Hair", "Circlet") for v in bpy.data.objects[n_].data.vertices]
    mc = V((0.0, (min(p.y for p in mp) + max(p.y for p in mp)) / 2, (min(p.z for p in mp) + max(p.z for p in mp)) / 2))
    msz = max(max(p.y for p in mp) - min(p.y for p in mp), max(p.x for p in mp) - min(p.x for p in mp)) * 1.1
    fc = HINGE + (MM @ pose(HC) - HINGE) * HS
    def around(d, dist=20.0):
        return tuple(mc + V(d).normalized() * dist)
    shots("kolga_texmaiden_", (("0front", around((0, 0.1, 1)), tuple(mc), msz, 700, 700), ("1left", around((-1, 0.1, 0)), tuple(mc), msz, 700, 700),
                               ("2back", around((0, 0.15, -1)), tuple(mc), msz, 700, 700), ("3right", around((1, 0.1, 0.2)), tuple(mc), msz, 700, 700),
                               ("4three", around((-0.8, 0.25, 0.7)), tuple(mc), msz, 700, 700),
                               ("5face", tuple(fc + V((0.0, 0.0, 10.0))), tuple(fc), 1.3, 600, 600), ("6face34", tuple(fc + V((-6.0, 0.0, 8.0))), tuple(fc), 1.3, 600, 600)), colour="TEXTURE")
    hc_ = V((0.0, mouth_y + 1.0, 0.0))
    shots("kolga_texhead_", (("0side", tuple(hc_ + V((-14.0, 1.0, 1.0))), tuple(hc_ + V((0.0, 0.6, -0.5))), 7.5, 800, 800),
                             ("1front", tuple(hc_ + V((0.0, 1.5, 14.0))), tuple(hc_ + V((0.0, 0.8, 0.0))), 7.5, 800, 800),
                             ("2three", tuple(hc_ + V((-10.0, 3.0, 9.0))), tuple(hc_ + V((0.0, 0.8, -0.3))), 7.5, 800, 800)), colour="TEXTURE")

def part_name(m):
    return m.name.replace("IoV_Kolga", "")
# (her own joints: each one's place, and the bone it hangs on)
JOINT_AT = {"Waist": ("Bone.004", middle(0.0)), "Chest": ("Waist", middle(0.19)), "Head": ("Chest", middle(0.45)),
            "Hair": ("Head", pose(V((0.0, HC.y - 0.05, -0.09)))), "Arm": ("Chest", SHO), "Fore": ("Arm", ELB)}
extra = [("IoV_" + n, ("IoV_" if up in MB else "") + up, to_big(MM @ at)) for n, (up, at) in ((n, JOINT_AT[n]) for n in MB)]
write_skin(out, "kolga", rig, objects, lambda o, vi: parts_w[o.name][vi], part_of=part_name, extra=extra)
for o in objects:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "kolga", icon_from=(1.0, -0.3, 0.4), icon_roll=0.0, painted=True, size=3.0)
with open(os.path.join(out, "kolga_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where her figure's heart is, in her body mesh's space: the mod puts her cold light there)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ (HINGE + (GLOW_AT - HINGE) * HS)))
