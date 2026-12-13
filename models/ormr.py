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
from _creature import Rig, norm4, write_skin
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
spine = chain(crotch, [((0.0, 1.32, -0.01), 0.19), ((0.0, 1.55, -0.02), 0.215), ((0.0, 1.76, -0.04), 0.24)])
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

# the head finer
bm = bmesh.new()
bm.from_mesh(body)
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 2.1 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=1.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bm.to_mesh(body)
bm.free()
for v in body.vertices:
    p = v.co
    torso = smooth01((p.y - 1.15) / 0.15) * smooth01((1.95 - p.y) / 0.12) * smooth01((0.3 - abs(p.x)) / 0.1)
    p.z *= 1.0 - 0.12 * torso
    chest = smooth01((p.y - 1.45) / 0.15) * smooth01((1.98 - p.y) / 0.1) * smooth01((0.32 - abs(p.x)) / 0.1)
    p.x *= 1.0 + 0.16 * chest  # (a wide old frame, its ribs under the coat)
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
# the face (+z): a heavy brow over sunken sockets, a long hooked nose, hollow cheeks, a narrow jaw (the beard after)
bump((0.0, 2.31, 0.10), (0.075, 0.022, 0.05), 0.022, FRONT, mirror=False)
bump((0.04, 2.285, 0.10), (0.026, 0.018, 0.04), -0.022, FRONT)
bump((0.0, 2.24, 0.11), (0.016, 0.045, 0.05), 0.04, FRONT, mirror=False)
bump((0.0, 2.205, 0.12), (0.014, 0.015, 0.04), -0.008, V((0, -1, 0)), mirror=False)
bump((0.06, 2.21, 0.07), (0.03, 0.035, 0.04), -0.02, V((1, 0, 0.6)))
bump((0.0, 2.15, 0.09), (0.05, 0.04, 0.05), 0.015, V((0, -0.4, 0.9)), mirror=False)
for i, v in enumerate(body.vertices):
    p = v.co.copy()
    move = V((0, 0, 0))
    for c, r, amount, way in swell:
        d = V(((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z)).length_squared
        if d < 9.0:
            move += (way if way is not None else normals[i]) * amount * math.exp(-d)
    v.co = p + move
# the feet: soles flat on the ground (he walks on the balls of his feet)
for v in body.vertices:
    p = v.co
    if abs(p.x) > 0.06 and p.y < 0.035:
        p.y = 0.035 + (p.y - 0.035) * 0.15

MAT = {
    "Skin": material("IoV_OrmrSkinAsh", (0.50, 0.47, 0.44), 0.85),          # ashen, weathered
    "Cursed": material("IoV_OrmrCursedBlack", (0.17, 0.15, 0.19), 0.8),     # his left hand, the curse's
    "Coat": material("IoV_OrmrCoatWool", (0.31, 0.28, 0.24), 0.95),          # dark grey-brown, sea-soaked
    "Trousers": material("IoV_OrmrTrousersWool", (0.26, 0.25, 0.23), 0.95),
    "Wraps": material("IoV_OrmrWrapsLeather", (0.40, 0.33, 0.25), 0.9),
    "Hood": material("IoV_OrmrHoodWool", (0.29, 0.27, 0.24), 0.95),
    "Fur": material("IoV_OrmrFurWet", (0.37, 0.35, 0.32), 1.0),             # wet dark wolf (pale, the beard was lost against it)
    "Beard": material("IoV_OrmrBeardGrey", (0.64, 0.63, 0.60), 1.0),
    "Belt": material("IoV_OrmrBeltLeather", (0.33, 0.25, 0.18), 0.85),
    "Iron": material("IoV_OrmrIronDull", (0.36, 0.37, 0.38), 0.65, 0.4),
    "Wood": material("IoV_OrmrTokensWood", (0.48, 0.38, 0.27), 0.9),
    "Rope": material("IoV_OrmrRopeHemp", (0.55, 0.47, 0.34), 0.95),
    "Claws": material("IoV_OrmrClawsHorn", (0.14, 0.13, 0.12), 0.6),
    "Eyes": material("IoV_OrmrEyesPale", (0.58, 0.58, 0.56), 0.4),
    "Shard": material("IoV_OrmrShardViolet", (0.34, 0.22, 0.50), 0.3, 0.0, (0.55, 0.30, 0.95)),  # (the only bright thing on him)
}
ZONES = ["Skin", "Cursed", "Coat", "Trousers", "Wraps"]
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
    if name in ("Head", "Neck", "Jaw"):
        return "Skin"
    if name.endswith("Hand"):
        return "Cursed" if c.x < 0 else "Skin"
    if name.endswith("ForeArm"):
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
    if c.z > 0.04 and c.y > 1.3 and abs(c.x) < 0.04 + 0.13 * smooth01((c.y - 1.3) / 0.6):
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

# ---- the eyes: small, pale, deep under the brow ----
eyes = []
for s in (-1, 1):
    hit = tree.ray_cast(V((s * 0.04, 2.275, 1.5)), V((0, 0, -1)), 2.0)
    zf = hit[0].z if hit[0] is not None else 0.1
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=1, radius=0.016)
    bmesh.ops.scale(e, vec=(1.0, 0.7, 0.6), verts=e.verts)
    bmesh.ops.translate(e, vec=(s * 0.04, 2.275, zf - 0.003), verts=e.verts)
    eyes.append(e)
EYE_Z = zf
part("Eyes", "Eyes", merge(eyes), lambda p: only("Head"))

dressed_pre = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder", "LeftArm", "RightArm"})
# ---- the beard: long, grey, matted, from his jaw down over his chest in a narrowing point ----
cols = 13
top_r = []
for c in range(cols):
    a = -1.25 + 2.5 * c / (cols - 1)
    top_r.append(outer(2.165 + 0.05 * (abs(a) / 1.25) ** 1.5, a, 0.0))
rows_ = []
for r_ in range(8):
    t_ = r_ / 7.0
    row = []
    for c in range(cols):
        a = -1.25 + 2.5 * c / (cols - 1)
        sd = abs(a) / 1.25
        top_y = 2.165 + 0.05 * sd ** 1.5  # (from under his lip and along his jaw: from his nose down it covered his face as a mask, the user asked what it was)
        bottom = 1.76 + 0.32 * sd * sd + rnd.uniform(0.0, 0.03) + (0.05 if c % 2 else 0.0)  # (longest at the middle, in matted points)
        y = top_y + (bottom - top_y) * t_
        a = a * (1 - 0.4 * t_)  # (narrowing to its end, not to a tongue: the user's concept is broad at his jaw)
        r = max(top_r[c], outer(y, a, 0.0)) + 0.012 + 0.065 * math.sin(math.pi * min(1.0, t_ * 1.4)) * (1 - 0.6 * sd)  # (full, a wedge from the side: thin, it read as a strap)
        # (the collar open before him now: pushed out over it, the beard stood off his chest, a flap from the side)
        row.append(around(y, a, r))
    rows_.append(row)
beard_parts = [grid(rows_, closed=False)]
mo = [around(2.185 - 0.04 * abs(a) ** 1.5, a, outer(2.185, a, 0.0) + 0.012) for a in (-0.7, -0.4, -0.18, 0.0, 0.18, 0.4, 0.7)]
beard_parts.append(flat_tube([tuple(p) for p in mo], [0.008, 0.016, 0.018, 0.016, 0.018, 0.016, 0.008], normal=(0, 0, 1), sides=4))
def beard_w(p):
    # (on his head; its long end on his chest too, so it lies on it as he moves)
    k = smooth01((2.05 - p.y) / 0.25) * 0.55
    return mix(only("Head"), body_w(p), k) if k > 0 else only("Head")
part("Beard", "Beard", merge(beard_parts), lambda p: only("Head"), thick=0.045)  # (on his head alone: half on his chest, it stretched forward as his head went forward, a horn from the side, the user saw)

# ---- the chain and the shard: the third fragment, a dark crystal, dimly violet, on his chest ----
chest_y = 1.6  # (below the collar's hem: at 1.74 it hid the shard)
cz_ = outer(chest_y, 0.0, t=torso_tree)
shard_at = V((0.025, chest_y, cz_ + 0.045))
sb = bmesh.new()
# (bigger, a long six-sided crystal, its iron binding about it: the user asked for more of it)
sh_v = [sb.verts.new(shard_at + V((0, 0.085, 0))), sb.verts.new(shard_at + V((0, -0.095, 0.006)))]
ring_v = [sb.verts.new(shard_at + V((0.034 * math.cos(math.tau * i / 6), 0.01, 0.017 * math.sin(math.tau * i / 6)))) for i in range(6)]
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
    path[-1] = shard_at + V((0, 0.09, 0))
    links.append(tube([tuple(p) for p in path], 0.008, sides=4))
for yb, rb in ((0.06, 0.024), (0.0, 0.037), (-0.055, 0.026)):
    links.append(tube([tuple(shard_at + V((rb * math.cos(math.tau * i / 8), yb + 0.01 * (1 if i % 2 else 0), (rb * 0.55 + 0.004) * math.sin(math.tau * i / 8)))) for i in range(8)], 0.0045, sides=4, closed=True))
part("Chain", "Iron", merge(links), lambda p: lean(body_w(p), "Spine2", 0.5))
GLOW_AT = shard_at

# ---- the fur collar over his shoulders, wet and spiky; under the hood's hem ----
dressed = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder", "LeftArm", "RightArm"})
FN = 40
CA = 0.62  # (open before him, where his beard hangs: closed, the pale fur over his chest hid the beard, the user said)
def ca(i):
    return CA + (math.tau - 2 * CA) * i / FN
fur_rows, prev = [], None
for k, y in enumerate((2.04, 2.0, 1.95, 1.89, 1.83)):
    rs = smooth_ring(median_ring([outer(y, ca(i), -0.05, t=dressed, miss=0.12) for i in range(FN + 1)]), closed=False)
    if prev is not None:
        rs = [max(rs[i], prev[i]) for i in range(FN + 1)]
    rs = [min(r, 0.5) for r in rs]
    prev = rs
    off = 0.04 + 0.02 * k
    if k < 4:
        fur_rows.append([around(y, ca(i), rs[i] + off, -0.05) for i in range(FN + 1)])
hem = []
for i in range(FN + 1):
    a = ca(i)
    side = abs(math.sin(a))
    y = 1.86 - 0.06 * side - (rnd.uniform(0.06, 0.12) if i % 2 else rnd.uniform(0.0, 0.02))
    hem.append(around(y, a, prev[i] + 0.12, -0.05))
fur_rows.append(hem)
part("Collar", "Fur", grid(fur_rows, closed=False), lambda p: lean(body_w(p), "Spine2", 0.35 + 0.3 * smooth01((abs(p.x) - 0.15) / 0.12)), thick=0.04)

# ---- the hood: deep, pulled low, open about his face, its point behind; its hem on the collar ----
HN = 24
hood_rows = []
HC = V((0.0, 2.26, -0.035))
# (round about his head, room behind it, open about his face; its lower rows out over the collar: measured on his head
# alone, it stood straight up off it, a stovepipe)
# (its hem open before him too: closed, it hid his beard)
HOOD = ((2.0, 0.75), (2.05, 0.7), (2.1, 0.66), (2.14, 0.62), (2.21, 0.62), (2.28, 0.6), (2.34, 0.52), (2.40, 0.0), (2.45, 0.0))
for k, (y, op) in enumerate(HOOD):
    row = []
    for i in range(HN + 1):
        a = op + (math.tau - 2 * op) * i / HN
        e = max(0.0, 1.0 - ((y - HC.y) / 0.24) ** 2) ** 0.5
        rx, rz = 0.165 * e, 0.185 * e
        back = 0.5 - 0.5 * math.cos(a)  # (0 before, 1 behind)
        r = ((math.sin(a) * rx) ** 2 + (math.cos(a) * (rz + 0.03 * back)) ** 2) ** 0.5
        r = max(r, outer(y, a, HC.z, t=head_tree, miss=0.0) - HC.z * math.cos(a) + 0.03)
        if y < 2.1:
            r = max(r, outer(y, a, -0.05, t=torso_tree, miss=0.1) + 0.05 + 0.3 * (2.1 - y))  # (on his neck, its hem under the collar's top: out over his shoulders it was a flat disc)
        row.append(around(y, a, r, HC.z))
    hood_rows.append(row)
bm = grid(hood_rows, closed=False)
tip = bm.verts.new((0.0, 2.47, -0.19))
bm.verts.ensure_lookup_table()
last = list(bm.verts)[-(HN + 2):-1]
for a_, b_ in zip(last, last[1:]):
    bm.faces.new((a_, b_, tip))
def hood_w(p):
    k = smooth01((p.y - 2.0) / 0.12)
    return mix(lean(body_w(p), "Spine2", 0.5), only("Head"), k)
part("Hood", "Hood", bm, hood_w, thick=0.02)

# ---- the rope: an old ship's rope over his right shoulder and across him to his left hip, three turns ----
ropes = []
for k in range(3):
    path = []
    for i in range(40):
        a = math.tau * i / 40
        y = 1.62 + 0.30 * math.sin(a) + 0.035 * k  # (high on his right (+x), low at his left)
        r = outer(y, a, -0.03, t=torso_tree, miss=0.12)
        path.append(around(y, a, min(r, 0.3) + 0.06 + 0.012 * k, -0.03))
    ropes.append(tube([tuple(p) for p in path], 0.018, sides=5, closed=True))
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
    a0 = math.pi * 0.27 + (math.tau - math.pi * 0.54) * (k + 0.5) / NS  # (round from his right front, behind him, to his left front)
    half = (math.tau - math.pi * 0.54) / NS * 0.62
    colsA = [a0 - half + 2 * half * c / 3 for c in range(4)]
    top_r = [outer(belt_lo, a, t=hips_tree, miss=0.15) for a in colsA]
    behind = smooth01((abs(((a0 + math.pi) % math.tau) - math.pi) - 0.0) / 1.0)  # (0 before him, 1 at his sides and back)
    end = 0.48 + 0.12 * (1 - behind) + rnd.uniform(-0.05, 0.05)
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
for sd in ("Left", "Right"):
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
        claw = tube([tuple(tipp - d * 0.01), tuple(tipp + d * 0.035), tuple(tipp + d * 0.06 + V((0, -0.01, 0)))], r * 0.75, sides=4)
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
# his toes' claws: three on each foot
toe_claws, toe_bases = [], []
for sd in ("Left", "Right"):
    t0 = J[sd + "ToeBase"]
    for dx in (-0.035, 0.0, 0.035):
        base = V((t0.x + dx, 0.03, t0.z + 0.17))
        toe_bases.append(base)
        toe_claws.append(tube([tuple(base), tuple(base + V((0, -0.005, 0.03))), tuple(base + V((0, -0.022, 0.045)))], 0.008, sides=4))
toe_w = [body_w(b) for b in toe_bases]
def toeclaw_w(p):
    # (as the foot's tip they come out of: on the toe bone alone they stood apart from his feet in the game)
    return toe_w[min(range(len(toe_bases)), key=lambda i: (toe_bases[i] - p).length)]
part("ToeClaws", "Claws", merge(toe_claws), toeclaw_w)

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
violet = (0.55, 0.30, 0.95)
marks = []
# the curse's cracks: one line from the shard up the left of his chest and neck to his cheek, branching as cracks do,
# thin and joined (the user: scattered, it read as specks of light; make it better), a dim violet about the shard
def crack(path_, w, tree_=None, rr=0.2):
    pts3 = []
    for x, y in path_:
        a = math.atan2(x, rr)
        pts3.append(around(y, a, outer(y, a, t=tree_) + 0.04))
    marks.append(stroke([tuple(p) for p in pts3], w, (0.62, 0.48, 0.80), part="Skin", depth=0.12, outline=False, glow=violet, min_texels=1.5))
crack(((0.025, 1.52), (-0.01, 1.62), (-0.04, 1.72), (-0.06, 1.82), (-0.075, 1.92)), 0.016)
crack(((-0.075, 1.92), (-0.08, 1.99), (-0.08, 2.05)), 0.012, rr=0.09)  # (up his neck only: on his cheek it read as a fault, the user said)  # (up the left of his neck to his cheek: measured as his chest, it ran down his nose)
crack(((-0.04, 1.72), (-0.1, 1.74), (-0.14, 1.71)), 0.011)
crack(((0.025, 1.52), (0.07, 1.47), (0.12, 1.44)), 0.011)
crack(((0.02, 1.52), (0.0, 1.43), (-0.03, 1.36)), 0.011)
crack(((-0.08, 2.02), (-0.11, 2.0)), 0.009, rr=0.09)
marks.append(patch(tuple(shard_at), 0.09, (0.34, 0.27, 0.42), 0.5, part="Skin", glow=(0.16, 0.07, 0.3)))# ashen dark round the curse on his neck's left; the left forearm darkening towards the hand
# the eyes: sunken, sockets dark
for s in (-1, 1):
    marks.append(patch((s * 0.04, 2.275, EYE_Z), 0.03, (0.20, 0.18, 0.18), 0.8, part="Skin"))
# the beard's strands
for x_ in (-0.08, -0.05, -0.02, 0.01, 0.04, 0.07):
    marks.append(stroke([(x_, 2.15, 0.3), (x_ * 0.9, 1.98, 0.32), (x_ * 0.6, 1.8, 0.32)], 0.01, (0.46, 0.45, 0.43), part="Beard", depth=0.4, outline=False))
# salt on the coat's strips, low; the wraps' turns; the rope's lay
marks.append(band((0, 1, 0), 0.4, 0.62, (0.48, 0.46, 0.42), 0.5, part="Coat"))
for lo in (0.16, 0.24, 0.32, 0.40):
    marks.append(band((0, 1, 0), lo, lo + 0.025, (0.27, 0.22, 0.17), part="Wraps"))
paint(out, "ormr", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=1.6, density=76.0 / 300.0, grains={"Fur": 1.9, "Collar": 1.9})
if preview:
    shots("ormr_tex_", VIEWS, colour="TEXTURE")
    shots("ormr_texclose_", (("0front", (0.0, 2.0, 7.0)), ("1three", (4.0, 2.2, 5.0)), ("2back", (-3.0, 2.2, -6.0)), ("3side", (7.0, 2.0, 0.5))), colour="TEXTURE", scale=1.2, target=(0.0, 1.9, 0.0))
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
