# Hafdís, the fallen valkyrie: she fell from the sky long ago and burned in the fall; the sea's guardian, last keeper
# of the hidden islet, Grímr's mother. Her own body (the user's choice for the bosses, 2026-12-12: no one should know the
# game's creature in her) on the Fallen Valkyrie's skeleton, so its flight and its fight still work. Concept: the
# user's (2026-12-13, from Fable's advice: bare face and hair, a white-gold accent, "the first day of the world"): a
# tall gaunt woman, skin of cracked charcoal-ash plates with white-gold light under the cracks, wild ash-grey hair,
# glowing white-gold eyes, a torn scorched wrap at her hips, gold bands on her arms and a gold collar, clawed hands,
# great ragged burnt wings with bare bone showing at their tips.
# The game's valkyrie has no arms apart from her wings: her arms are the wings' leading edges (the claws at the wrist,
# the wing's bare bone finger beyond, the long feathers hanging from the arm), and her legs bend as a bird's. So hers
# are too: a woman's arms out along the wing bones, her hand at the wrist, the feathers where the game's are (and
# weighted as the game's, so they fold and beat as its); her legs a woman's on the bird's bones, standing on her toes.
# Space: models/_creature.py (the rig dump, "Valkyrie"). She faces -z; her left is +x (the bones' l_).
#   blender --background --factory-startup --python models/hafdis.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Hafdis", "Valkyrie")
V = Vector
idx = rig.index
rnd = random.Random(23)
J = {n: rig.bone_world(i).to_translation() for i, n in enumerate(rig.bones)}

def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)
def spow(v, e):
    return math.copysign(abs(v) ** e, v)

MAT = {
    "Skin": material("IoV_HafdisSkinAsh", (0.35, 0.34, 0.33), 0.9),  # (a step lighter, apart from the wrap and the feathers: one dark mass, Fable's seventh review)        # charcoal-ash plates (their cracks painted, lit)
    "Face": material("IoV_HafdisFaceAsh", (0.39, 0.38, 0.36), 0.9),  # (lighter: her face was lost under her hair in the game)
    "Hair": material("IoV_HafdisHairAsh", (0.54, 0.54, 0.52), 1.0),  # (a step down: it went cream in the sun)        # ash grey, wild
    "Feathers": material("IoV_HafdisFeathersBurnt", (0.25, 0.24, 0.23), 0.95),  # burnt dark grey, rust at the singed edges (painted)
    "Bone": material("IoV_HafdisWingBone", (0.44, 0.42, 0.38), 0.8),       # the wings' bare bone
    "Claws": material("IoV_HafdisClaws", (0.13, 0.12, 0.12), 0.6),
    "Cloth": material("IoV_HafdisWrapScorched", (0.29, 0.24, 0.20), 1.0),  # (warmer: it was lost on her skin)  # the old dress, scorched
    "Gold": material("IoV_HafdisGoldBands", (0.60, 0.49, 0.30), 0.4, 0.7),
    "Eyes": material("IoV_HafdisEyesDawn", (0.96, 0.91, 0.74), 0.3, 0.0, (0.85, 0.74, 0.45)),  # white-gold, lit: the first dawn
}
DAWN = (0.97, 0.90, 0.66)  # (the cracks' light: white-gold, the one accent)
GLOWC = (1.0, 0.86, 0.52)

def grid(rings, closed=True):
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    for r0, r1 in zip(vs, vs[1:]):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    return bm
def thicken(bm, thick):
    # a back face for each, thick in along each point's own normal, open edges closed (Blender's solidify spiked at folds)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges[:])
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
def cone(base, d, L, r0, sides=5, bend=None):
    bm = bmesh.new()
    d = V(d).normalized()
    u = d.cross(V((0, 1, 0)) if abs(d.y) < 0.9 else V((1, 0, 0))).normalized()
    w = d.cross(u)
    ring = [bm.verts.new(V(base) + (u * math.cos(math.tau * i / sides) + w * math.sin(math.tau * i / sides)) * r0) for i in range(sides)]
    tipv = bm.verts.new(V(base) + d * L + (V(bend) if bend else V((0, 0, 0))))
    for i in range(sides):
        bm.faces.new((ring[i], ring[(i + 1) % sides], tipv))
    bm.faces.new(list(reversed(ring)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
def limb(path, sides=10, wide=(0.0, 0.0, 1.0), closed_end=True):
    # a tube along path [(point, across, through)], "across" along wide (as square to the path as it can be)
    bm = bmesh.new()
    rings = []
    n = len(path)
    for k, (p, a, b) in enumerate(path):
        p = V(p)
        d = (V(path[min(k + 1, n - 1)][0]) - V(path[max(k - 1, 0)][0])).normalized()
        w = V(wide)
        w = (w - d * w.dot(d))
        if w.length < 1e-4:
            w = d.cross(V((1, 0, 0)))
        w.normalize()
        o = d.cross(w)
        rings.append([bm.verts.new(p + w * math.cos(math.tau * i / sides) * a + o * math.sin(math.tau * i / sides) * b) for i in range(sides)])
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    bm.faces.new(list(reversed(rings[0])))
    if closed_end:
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

# ---- her body: a woman's, tall and gaunt, lofted in rings (flat facets: the ash's plates) ----
ZC = 0.19  # (the line of her spine, front to back)
TORSO = [  # (y, half width, half depth, forward shift, chest)
    (0.02, 0.50, 0.40, 0.00, 0.0),
    (0.32, 0.60, 0.43, 0.00, 0.0),   # (her hips)
    (0.66, 0.53, 0.38, 0.00, 0.0),
    (0.98, 0.40, 0.30, 0.02, 0.0),   # (her waist, thin: gaunt)
    (1.24, 0.42, 0.31, 0.03, 0.0),
    (1.48, 0.47, 0.33, 0.03, 0.04),
    (1.68, 0.50, 0.34, 0.03, 0.17),  # (her breasts)
    (1.86, 0.53, 0.34, 0.02, 0.10),
    (2.04, 0.56, 0.32, 0.00, 0.015),
    (2.20, 0.60, 0.29, -0.02, 0.0),  # (under her arms)
    (2.34, 0.58, 0.26, -0.03, 0.0),
    (2.45, 0.46, 0.23, -0.03, 0.0),
    (2.53, 0.27, 0.19, -0.02, 0.0),  # (the base of her neck)
    (2.68, 0.165, 0.16, 0.00, 0.0),
    (2.90, 0.155, 0.155, 0.01, 0.0), # (up into her head)
]
TS, TE = 28, 2.0  # (round: squarer, with her limbs she was a box of planks)
def torso_ring(y, a, b, fwd, chest):
    ring = []
    for i in range(TS):
        t = math.tau * i / TS  # (0: her front, -z)
        s_, c_ = math.sin(t), math.cos(t)
        x = spow(s_, 2 / TE) * a
        zl = fwd + spow(c_, 2 / TE) * b
        if c_ > 0 and chest:
            for sd in (-1, 1):
                zl += chest * math.exp(-((x - sd * 0.25) / 0.17) ** 2) * c_ ** 0.5
        # (her ribs and the hollow under them: gaunt, the concept's)
        if c_ > 0.2 and 1.1 < y < 1.55:
            zl -= 0.03 * c_
        ring.append(V((x, y, ZC - zl)))
    return ring
bm = grid([torso_ring(*r) for r in TORSO])
vl = list(bm.verts)
lo = bm.verts.new((0.0, TORSO[0][0] - 0.06, ZC))
hi = bm.verts.new((0.0, TORSO[-1][0] + 0.02, ZC))
first, last = vl[:TS], vl[len(vl) - TS:]
for i in range(TS):
    bm.faces.new((first[(i + 1) % TS], first[i], lo))
    bm.faces.new((last[i], last[(i + 1) % TS], hi))
torso_tree = BVHTree.FromBMesh(bm)  # (her trunk alone: what her hair, her collar and her wrap are measured on, never her arms)
body_parts = [bm]
# her arms: out along the wings' bones, long and thin, to the wrist; her hand there, three long fingers up (the game's)
for s in (1, -1):
    sh, el, wr = J[("l_" if s > 0 else "r_") + "arm0"], J[("l_" if s > 0 else "r_") + "arm1"], J[("l_" if s > 0 else "r_") + "arm2"]
    body_parts.append(limb([((s * 0.40, 2.36, ZC), 0.21, 0.19),
                            (sh + V((0, 0.03, 0.0)), 0.20, 0.19),        # (the shoulder's round)
                            (sh.lerp(el, 0.2), 0.15, 0.145),
                            (sh.lerp(el, 0.55), 0.125, 0.12),
                            (el, 0.095, 0.095),                            # (the elbow, bony)
                            (el.lerp(wr, 0.3), 0.11, 0.10),
                            (el.lerp(wr, 0.7), 0.085, 0.08),
                            (wr, 0.07, 0.065)], sides=10))  # (thin, gaunt: the concept's; thicker, they were pipes)
    side = "l_" if s > 0 else "r_"
    # the hand: a palm up from the wrist, a long finger on each finger bone
    hb_ = J[side + "hand"]
    mid0 = J[side + "middlefinger_0"]
    body_parts.append(limb([(hb_ + V((0, -0.02, 0)), 0.09, 0.06), (hb_.lerp(mid0, 0.5), 0.12, 0.06), (mid0 + V((0, -0.03, 0)), 0.11, 0.055)], sides=8, wide=(1.0, 0.0, 0.0)))
    for f in ("middlefinger", "indexfinger", "ringfinger"):
        a0, a1 = J[side + f + "_0"], J[side + f + "_1"]
        tip = a1 + (a1 - a0).normalized() * 0.32
        body_parts.append(limb([(a0 + (a0 - a1).normalized() * 0.05, 0.045, 0.04), (a1, 0.038, 0.034), (tip, 0.03, 0.028)], sides=6))
# her legs: a woman's on the bird's bones: a long thigh, the shin back to a high heel, a long foot down to her toes
for s in (1, -1):
    side = "l_" if s > 0 else "r_"
    hip, knee, ank, foot = J[side + "leg0"], J[side + "leg1"], J[side + "leg2"], J[side + "foot"]
    body_parts.append(limb([((s * 0.30, 0.62, ZC + 0.02), 0.34, 0.33),
                            (hip.lerp(knee, 0.12), 0.33, 0.32),
                            (hip.lerp(knee, 0.5) + V((0, 0, -0.03)), 0.27, 0.27),
                            (knee + V((0, 0.05, 0)), 0.19, 0.19),           # (the knee)
                            (knee.lerp(ank, 0.35) + V((0, 0, 0.04)), 0.19, 0.2),  # (the calf)
                            (knee.lerp(ank, 0.75), 0.13, 0.13),
                            (ank, 0.10, 0.11),                              # (her heel, high)
                            (ank.lerp(foot, 0.6), 0.09, 0.10),
                            (foot + V((0, 0.02, 0)), 0.10, 0.09)], sides=10))
    for t in ("a", "b", "c"):
        t0, t1 = J[side + "toe_" + t + "0"], J[side + "toe_" + t + "1"]
        tip = t1 + (t1 - t0).normalized() * 0.12
        body_parts.append(limb([(foot.lerp(t0, 0.3), 0.06, 0.05), (t1, 0.05, 0.04), (tip, 0.035, 0.03)], sides=6, wide=(1.0, 0.0, 0.0)))
body_bm = bmesh.new()
for b_ in body_parts:
    me_ = bpy.data.meshes.new("tmp")
    b_.to_mesh(me_)
    b_.free()
    body_bm.from_mesh(me_)
    bpy.data.meshes.remove(me_)
bmesh.ops.recalc_face_normals(body_bm, faces=body_bm.faces)
ob = link("Body", body_bm, MAT["Skin"])
body = ob.data
print("IoV body points:", len(body.vertices), "faces:", len(body.polygons))

# ---- weights: the valkyrie's bones as segments (bone heat), each side its own ----
arm_data = bpy.data.armatures.new("Rig")
arm = bpy.data.objects.new("Rig", arm_data)
scene().collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
SEG = {"hip": (V((0, 0.0, ZC)), J["spine0"]), "spine0": (J["spine0"], J["spine1"]), "spine1": (J["spine1"], J["spine2"]),
       "spine2": (J["spine2"], J["neck"]), "neck": (J["neck"], J["head"]), "head": (J["head"], V((0, 3.6, 0.15)))}
for side in ("l_", "r_"):
    s = 1 if side == "l_" else -1
    SEG[side + "shoulder"] = (V((s * 0.15, 2.45, ZC)), J[side + "arm0"])
    SEG[side + "arm0"] = (J[side + "arm0"], J[side + "arm1"])
    SEG[side + "arm1"] = (J[side + "arm1"], J[side + "arm2"])
    SEG[side + "hand"] = (J[side + "hand"], J[side + "middlefinger_0"])
    for f in ("middlefinger", "indexfinger", "ringfinger"):
        a0, a1 = J[side + f + "_0"], J[side + f + "_1"]
        SEG[side + f + "_0"] = (a0, a1)
        SEG[side + f + "_1"] = (a1, a1 + (a1 - a0).normalized() * 0.4)
    SEG[side + "leg0"] = (J[side + "leg0"], J[side + "leg1"])
    SEG[side + "leg1"] = (J[side + "leg1"], J[side + "leg2"])
    SEG[side + "leg2"] = (J[side + "leg2"], J[side + "foot"])
    SEG[side + "foot"] = (J[side + "foot"], J[side + "toe_b0"] + V((0, 0, -0.05)))
    for t in ("a", "b", "c"):
        t0, t1 = J[side + "toe_" + t + "0"], J[side + "toe_" + t + "1"]
        SEG[side + "toe_" + t + "0"] = (t0, t1)
        SEG[side + "toe_" + t + "1"] = (t1, t1 + (t1 - t0).normalized() * 0.15)
for name, (h, t) in SEG.items():
    eb = arm_data.edit_bones.new(name)
    eb.head, eb.tail = h, t
for name in SEG:
    upn = rig.parent[idx[name]]
    if upn in SEG:
        arm_data.edit_bones[name].parent = arm_data.edit_bones[upn]
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.object.select_all(action="DESELECT")
ob.select_set(True)
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.parent_set(type="ARMATURE_AUTO")
groups = {g.index: g.name for g in ob.vertex_groups}
weights = []
for v in body.vertices:
    sums = {}
    for g in v.groups:
        name = groups[g.group]
        if v.co.x < -0.06 and name.startswith("l_") or v.co.x > 0.06 and name.startswith("r_"):
            continue
        if g.weight > 0 and name in idx:
            sums[idx[name]] = g.weight
    # (inboard of the shoulder joint, her back and chest stay her body's, not the arm's: as the arm comes down, the
    # skin there swung out with it on the giants)
    sd = "l_" if v.co.x > 0 else "r_"
    jx = abs(J[sd + "arm0"].x)
    keep = smooth01((abs(v.co.x) - (jx - 0.3)) / 0.3)
    moved = 0.0
    for b in list(sums):
        if rig.bones[b] in (sd + "arm0", sd + "arm1") and v.co.y > 1.8:
            moved += sums[b] * (1 - keep)
            sums[b] *= keep
    if moved > 0:
        sums[idx[sd + "shoulder"]] = sums.get(idx[sd + "shoulder"], 0.0) + moved
    weights.append(norm4(sums or {idx["spine1"]: 1.0}))
for o in (ob,):
    o.parent = None
    o.modifiers.clear()
bpy.data.objects.remove(arm)

body.calc_loop_triangles()
tris = [tuple(lt.vertices) for lt in body.loop_triangles]
verts = [v.co.copy() for v in body.vertices]
tree = BVHTree.FromPolygons([tuple(p) for p in verts], tris)
def body_w(p):
    near, normal, index, dist = tree.find_nearest(p)
    a, b, c = (verts[i] for i in tris[index])
    area = ((b - a).cross(c - a)).length or 1e-12
    wa = ((b - near).cross(c - near)).length / area
    wb = ((c - near).cross(a - near)).length / area
    wc = max(0.0, 1.0 - wa - wb)
    sums = {}
    for corner, cw in zip(tris[index], (wa, wb, wc)):
        for bone, bw in weights[corner]:
            if bw > 0:
                sums[bone] = sums.get(bone, 0.0) + bw * cw
    return sums
def mix(a, b, k):
    o = {}
    for d, f in ((a, 1.0 - k), (b, k)):
        t = sum(d.values()) or 1.0
        for bone, w in d.items():
            o[bone] = o.get(bone, 0.0) + w / t * f
    return o
def only(name):
    return {idx[name]: 1.0}
def dirw(phi):
    return V((math.sin(phi), 0.0, -math.cos(phi)))  # (0: her front, -z)
def outer(y, phi, far=3.0, cz=ZC, t=None, miss=0.0):
    d = dirw(phi)
    hit = (t or tree).ray_cast(V((0.0, y, cz)) + d * far, -d, far)
    return far - hit[3] if hit[0] is not None else miss
def clear(p, gap, t=None):
    near, normal, index, dist = (t or tree).find_nearest(p)
    if near is None:
        return p
    h = (p - near).dot(normal)
    return p + normal * (gap - h) if h < gap else p

part_w = {}
def part(name, mat, bm, weigh, thick=None):
    if thick:
        thicken(bm, thick)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = link(name, bm, MAT[mat])
    part_w[name] = [norm4(weigh(v.co.copy())) for v in o.data.vertices]
    return o

# ---- her head: made in a small frame of its own (front +z, as Kólga's maiden's), then set on her neck turned to -z
# and her size: squarer than an egg, a jaw, gaunt hollow cheeks, sharp cheekbones; her face's planes cut in ----
from _face import shape_face, lock, lids
HC = V((0.0, 0.625, 0.012))
RX, RY, RZ = 0.074, 0.134, 0.092
def egg(v, grow=0.0):
    x, y, z = v
    x = spow(x, 0.82)
    z = spow(z, 0.82)
    if y < -0.55:
        y = -0.55 - (-y - 0.55) * 0.55
    ty = max(0.0, -y)
    xs = RX * (1.0 - 0.36 * ty ** 1.6) + grow
    zs = (RZ * (1.0 - 0.05 * ty ** 2) if z > 0 else RZ * (1.12 - 0.42 * ty ** 1.2)) + grow
    return HC + V((x * xs, y * (RY + grow), z * zs))
hb = bmesh.new()
bmesh.ops.create_icosphere(hb, subdivisions=6, radius=1.0)
for v in hb.verts:
    v.co = egg(v.co)
H_LO = min(v.co.y for v in hb.verts)
HEAD_H = max(v.co.y for v in hb.verts) - H_LO
EYE_Y = H_LO + HEAD_H * 0.5
EYE = V((0.0, EYE_Y, max(v.co.z for v in hb.verts if abs(v.co.x) < 0.012 and abs(v.co.y - EYE_Y) < 0.015)))
shape_face([v.co for v in hb.verts], EYE, HEAD_H, (0, 0, 1), (0, 1, 0),
           dict(brow=0.065, socket=0.07, nose=0.12, nose_w=0.062, cheek=0.06, hollow=0.055, chin=0.05, mouth=0.028, nose_len=0.25,
                eye_u=0.155, taper=0.5, frown=0.06, wing=0.02, fold=0.012))
for v in hb.verts:  # (thin lips)
    d_ = v.co - EYE
    if d_.z > -0.35 * HEAD_H:
        for vv, amp in ((-0.36, 0.018), (-0.42, 0.022)):
            v.co.z += amp * HEAD_H * math.exp(-((d_.x / (0.09 * HEAD_H)) ** 2 + ((d_.y - vv * HEAD_H) / (0.022 * HEAD_H)) ** 2))
tmp_me = bpy.data.meshes.new("tmphead")
hb.to_mesh(tmp_me)
hb.free()
tmp_ob = bpy.data.objects.new("tmphead", tmp_me)
scene().collection.objects.link(tmp_ob)
dm_ = tmp_ob.modifiers.new("Dec", "DECIMATE")
dm_.ratio = 0.12
dg = bpy.context.evaluated_depsgraph_get()
hb = bmesh.new()
hb.from_mesh(tmp_ob.evaluated_get(dg).to_mesh())
bpy.data.objects.remove(tmp_ob)
bpy.data.meshes.remove(tmp_me)
bmesh.ops.triangulate(hb, faces=hb.faces)
head_bvh_l = BVHTree.FromBMesh(hb)
def front_z(x, y):
    h_ = head_bvh_l.ray_cast(V((x, y, HC.z + 0.3)), V((0.0, 0.0, -1.0)), 1.0)
    return h_[0].z if h_[0] is not None else HC.z + RZ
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
EYE_X = 0.032
meyes, mlids = [], []
for s in (1, -1):
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=1, radius=0.016)  # (bigger: she makes an offer, her eyes found at 5 m, Fable's seventh review)
    bmesh.ops.scale(e, vec=(1.35, 0.55, 0.45), verts=e.verts)
    bmesh.ops.rotate(e, verts=e.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(s * 0.14, 3, "Z"))
    hit_ = head_bvh_l.ray_cast(V((s * EYE_X, EYE_Y - 0.002, HC.z + 0.3)), V((0.0, 0.0, -1.0)), 1.0)
    bmesh.ops.translate(e, vec=(s * EYE_X, EYE_Y - 0.002, hit_[0].z - 0.0015), verts=e.verts)
    meyes.append(e)
    mlids.append(lids(V((s * EYE_X, EYE_Y - 0.002, hit_[0].z - 0.0022)), (0.016 * 1.35, 0.016 * 0.60, 0.016 * 0.52), s * 0.16, 1, upper=0.36, lower=-0.6, grow=1.12))
# her hair's cap over her head (the locks come after, set out in her size, clear of her shoulders)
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
# set on her neck: turned to face -z, her size (her head 0.8 m, chin to crown)
HCW = V((0.0, 3.13, 0.11))
HSCL = 0.80 / HEAD_H
MH = Matrix.Translation(HCW) @ Matrix.Rotation(math.pi, 4, "Y") @ Matrix.Scale(HSCL, 4) @ Matrix.Translation(-HC)
for bm_ in (hb, fbm, cap) + tuple(meyes) + tuple(mlids):
    bmesh.ops.transform(bm_, matrix=MH, verts=bm_.verts)
part("Head", "Skin", hb, lambda p: only("head"))
part("Face", "Face", fbm, lambda p: only("head"))
part("Eyes", "Eyes", merge(meyes), lambda p: only("head"))
part("Lids", "Face", merge(mlids), lambda p: only("head"))
head_tree = BVHTree.FromObject(bpy.data.objects["Head"], bpy.context.evaluated_depsgraph_get())
def head_r(phi, y, grow=0.03):
    # how far her hair stands out from her head's middle at height y (from her cheekbones down it falls straight)
    o_ = V((HCW.x, min(max(y, HCW.y), HCW.y + 0.4), HCW.z))
    hit = head_tree.ray_cast(o_, dirw(phi), 2.0)
    return (hit[3] if hit[0] is not None else 0.3) + grow
# ---- her hair: wild, ash grey, to her shoulders and down her upper back, strands standing out (the concept's) ----
def hang(phi, y, f, k, clear_=0.05):
    r = max(head_r(phi, y) + clear_, outer(y, phi, cz=HCW.z, t=torso_tree) + clear_ + 0.03 if y < 2.62 else 0.0)
    r += 0.06 * math.sin(f * 6.0 + k * 2.3) * f + 0.12 * f * f  # (waves; the ends standing out, wild)
    ph = phi + 0.22 * math.sin(f * 4.0 + k * 1.7) * f
    return V((0.0, y, HCW.z)) + dirw(ph) * r
locks = [cap]
NL = 17
for k in range(NL):
    phi = math.radians(105.0 + 150.0 * k / (NL - 1))  # (round the back of her head, ear to ear)
    side_ = abs(phi - math.pi) / math.radians(75.0)
    y_root = HCW.y + 0.12 - 0.1 * side_
    y_end = 1.95 + 0.45 * side_ ** 1.3 + rnd.uniform(-0.08, 0.08)
    hs = [y_root, HCW.y - 0.1] + [2.72 + (y_end - 2.72) * f for f in (0.0, 0.25, 0.5, 0.75, 1.0)]
    pts = [hang(phi, y, j / (len(hs) - 1), k, 0.02 if j == 0 else 0.05) for j, y in enumerate(hs)]
    w0 = rnd.uniform(0.11, 0.15)
    locks.append(lock(pts, [w0 * 0.7, w0, w0 * 1.1, w0, w0 * 0.85, w0 * 0.6, w0 * 0.25], lambda p: V((p.x, 0.0, p.z - HCW.z)), depth=0.55, sides=6))
NC = 9
for k in range(NC):  # (back over her crown from her brow, then down with the others)
    a = math.radians(-50.0 + 100.0 * k / (NC - 1))
    pts = []
    for psi in (52.0, 76.0, 100.0, 126.0, 152.0, 176.0):
        ps = math.radians(psi)
        u = V((math.sin(a), math.cos(a) * math.sin(ps), math.cos(a) * math.cos(ps)))
        pts.append(MH @ egg(u, 0.004 + 0.008 * smooth01((psi - 52.0) / 50.0)))
    phi = math.pi + a * 0.9
    y_end = 2.0 + 0.3 * abs(a) + rnd.uniform(-0.08, 0.08)
    for f in (0.25, 0.5, 0.75, 1.0):
        y = HCW.y - 0.2 + (y_end - HCW.y + 0.2) * f
        pts.append(hang(phi, y, f, k + 20, 0.09))
    w0 = rnd.uniform(0.10, 0.13)
    locks.append(lock(pts, [w0 * 0.15, w0 * 0.7, w0, w0, w0, w0 * 1.05, w0 * 1.05, w0 * 0.9, w0 * 0.6, w0 * 0.25], lambda p: V((p.x, (p.y - HCW.y) * 0.6 if p.y > HCW.y else 0.0, p.z - HCW.z)), depth=0.3, sides=6))
for s in (1, -1):  # (strands at her temples, framing her face, wild)
    for deg, y_end in ((76.0, 2.62), (92.0, 2.5)):
        phi = s * math.radians(deg)
        pts = []
        for j, y in enumerate((HCW.y + 0.15, HCW.y - 0.05, HCW.y - 0.25, 2.72, y_end)):
            r = head_r(phi, y) + (0.0 if j == 0 else 0.02) + 0.028 * j + 0.03 * math.sin(j * 1.9)
            pts.append(V((0.0, y, HCW.z)) + dirw(phi + s * 0.05 * j) * r)
        locks.append(lock(pts, [0.05, 0.075, 0.07, 0.055, 0.02], lambda p: V((p.x, 0.0, p.z - HCW.z)), depth=0.5))
def hair_w(p):
    return mix(only("head"), body_w(p), smooth01((2.85 - p.y) / 0.45))
part("Hair", "Hair", merge(locks), hair_w)

# ---- gold: a collar round her neck, two plates on it before; two bands round each upper arm ----
gold = []
ring_ = [V((0.0, 2.6 + 0.03 * math.cos(math.tau * i / 20), ZC)) + dirw(math.tau * i / 20) * (outer(2.6, math.tau * i / 20, t=torso_tree) + 0.04) for i in range(20)]
gold.append(tube([tuple(p) for p in ring_], 0.04, sides=5, closed=True))
for s in (1, -1):
    c_ = V((0.0, 2.6, ZC)) + dirw(s * 0.45) * (outer(2.6, s * 0.45, t=torso_tree) + 0.08)
    pl = bmesh.new()
    n_ = dirw(s * 0.45)
    u_ = V((0, 1, 0)).cross(n_).normalized()
    vs = [pl.verts.new(c_ + u_ * du + V((0, dv, 0)) - n_ * 0.03) for du, dv in ((-0.04, -0.06), (0.04, -0.06), (0.04, 0.05), (-0.04, 0.05))]  # (small: big, they were two boxes on her throat)
    pl.faces.new(vs)
    thicken(pl, 0.03)
    gold.append(pl)
    side = "l_" if s > 0 else "r_"
    sh, el = J[side + "arm0"], J[side + "arm1"]
    for f in (0.3, 0.38):
        c_ = sh.lerp(el, f)
        rr = 0.0
        for k in range(12):
            a = math.tau * k / 12
            d = V((0.0, math.cos(a), math.sin(a)))
            hit = tree.ray_cast(c_ + d * 1.0, -d, 1.0)
            rr = max(rr, 1.0 - hit[3] if hit[0] is not None else 0.17)
        gold.append(tube([tuple(c_ + V((0.0, math.cos(math.tau * k / 14), math.sin(math.tau * k / 14))) * (rr + 0.02)) for k in range(14)], 0.028, sides=4, closed=True))
part("Gold", "Gold", merge(gold), lambda p: body_w(p))

# ---- claws: on her fingers' ends and her toes' ----
claws = []
claw_bone = []
for side in ("l_", "r_"):
    for f in ("middlefinger", "indexfinger", "ringfinger"):
        a0, a1 = J[side + f + "_0"], J[side + f + "_1"]
        d = (a1 - a0).normalized()
        tip = a1 + d * 0.32
        claws.append(cone(tip - d * 0.04, d + V((0, 0, -0.35)), 0.34, 0.035, sides=5, bend=(0, 0, -0.06)))
    for t in ("a", "b", "c"):
        t0, t1 = J[side + "toe_" + t + "0"], J[side + "toe_" + t + "1"]
        d = (t1 - t0).normalized()
        claws.append(cone(t1 + d * 0.1, d + V((0, -0.4, 0)), 0.16, 0.03, sides=4))
    d0, d1 = J[side + "toe_d0"], J[side + "toe_d1"]
    claws.append(cone(d0, (d1 - d0).normalized() + V((0, -0.3, 0)), 0.22, 0.04, sides=4))  # (a spur behind her heel)
def claw_w(p):
    best = min(((p - (J[n] + (J[n] - J[rig.parent[idx[n]]]).normalized() * 0.2)).length, n) for n in rig.bones if (n.endswith("finger_1") or (n.startswith(("l_toe", "r_toe")) and n.endswith("1")) or n.endswith("toe_d0")) and rig.parent[idx[n]] in J)
    return only(best[1])
part("Claws", "Claws", merge(claws), claw_w)

# ---- her wings: the bare bone of the wing's finger out from the wrist; long burnt feathers hanging from her arm
# and from that bone, where the game's are, behind her arm; shorter coverts over their roots; some burnt short, a few
# gone; weighted as the game's own feathers there, so they fold and beat as its ----
bones_ = []
for side in ("l_", "r_"):
    w0_, w1_ = J[side + "arm2"], J[side + "arm2_feathers"]
    bones_.append(limb([(w0_, 0.085, 0.08), (w0_.lerp(w1_, 0.12), 0.07, 0.065), (w0_.lerp(w1_, 0.55), 0.05, 0.05), (w0_.lerp(w1_, 0.92), 0.035, 0.035), (w1_ + (w1_ - w0_).normalized() * 0.15, 0.015, 0.015)], sides=6))
    k_ = bmesh.new()
    bmesh.ops.create_icosphere(k_, subdivisions=1, radius=0.12)
    bmesh.ops.translate(k_, vec=w0_, verts=k_.verts)
    bones_.append(k_)
def wingbone_w(p):
    side = "l_" if p.x > 0 else "r_"
    w = rig.weights_near(p, {idx[side + "arm1"], idx[side + "arm2"]})
    return dict(w) if w else only(side + "arm2")
part("WingBone", "Bone", merge(bones_), wingbone_w)
FEATHER_BONES = {}
for side in ("l_", "r_"):
    FEATHER_BONES[side] = {idx[side + n] for n in ("arm0", "arm1", "arm2", "arm_feathers", "arm2_feathers", "shoulder")}
def edge_point(side, u):
    # a point along her wing's leading edge, u 0 (her shoulder) .. 1 (the wing's tip)
    s = 1 if side == "l_" else -1
    pts = [V((s * 0.75, 2.3, ZC)), J[side + "arm1"], J[side + "arm2"], J[side + "arm2_feathers"]]
    us = [0.0, 0.3, 0.55, 1.0]
    for (u0, p0), (u1, p1) in zip(zip(us, pts), zip(us[1:], pts[1:])):
        if u <= u1:
            return p0.lerp(p1, (u - u0) / (u1 - u0))
    return pts[-1]
def feather(root, d, L, w, zoff, cup=0.08, ragged=False):
    # a long feather: a blade from root along d, widest a third down, to a point; cupped back; its tip a little ragged
    d = d.normalized()
    side_v = d.cross(V((0, 0, 1))).normalized()
    bm = bmesh.new()
    rows = []
    for k, (f, wf) in enumerate(((0.0, 0.45), (0.3, 1.0), (0.62, 0.9), (0.88, 0.55))):
        c_ = root + d * (L * f) + V((0, 0, zoff + cup * math.sin(math.pi * f)))
        rows.append([bm.verts.new(c_ - side_v * w * wf * 0.5), bm.verts.new(c_ + V((0, 0, cup * 0.6)) ), bm.verts.new(c_ + side_v * w * wf * 0.5)])
    tipp = root + d * L + V((0, 0, zoff)) + side_v * (w * 0.25 if ragged else 0.0)
    t = bm.verts.new(tipp)
    for r0, r1 in zip(rows, rows[1:]):
        bm.faces.new((r0[0], r0[1], r1[1], r1[0]))
        bm.faces.new((r0[1], r0[2], r1[2], r1[1]))
    r = rows[-1]
    bm.faces.new((r[0], r[1], t))
    bm.faces.new((r[1], r[2], t))
    thicken(bm, 0.025)
    return bm
feathers = []
FEATHER_LINES = []  # (for the paint: their shafts, the roots lit)
for side in ("l_", "r_"):
    s = 1 if side == "l_" else -1
    NF = 30
    for k in range(NF):
        u = 0.03 + 0.95 * k / (NF - 1)
        if k in (11, 23):  # (gone: the bone between shows)
            continue
        root = edge_point(side, u) + V((0, -0.08, 0.0))
        ang = math.radians(4.0 + 62.0 * smooth01((u - 0.45) / 0.55))  # (straight down by her body, out and down at the tip)
        d = V((s * math.sin(ang), -math.cos(ang), 0.0))
        L = (2.5 + 1.4 * smooth01(u / 0.5) - 1.2 * smooth01((u - 0.7) / 0.3)) * rnd.uniform(0.9, 1.08)
        burnt = rnd.random() < 0.16
        if burnt:
            L *= 0.55
        w = 0.34 + 0.1 * smooth01(u / 0.4)
        feathers.append(feather(root, d, L, w, 0.30 + 0.03 * (k % 2), ragged=burnt or rnd.random() < 0.3))
        FEATHER_LINES.append((root + V((0, 0, 0.26)), root + d * L * 0.45 + V((0, 0, 0.26)), burnt, u))
    for k in range(24):  # (the coverts: shorter, over the long ones' roots)
        u = 0.02 + 0.93 * k / 23
        root = edge_point(side, u) + V((0, -0.05, 0.0))
        ang = math.radians(6.0 + 50.0 * smooth01((u - 0.45) / 0.55))
        d = V((s * math.sin(ang), -math.cos(ang), 0.0))
        L = (1.05 + 0.35 * math.sin(math.pi * u)) * rnd.uniform(0.85, 1.1)
        feathers.append(feather(root, d, L, 0.3, 0.13 + 0.02 * (k % 2), cup=0.05, ragged=rnd.random() < 0.3))
def feather_w(p):
    side = "l_" if p.x > 0 else "r_"
    w = rig.weights_near(p, FEATHER_BONES[side])
    return dict(w) if w else only(side + "arm_feathers")
part("Feathers", "Feathers", merge(feathers), feather_w)

# ---- her wrap: bands of scorched cloth round her hips and waist, torn panels hanging to her knees ----
cloth = []
for k, (y0, tilt) in enumerate(((0.5, 0.07), (0.82, -0.05))):
    rows_ = []
    for dy in (-0.08, 0.08):
        row = []
        for i in range(32):
            phi = math.tau * i / 32
            y = y0 + dy + tilt * math.sin(phi)
            row.append(V((0.0, y, ZC)) + dirw(phi) * (outer(y, phi, t=torso_tree) + 0.075 + 0.012 * k))
        rows_.append(row)
    b_ = grid(rows_)
    thicken(b_, 0.025)
    cloth.append(b_)
PANELS = []
for k in range(11):
    phi = math.tau * k / 11 + rnd.uniform(-0.08, 0.08)
    width = rnd.uniform(0.42, 0.58)
    bottom = rnd.uniform(-1.25, -0.75)
    cols = 4
    rows_ = []
    for j in range(7):
        f = j / 6
        y = 0.45 + (bottom - 0.45) * f
        row = []
        for c in range(cols):
            a = phi + (c / (cols - 1) - 0.5) * width
            yy = y - (0.12 * rnd.random() if j == 6 else 0.0)  # (torn)
            row.append(V((0.0, yy, ZC)) + dirw(a) * (max(outer(yy, a, far=4.0), outer(0.4, a, t=torso_tree)) + 0.06))  # (straight down from her hips, out over her thighs: between her legs it fell in to a rod)
        rows_.append(row)
    b_ = grid(rows_, closed=False)
    thicken(b_, 0.02)
    cloth.append(b_)
    PANELS.append(phi)
def cloth_w(p):
    phi = math.atan2(p.x, -(p.z - ZC))
    if abs(phi) < 0.45 and p.y < 0.35:  # (the front panel: on the game's hanging cloth)
        f = smooth01((0.35 - p.y) / 1.4)
        return mix(only("hip_cloth_0"), only("hip_cloth_1") if p.y > -0.75 else only("hip_cloth_2"), f)
    return body_w(p)
part("Cloth", "Cloth", merge(cloth), cloth_w)

parts = [o for o in scene().objects if o.type == "MESH" and o is not ob]
print("IoV parts:", ", ".join("%s %d" % (o.name, len(o.data.polygons)) for o in [ob] + parts))

# ---- previews (IOV_LOOK) ----
preview = os.environ.get("IOV_LOOK")
def look_at(cam, eye, target):
    f = (V(target) - V(eye)).normalized()
    zc = -f
    upv = V((0, 1, 0)) if abs(f.y) < 0.95 else V((0, 0, -1))
    xc = upv.cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = V(eye)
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
C0 = V((0.0, 0.6, 0.2))
VIEWS = (("0front", tuple(C0 + V((0, 0.5, -30))), tuple(C0), 19.0, 1100, 800),
         ("1side", tuple(C0 + V((30, 0.5, 0))), tuple(C0), 8.5, 600, 800),
         ("2back", tuple(C0 + V((0, 0.5, 30))), tuple(C0), 19.0, 1100, 800),
         ("3three", tuple(C0 + V((-20, 6, -20))), tuple(C0), 19.0, 1100, 800))
CB = V((0.0, 1.6, 0.2))
CLOSE = (("0front", tuple(CB + V((0, 0.3, -30))), tuple(CB), 5.0, 700, 800), ("1left", tuple(CB + V((30, 0.3, 0))), tuple(CB), 5.0, 700, 800),
         ("2back", tuple(CB + V((0, 0.3, 30))), tuple(CB), 5.0, 700, 800), ("3three", tuple(CB + V((-20, 4, -20))), tuple(CB), 5.0, 700, 800))
CF = V((0.0, 3.1, 0.1))
FACEV = (("0front", tuple(CF + V((0, 0, -30))), tuple(CF), 1.4, 600, 600), ("1three", tuple(CF + V((-16, 2, -24))), tuple(CF), 1.4, 600, 600), ("2side", tuple(CF + V((30, 0, 0))), tuple(CF), 1.4, 600, 600))
if preview:
    shots("hafdis_", VIEWS)

# ---- painted ----
smooth_shading()
for o_ in [ob] + parts:  # (flat: the ash's plates, the feathers', the bone's)
    if o_.name in ("Face", "Lids", "Feathers", "WingBone", "Claws", "Hair"):  # (her body and head smooth: flat, she was a robot of planks)
        for p_ in o_.data.polygons:
            p_.use_smooth = False
from _paint import paint
marks = []
fullbvh = BVHTree.FromPolygons([tuple(p) for p in verts], tris)
def on_body(p):
    near, normal, index, dist = tree.find_nearest(V(p))
    return near
# the cracks: white-gold light under her ash plates, branching, most on her chest, face, arms and hands (the concept's)
def crack(start, way, n, step, width, lit=True):
    p = on_body(start)
    pts = [p]
    d = V(way).normalized()
    for k in range(n):
        d = (d + V((rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6), rnd.uniform(-0.6, 0.6)))).normalized()
        p = on_body(p + d * step)
        pts.append(p)
    marks.append(stroke([tuple(q) for q in pts], width, DAWN if lit else (0.16, 0.15, 0.15), part="Skin", depth=0.08, outline=False, glow=GLOWC if lit else None, min_texels=1.2))
    return pts
# her sternum's: a Y from between her breasts, branching up to her collarbones
y0 = V((0.0, 1.95, ZC - 0.6))
crack(y0, (0, -1, 0), 4, 0.12, 0.035)
crack(y0, (1, 1, 0), 5, 0.12, 0.03)
crack(y0, (-1, 1, 0), 5, 0.12, 0.03)
for k in range(22):  # (over her body: belly, sides, back, thighs, shins)
    phi = rnd.uniform(-math.pi, math.pi)
    y = rnd.uniform(-2.6, 2.3)
    r_ = outer(y, phi, far=4.0, t=torso_tree) if y > 0.4 else 0.0
    if y > 0.4:
        st = V((0.0, y, ZC)) + dirw(phi) * r_
    else:
        s = 1 if rnd.random() < 0.5 else -1
        side = "l_" if s > 0 else "r_"
        a_ = J[side + "leg0"].lerp(J[side + "leg1"], rnd.random()) if y > -1.3 else J[side + "leg1"].lerp(J[side + "leg2"], rnd.random())
        st = a_ + V((0, 0, -0.3))
    crack(st, (rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0), rnd.randint(3, 6), 0.13, 0.026)
for side in ("l_", "r_"):  # (along her arms, and on her hands bright)
    for k in range(6):
        f = rnd.random()
        st = J[side + "arm0"].lerp(J[side + "arm2"], f) + V((0, rnd.choice((-0.3, 0.3)), -0.2))
        crack(st, (1 if side == "l_" else -1, rnd.uniform(-0.5, 0.5), 0), rnd.randint(3, 5), 0.14, 0.026)
    crack(J[side + "hand"] + V((0, 0.1, -0.2)), (0, 1, 0), 3, 0.08, 0.024)
# her ash's plates: dark cracks between them, unlit, finer
for k in range(40):
    phi = rnd.uniform(-math.pi, math.pi)
    y = rnd.uniform(0.3, 2.4)
    st = V((0.0, y, ZC)) + dirw(phi) * outer(y, phi, t=torso_tree)
    crack(st, (rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0), 3, 0.12, 0.018, lit=False)
# her face: dark brows, lids, a thin mouth; cracks lit over her cheek and brow
def onface(x, y, lift=0.001):
    return tuple(MH @ V((x, y, front_z(x, y) + lift)))
FS = HSCL
for s in (1, -1):
    marks.append(stroke([onface(s * 0.012, EYE_Y + 0.021), onface(s * 0.032, EYE_Y + 0.026), onface(s * 0.053, EYE_Y + 0.019)], 0.0042 * FS, (0.14, 0.13, 0.13), part="Face", depth=0.06, outline=False, min_texels=0.3))
for s in (1, -1):  # (a soft dawn light round her eyes)
    marks.append(patch(onface(s * EYE_X, EYE_Y), 0.022 * FS, (0.62, 0.56, 0.44), 0.45, part="Face", glow=(0.30, 0.25, 0.14)))
MY_ = EYE_Y - 0.39 * HEAD_H
marks.append(stroke([onface(-0.02, MY_ + 0.001), onface(0.0, MY_ - 0.001), onface(0.02, MY_ + 0.001)], 0.003 * FS, (0.12, 0.10, 0.10), part="Face", depth=0.06, outline=False, min_texels=0.3))
for path_ in (((0.045, EYE_Y - 0.012), (0.05, EYE_Y - 0.04), (0.06, EYE_Y - 0.06), (0.055, EYE_Y - 0.085)),
              ((-0.01, EYE_Y + 0.07), (-0.02, EYE_Y + 0.05), (-0.015, EYE_Y + 0.035)),
              ((-0.04, EYE_Y - 0.07), (-0.03, EYE_Y - 0.1), (-0.04, EYE_Y - 0.12))):
    marks.append(stroke([onface(x, y) for x, y in path_], 0.0035 * FS, DAWN, part="Face", depth=0.06, outline=False, glow=GLOWC, min_texels=0.3))
# the feathers: dark shafts, singed rust edges, a light at some of their roots (the concept's)
for a, b, burnt, u in FEATHER_LINES:
    marks.append(stroke([tuple(a), tuple(b)], 0.03, (0.14, 0.13, 0.13), part="Feathers", depth=0.25, outline=False, min_texels=1.0))
    if u < 0.45 and rnd.random() < 0.45:  # (thin, down the shaft, on the inner wing only: wide dashes all over read as a barcode, Fable's seventh review)
        marks.append(stroke([tuple(a), tuple(a.lerp(b, 0.7))], 0.018, DAWN, part="Feathers", depth=0.25, outline=False, glow=GLOWC, min_texels=0.6))
for k in range(26):
    side = rnd.choice(("l_", "r_"))
    p = edge_point(side, rnd.random()) + V((0, -rnd.uniform(1.0, 3.2), 0.3))
    marks.append(patch(tuple(p), rnd.uniform(0.3, 0.6), (0.36, 0.26, 0.19), 0.55, part="Feathers"))
# the wrap: scorch along its torn edges
marks.append(band((0, 1, 0), -1.6, -0.7, (0.12, 0.11, 0.10), 0.5, part="Wrap"))
paint(out, "hafdis", 1024, up=(0.0, 1.0, 0.0), marks=marks, grain=0.8, density=0.15, grain_cap=(0.12, 0.05), densities={"Face": 4.0, "Lids": 2.5, "Head": 2.0, "Eyes": 2.0, "Body": 2.2, "Feathers": 0.4, "Hair": 0.8, "Cloth": 0.8})  # (the feathers coarse, her body fine: the feathers took most of the picture and her lit cracks came out white blocks in the game)
if preview:
    shots("hafdis_tex_", VIEWS, colour="TEXTURE")
    shots("hafdis_texclose_", CLOSE, colour="TEXTURE")
    shots("hafdis_texface_", FACEV, colour="TEXTURE")

def part_name(m):
    return m.name.replace("IoV_Hafdis", "")
def weights_of(o, vi):
    return weights[vi] if o is ob else part_w[o.name][vi]
write_skin(out, "hafdis", rig, [ob] + parts, weights_of, part_of=part_name)
for o in [ob] + parts:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "hafdis", icon_from=(0.0, -1.0, 0.2), icon_roll=0.0, painted=True, size=3.0)
with open(os.path.join(out, "hafdis_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where her light is, before her chest, in her body mesh's space: the mod puts her glow there)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ (V((0.0, 1.9, ZC)) + dirw(0.0) * (outer(1.9, 0.0) + 0.4))))
