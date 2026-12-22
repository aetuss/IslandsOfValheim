# Ormr, Hafdís's husband and Grímr's father, the boldest of Sævar's captains: his crew killed each other in the mist
# while he did not draw his blade, and he alone lived; half of him is the curse's now, and he still hears them. His
# own body (the user's choice for the bosses, 2026-12-12) on the Fenring cultist's skeleton, so its animations and its
# fight still work. Concept: the user's (fable_reviews\ormr_concept_v1.webp): a tall, gaunt old sea captain, a deep
# hood, a long grey matted beard, a wet wolf-fur collar, a long sea-soaked coat torn into strips, a belt hung with his
# dead crew's arm-rings and carved tokens, an old ship's rope across his chest, the third fragment on a chain glowing a
# dim violet with violet cracks over his chest and the left of his neck and face, his left hand black with the curse,
# long clawed fingers, wolf-bent legs bare below the knee, rags wound about his shins, clawed bare feet.
# Its skeleton and body mesh's space: models/_creature.py (the rig dump, "Fenring.001"). Built as Grímr's is
# (models/grimr.py: a skeleton of points thickened, smoothed, shaped, bone heat on segments along the bones; the
# fingers modelled on the creature's own finger bones).
#   blender --background --factory-startup --python models/ormr.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin, outwards
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Ormr", "Fenring.001")
V = Vector
idx = rig.index
rnd = random.Random(7)
J = {n: rig.bone_world(i).to_translation() for i, n in enumerate(rig.bones)}
# (he faces +z; his left is -x; his head's joint at 2.2 m, his hands hang to his knees, his legs bend as a wolf's: the
# knee forward at 0.67, the hock back at 0.42, the foot at 0.10)

def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

# ---- the skeleton of points, each with its thickness: lean and long ----
pts, rad, edges = [], [], []
def pt(p, r, link=None):
    pts.append(V(p))
    rad.append(r if isinstance(r, tuple) else (r, r))
    if link is not None:
        edges.append((link, len(pts) - 1))
    return len(pts) - 1
def chain(start, points):
    last = start
    for p, r in points:
        last = pt(p, r, last)
    return last
# (fuller: an old sailor's big frame, in a heavy coat; at first he was a stick, the user said)
crotch = pt((0.0, 1.17, -0.01), 0.15)
spine = chain(crotch, [((0.0, 1.32, -0.01), 0.22), ((0.0, 1.55, -0.02), 0.245), ((0.0, 1.76, -0.04), 0.24)])  # (the waist too: pinched, Fable)
top = pt((0.0, 1.93, -0.06), 0.2, spine)
neck = chain(top, [((0.0, 2.05, -0.05), 0.065), ((0.0, 2.17, -0.01), 0.095), ((0.0, 2.28, 0.0), 0.105), ((0.0, 2.38, -0.02), 0.08)])
for s in (-1, 1):
    side = "Left" if s < 0 else "Right"
    sh, el, wr = J[side + "Arm"], J[side + "ForeArm"], J[side + "Hand"]
    clav = pt((s * 0.2, 1.95, -0.06), 0.13, top)
    shoulder = pt(sh, 0.12, clav)
    wrist = chain(shoulder, [(sh.lerp(el, 0.5), 0.105), (el, 0.09), (el.lerp(wr, 0.5), 0.085), (wr, 0.06)])  # (in his coat's sleeves: fuller than his bones)
    pt(wr.lerp(J[side + "HandMiddle1"], 0.55), 0.058, wrist)  # (the palm: its fingers are modelled apart, on their bones)
    hip, knee, hock, foot, toe = J[side + "UpLeg"], J[side + "midleg"], J[side + "LowLeg"], J[side + "Foot"], J[side + "ToeBase"]
    h = pt((s * 0.14, 1.2, -0.01), 0.14, crotch)
    k_ = chain(h, [(hip.lerp(knee, 0.4), 0.12), (knee, 0.085)])
    f_ = chain(k_, [(knee.lerp(hock, 0.5), 0.085), (hock, 0.07), (hock.lerp(foot, 0.5), 0.062), (foot, 0.065)])
    # (a long foot on the ground: its ball, its toes forward; it was a white knob, the user said)
    chain(f_, [((foot.x, 0.045, toe.z + 0.03), (0.075, 0.05)), ((foot.x, 0.04, toe.z + 0.1), (0.07, 0.04)), ((foot.x, 0.035, toe.z + 0.15), (0.055, 0.032))])

me = bpy.data.meshes.new("OrmrSkeleton")
me.from_pydata([tuple(p) for p in pts], edges, [])
ob = bpy.data.objects.new("Body", me)
scene().collection.objects.link(ob)
skin = ob.modifiers.new("Skin", "SKIN")
skin.branch_smoothing = 0.6
for i, r in enumerate(rad):
    sv = me.skin_vertices[0].data[i]
    sv.radius = r
    sv.use_root = (i == crotch)
sub = ob.modifiers.new("Smooth", "SUBSURF")
sub.levels = sub.render_levels = 2
dg = bpy.context.evaluated_depsgraph_get()
body = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
bpy.data.objects.remove(ob)
ob = bpy.data.objects.new("Body", body)
scene().collection.objects.link(ob)
print("IoV body points:", len(body.vertices), "faces:", len(body.polygons))

# the head finer, its face finer still (for the planes cut into it below)
bm = bmesh.new()
bm.from_mesh(body)
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 2.1 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=1.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 2.1 and v.co.z > -0.01 and abs(v.co.x) < 0.12 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=0.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 2.11 and v.co.z > 0.02 and abs(v.co.x) < 0.10 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=0.0)  # (finer: lips and nostrils need points)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(2.15 < v.co.y < 2.32 and v.co.z > 0.04 and abs(v.co.x) < 0.05 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=0.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
bm.to_mesh(body)
bm.free()
for v in body.vertices:
    p = v.co
    torso = smooth01((p.y - 1.15) / 0.15) * smooth01((1.95 - p.y) / 0.12) * smooth01((0.3 - abs(p.x)) / 0.1)
    p.z *= 1.0 - 0.12 * torso
    chest = smooth01((p.y - 1.45) / 0.15) * smooth01((1.98 - p.y) / 0.1) * smooth01((0.32 - abs(p.x)) / 0.1)
    p.x *= 1.0 + 0.30 * chest  # (a wide old frame, its ribs under the coat; wider still, the user)
    hips_ = smooth01((p.y - 1.0) / 0.1) * smooth01((1.5 - p.y) / 0.1) * smooth01((0.34 - abs(p.x)) / 0.1)
    p.x *= 1.0 + 0.14 * hips_
    p.y += (p.y - 2.16) * 0.08 * smooth01((p.y - 2.08) / 0.08)  # (a long old head)
body.update()
normals = [v.normal.copy() for v in body.vertices]
FRONT, UP, BACK = V((0, 0, 1)), V((0, 1, 0)), V((0, 0, -1))
swell = []
def bump(c, r, amount, way=None, mirror=True):
    swell.append((V(c), V(r), amount, way))
    if mirror and abs(c[0]) > 1e-4:
        swell.append((V((-c[0], c[1], c[2])), V(r), amount, V((-way.x, way.y, way.z)) if way is not None else None))
# an old wiry build: bony shoulders, a sunken belly, knobbed elbows and knees
bump((0.14, 1.97, -0.04), (0.08, 0.05, 0.08), 0.025, UP)
bump((0.0, 1.45, 0.14), (0.14, 0.12, 0.08), -0.02, FRONT)
el = J["RightForeArm"]
bump(tuple(el + V((0, 0, -0.04))), (0.04, 0.04, 0.04), 0.015)
kn = J["Rightmidleg"]
bump(tuple(kn + V((0, 0, 0.05))), (0.05, 0.05, 0.04), 0.015, FRONT)
for i, v in enumerate(body.vertices):
    p = v.co.copy()
    move = V((0, 0, 0))
    for c, r, amount, way in swell:
        d = V(((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z)).length_squared
        if d < 9.0:
            move += (way if way is not None else normals[i]) * amount * math.exp(-d)
    v.co = p + move
# the face: hard planes (models/_face.py; Fable's sixth review: soft bumps on a blob made no face): a gaunt old
# captain's, a heavy brow over deep sockets, a strong long nose, high cheekbones over hollow cheeks, a thin mouth
from _face import shape_face, split_faces, lock, brows, lids, full_beard, moustache
FACE_H = 0.30
EYE_Y = 2.285
for v in body.vertices:  # (the brow no broader than the cheeks: over them it stood out like a cap)
    if v.co.y > EYE_Y and v.co.z > -0.03:
        v.co.x *= 1.0 - 0.14 * smooth01((v.co.y - EYE_Y) / 0.06)
EYE_C = V((0.0, EYE_Y, max(v.co.z for v in body.vertices if abs(v.co.x) < 0.02 and abs(v.co.y - EYE_Y) < 0.025)))
# (2026-12-22, the user: his was the one bad face left: a flat strip for a nose, a black gap for a mouth. Modelled apart, as
# Kólga's maiden's: a gaunt old captain's, an eagle's nose, a heavy brow over deep eyes, cheekbones over hollows, folds from
# his nose, a chin the beard grows from. All in shares of his head's height)
def _bell(a, b):
    return math.exp(-(a * a + b * b))
def his_face(p):
    d = (p - EYE_C) / FACE_H
    u, v, w = d.x, d.y, d.z
    if w < -0.42 or v > 0.32 or v < -0.62:
        return
    m = abs(u)
    ahead = smooth01((w + 0.30) / 0.22)
    f = 0.058 * _bell((m - 0.115) / 0.115, (v - 0.058 - 0.22 * (m - 0.10)) / 0.034)     # his brow, low by the nose
    f -= 0.078 * _bell((m - 0.137) / 0.075, (v + 0.004) / 0.043)                        # the sockets
    f += 0.016 * _bell((m - 0.135) / 0.055, (v + 0.060) / 0.014)                        # bags under them
    f -= 0.012 * _bell(u / 0.030, (v - 0.075) / 0.030)                                  # the crease between his brows
    for fv in (0.150, 0.195):
        f -= 0.006 * _bell(u / 0.15, (v - fv + 0.10 * m) / 0.008)
    if -0.262 < v < 0.085:                                                               # his nose: high from the root, humped, its tip down
        q = max(0.0, min(1.0, (0.060 - v) / 0.290))
        wide = 0.036 + 0.024 * q ** 1.6
        high = 0.040 + 0.092 * q + 0.026 * math.sin(math.pi * min(1.0, q * 1.35))
        under = smooth01((v + 0.260) / 0.030)
        f += high * under * smooth01((0.085 - v) / 0.035) * max(0.0, 1.0 - (m / wide) ** 1.7)
    f += 0.036 * _bell((m - 0.054) / 0.019, (v + 0.212) / 0.020)                       # its wings
    k_ = max(0.0, min(1.0, (-v - 0.20) / 0.16))
    f -= 0.017 * _bell((m - 0.085 - 0.055 * k_) / 0.016, max(0.0, abs(v + 0.285) - 0.075) / 0.03)  # the folds beside his mouth
    f += 0.020 * _bell(u / 0.12, (v + 0.315) / 0.07)
    f += 0.012 * _bell(u / 0.075, (v + 0.302) / 0.013) + 0.020 * _bell(u / 0.062, (v + 0.352) / 0.016)
    f -= 0.018 * _bell(u / 0.090, (v + 0.328 + 0.22 * m * m) / 0.0105)                  # a set mouth, its corners down
    f += 0.058 * _bell(u / 0.095, (v + 0.440) / 0.055)                                  # his chin
    f += 0.044 * _bell((m - 0.215) / 0.062, (v + 0.080 - 0.2 * (m - 0.2)) / 0.038)     # cheekbones
    f -= 0.058 * _bell((m - 0.190) / 0.058, (v + 0.215) / 0.080)                        # the hollows under them
    p.z += f * FACE_H * ahead
for v in body.vertices:
    if v.co.y > 2.0:
        his_face(v.co)
body.update()
# the feet: soles flat on the ground (he walks on the balls of his feet)
for v in body.vertices:
    p = v.co
    if abs(p.x) > 0.06 and p.y < 0.035:
        p.y = 0.035 + (p.y - 0.035) * 0.15
MAT = {
    "Skin": material("IoV_OrmrSkinAsh", (0.50, 0.47, 0.44), 0.85),          # ashen, weathered
    "Face": material("IoV_OrmrFaceAsh", (0.50, 0.47, 0.44), 0.85),          # (his face its own part: its own picture density)
    "Cursed": material("IoV_OrmrCursedBlack", (0.17, 0.15, 0.19), 0.8),     # his left arm and hand, the curse's
    "Coat": material("IoV_OrmrCoatWool", (0.25, 0.25, 0.26), 0.95),          # dark grey, sea-soaked (brown, the sun made it khaki)
    "Trousers": material("IoV_OrmrTrousersWool", (0.20, 0.20, 0.20), 0.95),
    "Wraps": material("IoV_OrmrWrapsLeather", (0.36, 0.31, 0.26), 0.9),
    "Hood": material("IoV_OrmrHoodWool", (0.23, 0.23, 0.24), 0.95),
    "Lining": material("IoV_OrmrHoodLining", (0.12, 0.11, 0.11), 1.0),      # (the hood's rim closed to his head: no gap)
    "Ruff": material("IoV_OrmrRuffWet", (0.30, 0.29, 0.28), 1.0),           # wet dark wolf, behind his neck and on his right shoulder
    "BeardLight": material("IoV_OrmrBeardLightGrey", (0.56, 0.55, 0.52), 1.0),
    "Beard": material("IoV_OrmrBeardGrey", (0.45, 0.44, 0.42), 1.0),  # (a step darker: a white streak down his chest in the game, Fable's seventh review)
    "Belt": material("IoV_OrmrBeltLeather", (0.31, 0.26, 0.21), 0.85),
    "Iron": material("IoV_OrmrIronDull", (0.36, 0.37, 0.38), 0.65, 0.4),
    "Wood": material("IoV_OrmrTokensWood", (0.46, 0.39, 0.31), 0.9),
    "Rope": material("IoV_OrmrRopeHemp", (0.38, 0.34, 0.28), 0.95),  # (darker: the lightest, warmest thing on his front, it outshone the shard)
    "Claws": material("IoV_OrmrClawsHorn", (0.14, 0.13, 0.12), 0.6),
    "Eyes": material("IoV_OrmrEyeGrey", (0.52, 0.52, 0.50), 0.4),           # his right eye, still a man's
    "EyeCursed": material("IoV_OrmrEyeViolet", (0.36, 0.24, 0.55), 0.3, 0.0, (0.38, 0.22, 0.75)),  # his left, the curse's
    "Shard": material("IoV_OrmrShardViolet", (0.34, 0.22, 0.50), 0.3, 0.0, (0.38, 0.22, 0.75)),  # (the light's source)
}
ZONES = ["Skin", "Cursed", "Coat", "Trousers", "Wraps", "Face"]
for z in ZONES:
    body.materials.append(MAT[z])
# ---- weights: the cultist's bones as segments (bone heat), each side its own ----
arm_data = bpy.data.armatures.new("Rig")
arm = bpy.data.objects.new("Rig", arm_data)
scene().collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
SEG = {"Hips": (V((0, 1.05, -0.01)), J["Spine"]), "Spine": (J["Spine"], J["Spine1"]), "Spine1": (J["Spine1"], J["Spine2"]), "Spine2": (J["Spine2"], J["Neck"]),
       "Neck": (J["Neck"], J["Head"]), "Head": (J["Head"], V((0, 2.42, 0.0)))}
for s in ("Left", "Right"):
    SEG[s + "Shoulder"] = (J[s + "Shoulder"], J[s + "Arm"])
    SEG[s + "Arm"] = (J[s + "Arm"], J[s + "ForeArm"])
    SEG[s + "ForeArm"] = (J[s + "ForeArm"], J[s + "Hand"])
    SEG[s + "Hand"] = (J[s + "Hand"], J[s + "HandMiddle1"])
    SEG[s + "UpLeg"] = (J[s + "UpLeg"], J[s + "midleg"])
    SEG[s + "midleg"] = (J[s + "midleg"], J[s + "LowLeg"])
    SEG[s + "LowLeg"] = (J[s + "LowLeg"], J[s + "Foot"])
    SEG[s + "Foot"] = (J[s + "Foot"], J[s + "ToeBase"])
    SEG[s + "ToeBase"] = (J[s + "ToeBase"], J[s + "ToeBase"] + V((0, 0, 0.1)))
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
        if v.co.x < -0.04 and name.startswith("Right") or v.co.x > 0.04 and name.startswith("Left"):
            continue
        if g.weight > 0 and name in idx:
            sums[idx[name]] = g.weight
    # (inboard of the shoulder joint, his back's and his shoulder's top skin his shoulder's, not his arm's: Grímr's
    # swung out behind his neck as his arm moved, 2026-12-13)
    sd = "Left" if v.co.x < 0 else "Right"
    jx = abs(J[sd + "Arm"].x)
    keep = smooth01((abs(v.co.x) - (jx - 0.12)) / 0.12)
    moved = 0.0
    for b in list(sums):
        if rig.bones[b] in (sd + "Arm", sd + "ForeArm", sd + "Hand"):
            moved += sums[b] * (1 - keep)
            sums[b] *= keep
    if moved > 0:
        sums[idx[sd + "Shoulder"]] = sums.get(idx[sd + "Shoulder"], 0.0) + moved
    weights.append(norm4(sums or {idx["Spine"]: 1.0}))

# ---- zones ----
def zone(poly):
    c = sum((body.vertices[v].co for v in poly.vertices), V((0, 0, 0))) / len(poly.vertices)
    sums = {}
    for v in poly.vertices:
        for b, x in weights[v]:
            sums[b] = sums.get(b, 0.0) + x
    name = rig.bones[max(sums, key=sums.get)]
    if name in ("Head", "Jaw") and c.z > 0.03 and 2.12 < c.y < 2.37 and abs(c.x) < 0.11:
        return "Face"
    if name in ("Head", "Neck", "Jaw"):
        return "Skin"
    if name.endswith("Hand"):
        return "Cursed" if c.x < 0 else "Skin"
    if name.endswith("ForeArm"):
        if c.x < 0:
            return "Cursed"  # (his left sleeve torn off at the elbow, the arm black: the curse read from afar, Fable's sixth review)
        wr = J[("Left" if c.x < 0 else "Right") + "Hand"]
        return "Coat" if c.y > wr.y + 0.1 else ("Cursed" if c.x < 0 else "Skin")
    if name.endswith("ToeBase") or name.endswith("Foot"):
        return "Wraps"  # (rag-wound feet, only the claws out)
    if name.endswith("LowLeg"):
        return "Wraps"
    if name.endswith("midleg"):
        return "Skin" if c.y < 0.6 else "Trousers"
    if name.endswith("UpLeg"):
        return "Trousers"
    if name == "Hips":
        return "Trousers" if c.y < 1.12 else "Coat"
    # his chest bare in a narrow V between the coat's fronts, down to his belt
    if c.z > 0.04 and c.y > 1.3 and abs(c.x) < 0.03 + 0.08 * smooth01((c.y - 1.3) / 0.6):
        return "Skin"
    return "Coat"
for p in body.polygons:
    p.material_index = ZONES.index(zone(p))

# ---- measuring our own body ----
body.calc_loop_triangles()
tris = [tuple(lt.vertices) for lt in body.loop_triangles]
verts = [v.co.copy() for v in body.vertices]
tree = BVHTree.FromPolygons([tuple(p) for p in verts], tris)
def dominant(vi):
    return rig.bones[max(weights[vi], key=lambda bw: bw[1])[0]]
TORSO = {"Hips", "Spine", "Spine1", "Spine2", "Neck"}
def tree_of_bones(names):
    keep = [tr for tr in tris if all(dominant(i) in names for i in tr)]
    return BVHTree.FromPolygons([tuple(p) for p in verts], keep)
torso_tree = tree_of_bones(TORSO)
hips_tree = tree_of_bones(TORSO | {"LeftUpLeg", "RightUpLeg"})
head_tree = tree_of_bones({"Head", "Neck"})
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
def lean(d, bone, k):
    return mix(d, {idx[bone]: 1.0}, k)
def only(name):
    return {idx[name]: 1.0}
def outer(y, a, cz=0.0, far=2.0, t=None, miss=0.08):
    d = V((math.sin(a), 0.0, math.cos(a)))  # (0: his face's way, +z)
    hit = (t or tree).ray_cast(V((0.0, y, cz)) + d * far, -d, far)
    return far - hit[3] if hit[0] is not None else miss
def around(y, a, r, cz=0.0):
    return V((math.sin(a) * r, y, cz + math.cos(a) * r))
def smooth_ring(rs, closed=True, passes=2):
    for _ in range(passes):
        n = len(rs)
        if closed:
            rs = [max(rs[i], (rs[(i - 1) % n] + 2 * rs[i] + rs[(i + 1) % n]) / 4) for i in range(n)]
        else:
            rs = [rs[0]] + [max(rs[i], (rs[i - 1] + 2 * rs[i] + rs[i + 1]) / 4) for i in range(1, n - 1)] + [rs[-1]]
    return rs
def median_ring(rs, k=2):
    n = len(rs)
    return [sorted(rs[(i + d) % n] for d in range(-k, k + 1))[k] for i in range(n)]
part_w = {}
def thicken(bm, thick):
    # a back face for each, thick in along each point's own normal, its open edges closed: Blender's solidify shot
    # spikes out of folds (Grímr's plate, Ormr's beard and hood, 2026-12-13)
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
    if thick:
        print("IoV", name, "islands turned outwards:", outwards(bm))
    o = link(name, bm, MAT[mat])
    part_w[name] = [norm4(weigh(v.co.copy())) for v in o.data.vertices]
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
def ring_on(tree_, c, ax, n, off, miss, cap=0.25):
    # a ring about the axis ax through c, each point at the surface of tree_ (no further than cap) and off out
    u = ax.cross(V((0, 0, 1)) if abs(ax.z) < 0.9 else V((1, 0, 0))).normalized()
    w = ax.cross(u)
    ring = []
    for i in range(n):
        d = u * math.cos(math.tau * i / n) + w * math.sin(math.tau * i / n)
        hit = tree_.ray_cast(c + d * 0.5, -d, 0.5)
        r = min(0.5 - hit[3], cap) if hit[0] is not None else miss
        ring.append(c + d * (r + off))
    return ring

# ---- the eyes: deep under the brow; the right one a man's, grey; the left one the curse's, violet and lit ----
EYE_X = 0.040  # (at 0.05 his eyes were round the sides of his narrow head)
eyes_l, eyes_r, eyelids = [], [], []
def surf_z(x, y):
    hit = tree.ray_cast(V((x, y, 1.5)), V((0, 0, -1)), 2.0)
    return hit[0].z if hit[0] is not None else 0.1
def clear(p, gap):
    near, normal, index, dist = tree.find_nearest(p)
    if near is None:
        return p
    h = (p - near).dot(normal)
    return p + normal * (gap - h) if h < gap else p
for s in (-1, 1):
    hit = tree.ray_cast(V((s * EYE_X, EYE_Y, 1.5)), V((0, 0, -1)), 2.0)
    zf = hit[0].z if hit[0] is not None else 0.1
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=2, radius=0.0175)
    bmesh.ops.scale(e, vec=(1.0, 0.65, 0.55), verts=e.verts)
    bmesh.ops.translate(e, vec=(s * EYE_X, EYE_Y, zf - 0.002), verts=e.verts)
    eyelids.append(lids(V((s * EYE_X, EYE_Y, zf - 0.002)), (0.0175, 0.0122, 0.0106), -s * 0.12, 1, upper=0.22, lower=-0.50, grow=1.2))  # (an old man's, drooping outwards)
    (eyes_l if s < 0 else eyes_r).append(e)
EYE_Z = zf
part("Eyes", "Eyes", merge(eyes_r), lambda p: only("Head"))
part("Lids", "Face", merge(eyelids), lambda p: only("Head"))
part("EyeCursed", "EyeCursed", merge(eyes_l), lambda p: only("Head"))

# ---- the beard: long, thin, matted, in three layers of tapering locks from his hollow cheeks to a ragged point, a
# drooping moustache, bushy brows (models/_face.py; made again 2026-12-22, the user: its locks were sausages standing off
# his cheeks) ----
b_dark, b_light = full_beard(lambda y, a: around(y, a, outer(y, a)), clear, 1, angle=1.10, mouth_y=2.172, side_y=2.228, mouth_half=0.24,
                             chin_y=2.140, length=0.29, rnd=rnd, width=0.0118, tight=0.42, forward=0.020,
                             layers=((21, 0.80, 1.0, 0.002, 1.40), (22, 0.45, 0.80, 0.005, 1.25), (23, 0.0, 0.52, 0.007, 1.05)))
b_dark += moustache(lambda y, a: around(y, a, outer(y, a)), clear, 2.2035, (0.03, 0.62), 0.062, 0.0098, rnd, strands=5)
b_light += brows(surf_z, 1, EYE_X, EYE_Y, 0.027, 0.0170, 0.006, 0.0088, rnd, n=0)
part("Beard", "Beard", merge(b_dark), lambda p: only("Head"))
part("BeardLight", "BeardLight", merge(b_light), lambda p: only("Head"))# ---- the chain and the shard: the third fragment, a dark crystal, dimly violet, on his chest ----
chest_y = 1.47  # (below the beard's end and under the rope: at 1.56 the rope crossed it, the user saw it badly)
cz_ = outer(chest_y, 0.0, t=torso_tree)
shard_at = V((0.025, chest_y, cz_ + 0.03))  # (close on his chest: it stood off it, seen from the side)
sb = bmesh.new()
# (bigger, a long six-sided crystal, its iron binding about it: the user asked for more of it)
SK = 1.5  # (half as big again: the light's source, seen from afar, Fable)
sh_v = [sb.verts.new(shard_at + V((0, 0.085, 0)) * 1.0 + V((0, 0.085, 0)) * (SK - 1)), sb.verts.new(shard_at + V((0, -0.095 * SK, 0.006)))]
ring_v = [sb.verts.new(shard_at + V((0.034 * SK * math.cos(math.tau * i / 6), 0.01, 0.017 * SK * math.sin(math.tau * i / 6)))) for i in range(6)]
for i in range(6):
    j = (i + 1) % 6
    sb.faces.new((sh_v[0], ring_v[i], ring_v[j]))
    sb.faces.new((sh_v[1], ring_v[j], ring_v[i]))
bmesh.ops.recalc_face_normals(sb, faces=sb.faces)
shard_w = lean(body_w(V((0.0, chest_y, cz_))), "Spine2", 0.4)
part("Shard", "Shard", sb, lambda p: shard_w)
links = []
for s in (-1, 1):
    path = []
    for k in range(9):
        t = k / 8.0
        a = s * (1.2 - 1.15 * t)
        y = 2.02 - (2.02 - (chest_y + 0.065)) * smooth01(t * 1.2)
        path.append(around(y, a, outer(y, a, t=torso_tree, miss=0.1) + 0.02))
    path[-1] = shard_at + V((0, 0.085 * SK + 0.005, 0))
    links.append(tube([tuple(p) for p in path], 0.008, sides=4))
for yb, rb in ((0.06 * SK, 0.024 * SK), (0.0, 0.037 * SK), (-0.055 * SK, 0.026 * SK)):
    links.append(tube([tuple(shard_at + V((rb * math.cos(math.tau * i / 8), yb + 0.01 * (1 if i % 2 else 0), (rb * 0.55 + 0.004) * math.sin(math.tau * i / 8)))) for i in range(8)], 0.0045, sides=4, closed=True))
part("Chain", "Iron", merge(links), lambda p: lean(body_w(p), "Spine2", 0.5))
GLOW_AT = shard_at

# ---- a ruff of wet dark fur in tufts, standing up and out behind his neck and over his right shoulder only; his
# left (cursed) shoulder bare (Fable's sixth review: the three capes were one design; his is narrow and one-sided) ----
dressed = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder", "LeftArm", "RightArm"})
tufts = []
tuft_at = []
for row, (y, ln) in enumerate(((1.975, 0.15), (1.93, 0.13), (1.88, 0.10))):  # (lying out over his shoulders: standing up, they came out through his hood as he bent his head)
    count = 15 - 3 * row
    for k in range(count):
        a = 0.35 + (math.pi + 0.75 - 0.35) * (k + 0.5 * (row % 2)) / count  # (from his right front, round behind, to behind his left ear)
        if row > 0 and a > math.pi + 0.3:
            continue  # (the lower rows only over his right shoulder and back)
        base = around(y, a, min(outer(y, a, -0.05, t=dressed, miss=0.14), 0.4) + (0.045 if row == 0 else 0.0) - 0.01, -0.05)
        out_ = V((math.sin(a), 0.0, math.cos(a)))
        d = (out_ * 0.85 + V((0, (-0.12 if row == 0 else 0.12) + 0.14 * rnd.random(), 0)) + V((rnd.uniform(-0.2, 0.2), 0, rnd.uniform(-0.2, 0.2)))).normalized()
        L = ln * rnd.uniform(0.6, 0.9)  # (short and broad, wet fur: long and thin they were spikes)
        tb = bmesh.new()
        side_ = out_.cross(V((0, 1, 0))).normalized()
        up_ = d.cross(side_).normalized()
        r0 = 0.055 + 0.015 * rnd.random()
        ring = [tb.verts.new(base + side_ * r0 * math.cos(math.tau * i / 4 + 0.3) + up_ * r0 * 0.6 * math.sin(math.tau * i / 4 + 0.3)) for i in range(4)]
        tipv = tb.verts.new(base + d * L)
        for i in range(4):
            tb.faces.new((ring[i], ring[(i + 1) % 4], tipv))
        tb.faces.new(list(reversed(ring)))
        bmesh.ops.recalc_face_normals(tb, faces=tb.faces)
        tufts.append(tb)
part("Ruff", "Ruff", merge(tufts), lambda p: lean(body_w(p), "Spine2", 0.7))
# ---- the hood: deep, pulled low, open about his face, its point behind; its hem on the collar ----
HN = 24
hood_rows = []
HC = V((0.0, 2.27, -0.035))
# (round about his head, room behind it; open about his face and down over his beard; its crown closed round, its
# point hanging behind; its rim on his cheeks and a brow over his eyes: off his head all round, it showed a gap and a
# flat lid, Fable's sixth review and the user)
HOOD = ((2.0, 0.75), (2.05, 0.7), (2.1, 0.66), (2.15, 0.62), (2.22, 0.6), (2.29, 0.58), (2.35, 0.5), (2.41, 0.0), (2.46, 0.0), (2.49, 0.0), (2.505, 0.0))
rims = []
hood_r = []  # (each row's radii: the lining is kept inside them)
for k, (y, op) in enumerate(HOOD):
    row = []
    radii = []
    for i in range(HN + 1):
        a = op + (math.tau - 2 * op) * i / HN
        e = max(0.0, 1.0 - ((y - HC.y) / 0.245) ** 2) ** 0.5
        rx, rz = 0.165 * e, 0.185 * e
        back = 0.5 - 0.5 * math.cos(a)  # (0 before, 1 behind)
        r = ((math.sin(a) * rx) ** 2 + (math.cos(a) * (rz + 0.03 * back)) ** 2) ** 0.5
        head_r = outer(y, a, HC.z, t=head_tree, miss=0.0) - HC.z * math.cos(a)
        r = max(r, head_r + 0.03)
        edge = min(i, HN - i)
        near_ = (1.0, 0.92, 0.74, 0.5, 0.26, 0.1)[edge] if edge < 6 else 0.0
        near_ *= smooth01((y - 2.03) / 0.06) * smooth01((2.35 - y) / 0.12)  # (drawn in little by little: all at once, two rows of it folded into black tears by his face)
        if op > 0 and near_ > 0 and head_r > 0.02:
            r += (head_r + (0.024 if edge == 0 else 0.032) - r) * near_  # (its rim on his cheek; 8 mm off, its thickness went into his face, the user saw)
        if op > 0 and y >= 2.28:
            r += 0.05 * max(0.0, math.cos(a)) ** 2  # (a brow, over his eyes: a shadow there, not a gap)
        if y < 2.1:
            r = max(r, outer(y, a, -0.05, t=torso_tree, miss=0.1) + 0.05 + 0.3 * (2.1 - y))
        row.append(around(y, a, r, HC.z))
        radii.append(r)
        if op > 0 and edge == 0:
            in_a = a + (0.5 if i == 0 else -0.5)
            rims.append((k, i, around(y, a + (0.03 if i == 0 else -0.03), r - 0.010, HC.z), (y, in_a, outer(y, in_a, HC.z, t=head_tree, miss=0.0) + 0.003) if y < 2.40 else None))
    hood_rows.append(row)
    hood_r.append(radii)
# (the lining's back edge stays under the cloth, 15 mm thick: where his ear stood out it came through as black triangles,
# seen in the game 2026-12-22)
def under_hood(k, back_):
    if back_ is None:
        return None
    y, a, r = back_
    op = HOOD[k][1]
    f = (a - op) / (math.tau - 2 * op) * HN if a >= op else (a + math.tau - op) / (math.tau - 2 * op) * HN
    i = max(0, min(HN - 1, int(f)))
    around_it = [hood_r[kk][ii] for kk in (max(0, k - 1), k, min(len(HOOD) - 1, k + 1)) for ii in (i, i + 1)]
    return around(y, a, min(r, min(around_it) - 0.020), HC.z)
rims = [(k, i, p, under_hood(k, b_)) for (k, i, p, b_) in rims]
bm = grid(hood_rows, closed=False)
tip = bm.verts.new((0.0, 2.512, HC.z))
bm.verts.ensure_lookup_table()
last = list(bm.verts)[-(HN + 2):-1]
for a_, b_ in zip(last, last[1:]):
    bm.faces.new((a_, b_, tip))
def hood_w(p):
    k = smooth01((p.y - 1.99) / 0.06)  # (on his head from his jaw up: three quarters on his back at the cheeks, it stayed as his head nodded walking and his face went into the rim, the user saw)
    # (its foot his chest's and neck's, never his arms': as they moved, it was drawn out in spikes, 2026-12-22)
    return mix({idx["Spine2"]: 0.7, idx["Neck"]: 0.3}, only("Head"), k)
part("Hood", "Hood", bm, hood_w, thick=0.015)
# the point: a full soft end of cloth, out of the back of the crown and drooping (made of the crown's own rows it was a thin
# hollow fin standing off his head, seen in the game 2026-12-22)
PT = ((2.425, -0.150, 0.078), (2.425, -0.205, 0.062), (2.405, -0.250, 0.045), (2.362, -0.280, 0.031), (2.312, -0.290, 0.019), (2.270, -0.286, 0.006))
pr = []
for k, (y, z, r) in enumerate(PT):
    y0, z0, _ = PT[max(0, k - 1)]
    y1, z1, _ = PT[min(len(PT) - 1, k + 1)]
    d = V((0.0, y1 - y0, z1 - z0)).normalized()
    u = V((1.0, 0.0, 0.0))
    w = d.cross(u)
    pr.append([V((0.0, y, z)) + (u * math.cos(math.tau * i / 8) + w * math.sin(math.tau * i / 8) * 0.85) * r for i in range(8)])
ptb = grid(pr)
ptb.verts.ensure_lookup_table()
ptb.faces.new(list(ptb.verts)[-8:])
part("HoodPoint", "Hood", ptb, lambda p: only("Head"))
# the lining: from the rim back to his head, near black, so nothing behind the rim is ever open
lin = bmesh.new()
for side_i in (0, HN):
    # (from the hood's second row up, and all of it his head's: its inner edge took his shoulder's and arm's weights where
    # those were nearest, and in his blows it was drawn out across his face, the user, 2026-12-22)
    col = [p for (k, i, p, back_) in rims if i == side_i and k > 0]
    inner = []
    for p, back_ in [(p, b_) for (k, i, p, b_) in rims if i == side_i and k > 0]:  # (to his head well behind the rim: to the nearest of it, his temples were behind the lining and his brow stood over his face like a mushroom)
        near, nrm, _i, _d = head_tree.find_nearest(p)
        inner.append(back_ if back_ is not None and 2.12 < p.y else near + nrm * 0.003 if near is not None else p)
    for k in range(len(col) - 1):
        vs = [lin.verts.new(col[k]), lin.verts.new(col[k + 1]), lin.verts.new(inner[k + 1]), lin.verts.new(inner[k])]
        lin.faces.new(vs)
bmesh.ops.recalc_face_normals(lin, faces=lin.faces)
part("Lining", "Lining", lin, lambda p: only("Head"), thick=0.004)

# ---- the rope: an old ship's rope over his right shoulder and across him to his left hip, three turns ----
ropes = []
for k in range(3):
    path = []
    for i in range(40):
        a = math.tau * i / 40
        y = 1.68 + 0.26 * math.sin(a) + 0.028 * k  # (high on his right (+x), low at his left; over the shard, not across it)
        r = outer(y, a, -0.03, t=torso_tree, miss=0.12)
        path.append(around(y, a, min(r, 0.3) + 0.07 + 0.02 * k + 0.08 * max(0.0, math.sin(a)) * smooth01((y - 1.75) / 0.15), -0.03))  # (over the ruff on his right shoulder)
    ropes.append(tube([tuple(p) for p in path], 0.024, sides=6, closed=True))  # (a real rope: thin, it read as a strap)
part("Rope", "Rope", merge(ropes), lambda p: lean(body_w(p), "Spine2", 0.6))

# ---- the belt: thick leather, a square buckle; his dead crew's arm-rings and tokens on cords ----
BN = 36
belt_lo, belt_hi = 1.17, 1.25
def belt_ring(y, off):
    rs = smooth_ring([outer(y, math.tau * i / BN, t=hips_tree, miss=0.15) for i in range(BN)])
    return [around(y, math.tau * i / BN, rs[i] + off) for i in range(BN)]
bm = grid([belt_ring(belt_lo, 0.025), belt_ring(belt_hi, 0.025)])
part("Belt", "Belt", bm, lambda p: lean(body_w(p), "Hips", 0.6), thick=0.02)
front = around((belt_lo + belt_hi) / 2, 0.0, outer((belt_lo + belt_hi) / 2, 0.0, t=hips_tree) + 0.05)
buckle = box(tuple(front), (0.09, 0.08, 0.02))
part("Buckle", "Iron", buckle, lambda p: only("Hips"))
keeps, woods, cords = [], [], []
for k, a in enumerate((-1.05, -0.6, -0.3, 0.35, 0.7, 1.1, 1.5)):
    knot = around(belt_lo, a, outer(belt_lo, a, t=hips_tree, miss=0.15) + 0.04)
    hang = knot + V((math.sin(a) * 0.02, -0.08 - 0.03 * (k % 2), math.cos(a) * 0.02))
    cords.append(tube([tuple(knot), tuple(hang)], 0.006, sides=4))
    if k % 2 == 0:
        # an arm-ring: an iron ring, flat to his hip
        side_ = V((math.cos(a), 0.0, -math.sin(a)))
        c = hang + V((0, -0.035, 0))
        keeps.append(tube([tuple(c + side_ * 0.033 * math.cos(math.tau * i / 10) + V((0, 0.033 * math.sin(math.tau * i / 10), 0))) for i in range(10)], 0.008, sides=4, closed=True))
    else:
        # a carved token: a flat tablet of wood
        tb = box((0.0, 0.0, 0.0), (0.045, 0.07, 0.014))
        rot = Matrix.Rotation(a, 4, "Y")
        bmesh.ops.transform(tb, matrix=rot, verts=tb.verts)
        bmesh.ops.translate(tb, vec=hang + V((0, -0.04, 0)), verts=tb.verts)
        woods.append(tb)
hang_w = lambda p: lean(body_w(p), "Hips", 0.6)
part("Rings", "Iron", merge(keeps), hang_w)
part("Tokens", "Wood", merge(woods), hang_w)
part("Cords", "Rope", merge(cords), hang_w)

# ---- the coat's skirts: long, torn into strips below the belt, open before him ----
strips = []
NS = 14
for k in range(NS):
    a0 = math.pi * 0.27 + (math.tau - math.pi * 0.54) * (k + 0.5 + rnd.uniform(-0.2, 0.2)) / NS  # (round from his right front, behind him, to his left front)
    half = (math.tau - math.pi * 0.54) / NS * 0.62 * rnd.uniform(0.6, 1.5)  # (uneven: even strips read as a kilt, Fable)
    colsA = [a0 - half + 2 * half * c / 3 for c in range(4)]
    top_r = [outer(belt_lo, a, t=hips_tree, miss=0.15) for a in colsA]
    behind = smooth01((abs(((a0 + math.pi) % math.tau) - math.pi) - 0.0) / 1.0)  # (0 before him, 1 at his sides and back)
    end = 0.42 + 0.2 * (1 - behind) + rnd.uniform(-0.12, 0.12)
    rows = []
    for r in range(6):
        t = r / 5.0
        y = belt_lo - (belt_lo - end) * t
        row = []
        for c, a in enumerate(colsA):
            yy = y - (0.05 if (r == 5 and (c + k) % 2) else 0.0)
            rr = max(outer(yy, a, t=hips_tree, miss=0.0), top_r[c]) + 0.03 + 0.10 * t
            row.append(around(yy, a, rr))
        rows.append(row)
    strips.append(grid(rows, closed=False))
def skirt_w(p):
    a = math.atan2(p.x, p.z)
    t = smooth01((belt_lo - p.y) / 0.7)
    top = body_w(around(belt_lo, a, outer(belt_lo, a, t=hips_tree, miss=0.15)))
    sd = "Left" if p.x < 0 else "Right"
    # (down the strips, towards the thigh on its side: they swing with his legs, never through them)
    return lean(mix(top, only(sd + "UpLeg"), 0.5 * t * smooth01((abs(p.x) - 0.02) / 0.08)), "Hips", 0.15)
part("Skirt", "Coat", merge(strips), skirt_w, thick=0.015)

# ---- the coat's cuffs: wide, turned back, at his wrists ----
cuffs = []
for sd in ("Right",):  # (his left sleeve is torn off at the elbow: no cuff)
    a, b = J[sd + "ForeArm"], J[sd + "Hand"]
    ax = (b - a).normalized()
    fore = tree_of_bones({sd + "ForeArm"})
    cuffs.append(grid([ring_on(fore, a.lerp(b, t_), ax, 12, off, 0.07) for t_, off in ((0.62, 0.02), (0.74, 0.035), (0.84, 0.05))]))
part("Cuffs", "Coat", merge(cuffs), lambda p: only(("Left" if p.x < 0 else "Right") + "ForeArm"), thick=0.015)

# ---- the fingers, long and bony, on the cultist's own finger bones, each ending in a claw ----
fing, claws_l, claws_r = [], [], []
for sd in ("Left", "Right"):
    for f, r in (("Thumb", 0.02), ("Index", 0.018), ("Middle", 0.019), ("Ring", 0.018), ("Pinky", 0.016)):
        ch = [J[sd + "Hand" + f + str(k)] for k in (1, 2, 3)]
        tipp = ch[2] + (ch[2] - ch[1]).normalized() * 0.045
        start = J[sd + "Hand"].lerp(ch[0], 0.3)  # (from inside his palm: from its edge, a gap showed at his wrists)
        fing.append((sd, tube([tuple(start), tuple(ch[0]), tuple(ch[1]), tuple(ch[2]), tuple(tipp)], r, sides=6),
                     [sd + "Hand", sd + "Hand" + f + "1", sd + "Hand" + f + "2", sd + "Hand" + f + "3"], [start, ch[0], ch[1], ch[2], tipp]))
        d = (ch[2] - ch[1]).normalized()
        cl = 1.3 if sd == "Left" else 1.0  # (the cursed hand's claws longer)
        claw = tube([tuple(tipp - d * 0.01), tuple(tipp + d * 0.035 * cl), tuple(tipp + d * 0.06 * cl + V((0, -0.01, 0)))], r * 0.75, sides=4)
        # (to a point)
        claw.verts.ensure_lookup_table()
        tipmost = max(claw.verts, key=lambda v_: (v_.co - tipp).dot(d))
        for v_ in claw.verts:
            k_ = (v_.co - tipp).dot(d) / 0.06
            if k_ > 0.6:
                cen = tipp + d * (v_.co - tipp).dot(d)
                v_.co = cen + (v_.co - cen) * max(0.1, 1.0 - k_)
        (claws_l if sd == "Left" else claws_r).append((claw, sd + "Hand" + f + "3", tipp + d * 0.03))
def finger_w(p):
    best = None
    for sd, bm_, names, joints in fing:
        for k in range(len(joints) - 1):
            a, b = joints[k], joints[k + 1]
            t = max(0.0, min(1.0, (p - a).dot(b - a) / max((b - a).length_squared, 1e-9)))
            dd = (a.lerp(b, t) - p).length
            if best is None or dd < best[0]:
                best = (dd, names[min(k, len(names) - 1)])
    return only(best[1])
part("FingersL", "Cursed", merge([f[1] for f in fing if f[0] == "Left"]), finger_w)
part("FingersR", "Skin", merge([f[1] for f in fing if f[0] == "Right"]), finger_w)
claw_bones = claws_l + claws_r
def claw_w(p):
    best = min(claw_bones, key=lambda cb: (cb[2] - p).length)  # (by its middle: merge frees the pieces)
    return only(best[1])
part("Claws", "Claws", merge([c[0] for c in claw_bones]), claw_w)
# (no toe claws: they floated before his feet in the game, Fable)

# his face a part of its own: its own picture density (2.5 times), flat shaded (models/_face.py)
face_index = ZONES.index("Face")
face_me, face_back = split_faces(body, lambda f_: f_.material_index == face_index)
face_me.materials.append(MAT["Face"])
for p_ in face_me.polygons:
    p_.material_index = 0
face_ob = bpy.data.objects.new("Face", face_me)
scene().collection.objects.link(face_ob)
part_w["Face"] = [weights[i] for i in face_back]
parts = [o for o in scene().objects if o.type == "MESH" and o is not ob]
print("IoV parts:", ", ".join("%s %d" % (o.name, len(o.data.polygons)) for o in parts))

# ---- previews ----
preview = os.environ.get("IOV_LOOK")
def look_at(cam, eye, target):
    f = (V(target) - V(eye)).normalized()
    zc = -f
    xc = V((0, 1, 0)).cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = V(eye)
    cam.matrix_world = m
VIEWS = (("0front", (0.0, 1.4, 7.0)), ("1side", (7.0, 1.4, 0.0)), ("2back", (0.0, 1.4, -7.0)), ("3three", (5.0, 2.0, 5.0)))
def shots(prefix, views, colour="MATERIAL", scale=2.8, target=(0.0, 1.3, 0.0)):
    sc = scene()
    cd = bpy.data.cameras.new("Cam")
    cd.type = "ORTHO"
    cd.ortho_scale = scale
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = colour
    sc.display.shading.show_backface_culling = True
    sc.display.shading.show_cavity = True
    sc.render.resolution_x = 520
    sc.render.resolution_y = 720
    for nm, eye in views:
        look_at(cam, eye, target)
        sc.render.filepath = os.path.join(preview, prefix + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
if preview:
    arm.hide_render = True
    shots("ormr_", VIEWS)

# ---- painted ----
for o in [ob] + parts:
    o.parent = None
    o.modifiers.clear()
bpy.data.objects.remove(arm)
smooth_shading()
from _paint import paint
for nm_ in ("Lids",):  # (his face and beard smooth now that they have a shape: flat, the beard was planks)
    o_ = bpy.data.objects.get(nm_)
    if o_ is not None:
        for p_ in o_.data.polygons:
            p_.use_smooth = False
violet = (0.23, 0.13, 0.45)  # (dim: brighter, it bloomed pink in the game, Fable)
vein_c = (0.42, 0.30, 0.62)
marks = []
def fz(x, y):
    hit = tree.ray_cast(V((x, y, 1.5)), V((0, 0, -1)), 2.0)
    return hit[0].z if hit[0] is not None else 0.1
# the curse: one vein from the shard up the left of his chest and neck to his jaw, two short branches; a dim violet
# about the shard (Fable's sixth review: one readable vein, not a scatter)
def crack(path_, w, tree_=None, rr=0.2):
    pts3 = []
    for x, y in path_:
        a = math.atan2(x, rr)
        pts3.append(around(y, a, outer(y, a, t=tree_) + 0.04))
    marks.append(stroke([tuple(p) for p in pts3], w, vein_c, part="Skin", depth=0.06, outline=False, glow=violet, min_texels=2.0, facing=(0.0, 0.0, 1.0)))  # (on his front only: it smeared onto his sides, the user saw)
# (the skin round the veins darkened first: a pale grey border round them read as a torn shirt, Fable's seventh review)
for x_, y_, r_ in ((0.02, 1.50, 0.13), (0.0, 1.64, 0.14), (-0.03, 1.78, 0.15), (-0.06, 1.92, 0.12), (0.06, 1.95, 0.1)):
    marks.append(patch((x_, y_, fz(x_, y_)), r_, (0.31, 0.30, 0.31), 0.6, part="Skin", facing=(0.0, 0.0, 1.0)))
crack(((0.025, 1.60), (-0.02, 1.70), (-0.05, 1.82), (-0.07, 1.93)), 0.03)
crack(((-0.07, 1.93), (-0.08, 2.0), (-0.075, 2.08)), 0.024, rr=0.09)
crack(((-0.05, 1.84), (-0.11, 1.87)), 0.015)
crack(((0.0, 1.66), (0.07, 1.63)), 0.015)
marks.append(patch(tuple(shard_at), 0.07, (0.32, 0.27, 0.38), 0.45, part="Skin", glow=(0.10, 0.05, 0.2), facing=(0.0, 0.0, 1.0)))
# the face, painted at its own density: a dark socket band, lid lines, the brow's plane lit, the nose's bridge lit and
# its underside dark, cheekbones lit over hollow cheeks, a thin mouth (models/_face.py; Fable's order)
F = "Face"
for s in (-1, 1):
    marks.append(patch((s * EYE_X, EYE_Y - 0.002, fz(s * EYE_X, EYE_Y - 0.002)), 0.030, (0.28, 0.25, 0.25), 0.65, part=F))  # (dark round each eye, not a band across them: that was a mask)
    marks.append(patch((s * 0.066, EYE_Y - 0.024, fz(s * 0.066, EYE_Y - 0.024)), 0.018, (0.58, 0.55, 0.51), 0.35, part=F))
    marks.append(patch((s * 0.058, EYE_Y - 0.064, fz(s * 0.058, EYE_Y - 0.064)), 0.022, (0.36, 0.33, 0.32), 0.45, part=F))
marks.append(patch((0.0, EYE_Y + 0.032, fz(0.0, EYE_Y + 0.032)), 0.045, (0.55, 0.52, 0.49), 0.35, part=F))
marks.append(patch((0.0, EYE_Y - 0.080, fz(0.0, EYE_Y - 0.080)), 0.011, (0.30, 0.27, 0.26), 0.45, part=F))
# (the line of his mouth from its shape alone: painted, it was a black slot)
# the beard's locks: a light ridge down each, dark between
# light on the top planes (his shoulders, the hood's crown), so the dark masses part in shade
for s in (-1, 1):
    marks.append(patch((s * 0.21, 1.98, -0.05), 0.1, (0.36, 0.36, 0.37), 0.5, part="Coat"))
marks.append(patch((0.0, 2.46, -0.06), 0.1, (0.34, 0.34, 0.35), 0.5, part="Hood"))
# salt low on the coat's strips, in patches; the wraps' turns, uneven
for k in range(7):
    a = 0.9 + (math.tau - 1.8) * k / 6 + rnd.uniform(-0.15, 0.15)
    y = rnd.uniform(0.5, 0.66)
    marks.append(patch(tuple(around(y, a, 0.3)), rnd.uniform(0.06, 0.1), (0.40, 0.38, 0.35), 0.6, part="Coat"))
for lo in (0.13, 0.2, 0.3, 0.36):
    marks.append(band((0, 1, 0), lo, lo + 0.025, (0.25, 0.21, 0.17), part="Wraps"))
paint(out, "ormr", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.8, density=67.0 / 300.0, grains={"Ruff": 1.4, "Beard": 0.15, "Face": 0.5}, grain_cap=(0.06, 0.025), densities={"Face": 2.5, "Lids": 2.0})
if preview:
    shots("ormr_tex_", VIEWS, colour="TEXTURE")
    shots("ormr_texclose_", (("0front", (0.0, 2.0, 7.0)), ("1three", (4.0, 2.2, 5.0)), ("2back", (-3.0, 2.2, -6.0)), ("3side", (7.0, 2.0, 0.5))), colour="TEXTURE", scale=1.2, target=(0.0, 1.9, 0.0))
    shots("ormr_texchest_", (("0left", (-5.0, 1.65, 3.0)), ("1right", (5.0, 1.65, 3.0)), ("2front", (0.0, 1.65, 6.0))), colour="TEXTURE", scale=0.9, target=(0.0, 1.65, 0.1))
    shots("ormr_texface_", (("0front", (0.0, 2.25, 7.0)), ("1side", (5.0, 2.25, 5.0))), colour="TEXTURE", scale=0.6, target=(0.0, 2.2, 0.0))
    shots("ormr_texlow_", (("0front", (0.0, 0.8, 7.0)), ("1side", (7.0, 0.8, 0.5))), colour="TEXTURE", scale=1.6, target=(0.0, 0.8, 0.0))

def part_name(m):
    return m.name.replace("IoV_Ormr", "")
def weights_of(o, vi):
    return weights[vi] if o is ob else part_w[o.name][vi]
write_skin(out, "ormr", rig, [ob] + parts, weights_of, part_of=part_name)
for o in [ob] + parts:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "ormr", icon_from=(0.0, -1.0, 0.2), icon_roll=0.0, painted=True, size=2.5)
with open(os.path.join(out, "ormr_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where the shard is, in his body mesh's space: the mod puts his violet light there)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ (GLOW_AT + V((0, 0, 0.12)))))
