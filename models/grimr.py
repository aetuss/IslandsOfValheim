# Grímr, Hafdís's son, who never got to be a child: guarding the treasure on the frozen islet all his life. His own
# body (the user's choice for the bosses, 2026-12-12: no one should know the game's creature in him) on the Jotun's
# skeleton, so its animations and its fight still work. Concept: the user's (fable_reviews\grimr_concept_v1.webp): a
# young giant in a winged half-helm (his mother's sign), a mantle of white wolf fur, dark frosted iron on his chest
# cracked with a cold blue light, iron on his shoulders and forearms, a belt with the treasure's chain, lock and key,
# and the little wooden wolf his mother carved; fur-trimmed tabs, fur at the boots; blue-grey frozen skin.
# Its skeleton and body mesh's space: models/_creature.py (the rig dump, "bodymale"). Built as Ketill's is
# (models/ketill.py: a skeleton of points thickened, smoothed, shaped, bone heat on segments along the bones); the
# fingers modelled on the Jotun's own finger bones, so they close on his axe.
#   blender --background --factory-startup --python models/grimr.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Grimr", "bodymale")
V = Vector
idx = rig.index
rnd = random.Random(4)
J = {n: rig.bone_world(i).to_translation() for i, n in enumerate(rig.bones)}
# (he faces +z; his left is -x; 3.6 m before his 1.1)

def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

# ---- the skeleton of points, each with its thickness ----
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
crotch = pt((0.0, 1.66, 0.0), 0.23)
spine = chain(crotch, [((0.0, 1.84, 0.0), 0.35), ((0.0, 2.10, 0.02), 0.36), ((0.0, 2.36, 0.0), 0.39), ((0.0, 2.62, -0.04), 0.41)])
top = pt((0.0, 2.84, -0.05), 0.32, spine)
neck = chain(top, [((0.0, 3.04, 0.0), 0.16), ((0.0, 3.20, 0.06), 0.19), ((0.0, 3.38, 0.04), 0.215), ((0.0, 3.54, 0.0), 0.16)])
for s in (-1, 1):
    side = "Left" if s < 0 else "Right"
    sh, el, wr = J[side + "Arm"], J[side + "ForeArm"], J[side + "Hand"]
    clav = pt((s * 0.26, 2.92, -0.04), 0.22, top)
    shoulder = pt(sh, 0.22, clav)
    wrist = chain(shoulder, [(sh.lerp(el, 0.5), 0.18), (el, 0.145), (el.lerp(wr, 0.45), 0.155), (wr, 0.11)])
    pt(wr.lerp(J[side + "HandMiddle1"], 0.6), 0.085, wrist)  # (the palm: its fingers are modelled apart, on their bones)
    hip, knee, ankle, toe = J[side + "UpLeg"], J[side + "Leg"], J[side + "Foot"], J[side + "Toe"]
    h = pt((s * 0.23, 1.72, 0.0), 0.25, crotch)
    a = chain(h, [(hip.lerp(knee, 0.4) + V((0, 0, 0.01)), 0.22), (knee, 0.17), (knee.lerp(ankle, 0.3) + V((0, 0, -0.03)), 0.18), (knee.lerp(ankle, 0.72), 0.155), (ankle + V((0, 0.04, 0)), 0.145)])
    chain(a, [((ankle.x, 0.08, 0.10), 0.13), ((ankle.x, 0.08, toe.z + 0.06), 0.105)])
    pt((ankle.x, 0.1, -0.12), 0.11, a)

me = bpy.data.meshes.new("GrimrSkeleton")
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
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 3.06 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=1.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bm.to_mesh(body)
bm.free()
for v in body.vertices:
    p = v.co
    torso = smooth01((p.y - 1.55) / 0.18) * smooth01((2.95 - p.y) / 0.15) * smooth01((0.52 - abs(p.x)) / 0.15)
    p.z *= 1.0 - 0.16 * torso
    p.x *= 1.0 - 0.10 * smooth01((p.y - 3.12) / 0.08)
body.update()
normals = [v.normal.copy() for v in body.vertices]
FRONT, UP, BACK = V((0, 0, 1)), V((0, 1, 0)), V((0, 0, -1))
swell = []
def bump(c, r, amount, way=None, mirror=True):
    swell.append((V(c), V(r), amount, way))
    if mirror and abs(c[0]) > 1e-4:
        swell.append((V((-c[0], c[1], c[2])), V(r), amount, V((-way.x, way.y, way.z)) if way is not None else None))
# a giant's build: a deep chest, heavy trapezius, big deltoids, thick forearms, solid thighs and calves
bump((0.18, 2.62, 0.28), (0.18, 0.12, 0.12), 0.05)
bump((0.21, 2.97, -0.04), (0.16, 0.09, 0.16), 0.07, UP)
bump((J["RightArm"].x + 0.02, J["RightArm"].y + 0.07, 0.0), (0.18, 0.15, 0.18), 0.07)
bump((0.38, 2.92, 0.0), (0.15, 0.09, 0.18), 0.045, UP)
bump((0.19, 2.64, -0.30), (0.15, 0.16, 0.12), 0.03)
bump((0.0, 2.08, 0.32), (0.28, 0.2, 0.16), 0.04, FRONT)
bump((0.15, 1.70, -0.26), (0.15, 0.13, 0.13), 0.05, BACK)
sh, el, wr = J["RightArm"], J["RightForeArm"], J["RightHand"]
bump(tuple(sh.lerp(el, 0.5) + V((0, 0.03, 0.07))), (0.1, 0.1, 0.09), 0.035)
bump(tuple(el.lerp(wr, 0.3) + V((0, 0.0, 0.04))), (0.1, 0.1, 0.1), 0.025)
kn, an, up = J["RightLeg"], J["RightFoot"], J["RightUpLeg"]
bump(tuple(up.lerp(kn, 0.45) + V((0.0, 0.0, 0.15))), (0.12, 0.24, 0.09), 0.035)
bump(tuple(kn.lerp(an, 0.28) + V((0, 0, -0.13))), (0.1, 0.15, 0.09), 0.045, BACK)
# the face (+z): a heavy brow, sockets, a long straight nose, cheekbones, a strong jaw; a short ragged beard comes after
bump((0.0, 3.43, 0.20), (0.12, 0.03, 0.07), 0.035, FRONT, mirror=False)
bump((0.065, 3.40, 0.20), (0.035, 0.022, 0.05), -0.025, FRONT)
bump((0.0, 3.34, 0.21), (0.024, 0.06, 0.07), 0.055, FRONT, mirror=False)
bump((0.095, 3.36, 0.16), (0.04, 0.03, 0.05), 0.018)
bump((0.09, 3.25, 0.13), (0.06, 0.06, 0.06), 0.03, V((0.6, -0.2, 0.75)))
bump((0.0, 3.20, 0.17), (0.1, 0.06, 0.08), 0.035, V((0, -0.4, 0.9)), mirror=False)
for i, v in enumerate(body.vertices):
    p = v.co.copy()
    torso = smooth01((p.y - 1.62) / 0.2) * smooth01((2.96 - p.y) / 0.16) * smooth01((0.52 - abs(p.x)) / 0.14)
    move = normals[i] * (0.035 + 0.055 * smooth01((p.y - 2.0) / 0.55)) * torso * (0.6 + 0.4 * abs(normals[i].x))
    for c, r, amount, way in swell:
        d = V(((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z)).length_squared
        if d < 9.0:
            move += (way if way is not None else normals[i]) * amount * math.exp(-d)
    v.co = p + move
# the boots: a flat sole, a long toe
for v in body.vertices:
    p = v.co
    if abs(p.x) > 0.08 and p.y < 0.12:
        if p.y < 0.05:
            p.y = 0.05 + (p.y - 0.05) * 0.15
        if p.z > 0.12:
            p.z += 0.03 * smooth01((p.z - 0.12) / 0.1)

MAT = {
    "Skin": material("IoV_GrimrSkin", (0.50, 0.55, 0.58), 0.85),          # frozen blue-grey
    "Beard": material("IoV_GrimrBeardFrost", (0.80, 0.79, 0.74), 1.0),  # (whiter and warmer than his blue skin: grey, it read as an iron guard)      # frost-white
    "Tunic": material("IoV_GrimrTunicWool", (0.27, 0.30, 0.36), 0.95),    # deep navy-grey
    "Trousers": material("IoV_GrimrTrousersWool", (0.24, 0.26, 0.30), 0.95),
    "Boots": material("IoV_GrimrBootsLeather", (0.36, 0.29, 0.22), 0.85),
    "Fur": material("IoV_GrimrFurWolf", (0.70, 0.70, 0.67), 1.0),         # white-grey wolf
    "Plate": material("IoV_GrimrPlateFrosted", (0.36, 0.38, 0.41), 0.6, 0.45),  # (no glow of its own: given, all his plate shone cyan in game; only the cracks' marks glow)  # (painted plain, not rusting: the iron's rust made it brown leather)  # (its cracks lit, painted)
    "Helm": material("IoV_GrimrHelmFrosted", (0.38, 0.40, 0.43), 0.55, 0.5),
    "Wings": material("IoV_GrimrWingsFrosted", (0.55, 0.58, 0.61), 0.6, 0.4),
    "Belt": material("IoV_GrimrBeltLeather", (0.30, 0.23, 0.17), 0.85),
    "Chain": material("IoV_GrimrChainIron", (0.30, 0.31, 0.33), 0.6, 0.5),
    "Wolf": material("IoV_GrimrWolfWood", (0.66, 0.52, 0.34), 0.9),       # the little wooden wolf: the one warm thing on him
    "Tabs": material("IoV_GrimrTabsLeather", (0.33, 0.27, 0.21), 0.9),
    "Eyes": material("IoV_GrimrEyesIce", (0.72, 0.84, 0.92), 0.4, 0.0, (0.30, 0.55, 0.80)),  # (painted, they were under a texel: no eyes, the user saw)
}
ZONES = ["Skin", "Beard", "Tunic", "Trousers", "Boots"]
for z in ZONES:
    body.materials.append(MAT[z])

# ---- weights: the Jotun's bones as segments (bone heat), each side its own ----
arm_data = bpy.data.armatures.new("Rig")
arm = bpy.data.objects.new("Rig", arm_data)
scene().collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
SEG = {"Hips": (V((0, 1.62, 0)), J["Spine"]), "Spine": (J["Spine"], J["Spine1"]), "Spine1": (J["Spine1"], J["Spine2"]), "Spine2": (J["Spine2"], J["Neck"]),
       "Neck": (J["Neck"], J["Head"]), "Head": (J["Head"], V((0, 3.6, 0.02)))}
for s in ("Left", "Right"):
    SEG[s + "Shoulder"] = (J[s + "Shoulder"], J[s + "Arm"])
    SEG[s + "Arm"] = (J[s + "Arm"], J[s + "ForeArm"])
    SEG[s + "ForeArm"] = (J[s + "ForeArm"], J[s + "Hand"])
    SEG[s + "Hand"] = (J[s + "Hand"], J[s + "HandMiddle1"])
    SEG[s + "UpLeg"] = (J[s + "UpLeg"], J[s + "Leg"])
    SEG[s + "Leg"] = (J[s + "Leg"], J[s + "Foot"])
    SEG[s + "Foot"] = (J[s + "Foot"], J[s + "Toe"])
    SEG[s + "Toe"] = (J[s + "Toe"], J[s + "Toe"] + V((0, 0, 0.12)))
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
        if v.co.x < -0.06 and name.startswith("Right") or v.co.x > 0.06 and name.startswith("Left"):
            continue
        if g.weight > 0 and name in idx:
            sums[idx[name]] = g.weight
    # (inboard of the shoulder joint, on his back and his shoulder's top, not the arm's: bone heat gave the skin
    # there half to the upper arm, and as his arm came down it swung out behind his neck, a dark bar, the user saw)
    sd = "Left" if v.co.x < 0 else "Right"
    jx = abs(J[sd + "Arm"].x)
    keep = max(0.0, min(1.0, (abs(v.co.x) - (jx - 0.22)) / 0.22))
    keep = keep * keep * (3 - 2 * keep)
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
    if name in ("Head", "Neck"):
        top = 3.27 - 0.6 * max(0.0, abs(c.x) - 0.05)
        return "Beard" if (3.08 < c.y < top and c.z > 0.08) else "Skin"
    if name.endswith("Hand"):
        return "Skin"
    if name.endswith("Foot") or name.endswith("Toe"):
        return "Boots"
    if name.endswith("Leg") and not name.endswith("UpLeg"):
        return "Boots" if c.y < 0.78 else "Trousers"
    if name.endswith("UpLeg") or name == "Hips":
        return "Tunic" if c.y > 1.55 else "Trousers"
    if name.endswith("ForeArm"):
        return "Skin"
    return "Tunic"
for p in body.polygons:
    p.material_index = ZONES.index(zone(p))

# ---- measuring our own body ----
body.calc_loop_triangles()
tris = [tuple(lt.vertices) for lt in body.loop_triangles]
verts = [v.co.copy() for v in body.vertices]
tree = BVHTree.FromPolygons([tuple(p) for p in verts], tris)
# (his torso alone, and with his thighs: what the plate, the belt and the tabs are measured on; measured on all of him,
# the A-pose's arms and hands stood in the way and they reached out to them, a box)
def dominant(vi):
    return rig.bones[max(weights[vi], key=lambda bw: bw[1])[0]]
TORSO = {"Hips", "Spine", "Spine1", "Spine2", "Neck"}
def tree_of_bones(names):
    keep = [tr for tr in tris if all(dominant(i) in names for i in tr)]
    return BVHTree.FromPolygons([tuple(p) for p in verts], keep)
torso_tree = tree_of_bones(TORSO)
hips_tree = tree_of_bones(TORSO | {"LeftUpLeg", "RightUpLeg"})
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
def outer(y, a, cz=0.0, far=2.0, t=None):
    d = V((math.sin(a), 0.0, math.cos(a)))  # (0: his face's way, +z)
    hit = (t or tree).ray_cast(V((0.0, y, cz)) + d * far, -d, far)
    return far - hit[3] if hit[0] is not None else 0.08
def around(y, a, r, cz=0.0):
    return V((math.sin(a) * r, y, cz + math.cos(a) * r))
def clear(p, gap, t=None):
    near, normal, index, dist = (t or tree).find_nearest(p)
    if near is None:
        return p
    h = (p - near).dot(normal)
    return p + normal * (gap - h) if h < gap else p
def smooth_ring(rs, closed=True, passes=2):
    for _ in range(passes):
        n = len(rs)
        rs = [max(rs[i], (rs[(i - 1) % n] + 2 * rs[i] + rs[(i + 1) % n]) / 4) for i in range(n)]
    return rs
part_w = {}
def part(name, mat, bm, weigh, thick=None):
    if thick:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick)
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
def tree_of(objs):
    vs, fs = [], []
    for o in objs:
        me_ = o.data
        me_.calc_loop_triangles()
        base = len(vs)
        vs += [v.co.copy() for v in me_.vertices]
        fs += [tuple(base + i for i in lt.vertices) for lt in me_.loop_triangles]
    return BVHTree.FromPolygons([tuple(p) for p in vs], fs)

# ---- the breastplate: dark frosted iron over his chest and sides, in two bands, its cracks lit (painted) ----
N = 40
def slab(rows_, thick):
    # a plate of rows (open at its ends) made thick outwards from his body's axis, never along its folds' normals
    # (Blender's solidify shot spikes out of the breastplate's folded corners, up by his neck and out before him)
    out_ = [[p + V((p.x, 0.0, p.z)).normalized() * thick for p in r] for r in rows_]
    bm = bmesh.new()
    vo = [[bm.verts.new(p) for p in r] for r in out_]
    vi = [[bm.verts.new(p) for p in r] for r in rows_]
    n = len(rows_[0])
    for a, b in ((vo, False), (vi, True)):
        for r0, r1 in zip(a, a[1:]):
            for i in range(n - 1):
                f_ = (r0[i], r0[i + 1], r1[i + 1], r1[i])
                bm.faces.new(tuple(reversed(f_)) if b else f_)
    for i in range(len(rows_) - 1):  # (its two ends)
        for j in (0, n - 1):
            bm.faces.new((vo[i][j], vo[i + 1][j], vi[i + 1][j], vi[i][j]))
    for r in (0, len(rows_) - 1):  # (its top and bottom edges)
        for j in range(n - 1):
            bm.faces.new((vo[r][j], vo[r][j + 1], vi[r][j + 1], vi[r][j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
rows = []
for k, y in enumerate((2.80, 2.67, 2.54, 2.41, 2.28)):  # (its top just under the fur's hem: higher, where his chest broadens to his shoulders, it stood out as a hat's brim)
    raw = [outer(y, -1.75 + 3.5 * i / N, t=torso_tree) for i in range(N + 1)]
    med = sorted(raw)[len(raw) // 2]
    raw = [min(r, med * 1.25) for r in raw]  # (an odd far measure dropped: one made a spike)
    rs = smooth_ring(raw, closed=False)
    rows.append([around(y, -1.75 + 3.5 * i / N, rs[i] + 0.05) for i in range(N + 1)])
plate = part("Breastplate", "Plate", slab(rows, 0.035), lambda p: body_w(p))
# (no plate behind: the fur covers his back, and the back plate stood up behind his neck in a spike)

# ---- the wolf-fur mantle over his shoulders: thick, its hem in tufts ----
dressed_tree = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder", "LeftArm", "RightArm"})
# (on his torso, shoulders and upper arms only, and the plate: measured on all of him, one side reached his hand, a spike)
_pl = plate.data
_pl.calc_loop_triangles()
_vs = verts + [v.co.copy() for v in _pl.vertices]
_fs = [tr for tr in tris if all(dominant(i) in (TORSO | {"LeftShoulder", "RightShoulder", "LeftArm", "RightArm"}) for i in tr)] + [tuple(len(verts) + i for i in lt.vertices) for lt in _pl.loop_triangles]
dressed = BVHTree.FromPolygons([tuple(p) for p in _vs], _fs)
FN = 48
def median_ring(rs, k=2):
    n = len(rs)
    return [sorted(rs[(i + d) % n] for d in range(-k, k + 1))[k] for i in range(n)]
# (each ring's reach: odd measures dropped (a median), smoothed, never in from the ring above (it folded in at the
# throat), never further out than his shoulders (one side reached out to a spike))
fur_rows, prev = [], None
for k, y in enumerate((3.08, 3.02, 2.95, 2.86, 2.76)):
    rs = smooth_ring(median_ring([outer(y, math.tau * i / FN, -0.03, t=dressed) for i in range(FN)]))
    if prev is not None:
        rs = [max(rs[i], prev[i]) for i in range(FN)]
    rs = [min(r, 0.85) for r in rs]
    prev = rs
    off = 0.06 + 0.025 * k
    if k < 4:
        fur_rows.append([around(y, math.tau * i / FN, rs[i] + off, -0.03) for i in range(FN)])
hem = []
for i in range(FN):
    a = math.tau * i / FN
    side = abs(math.sin(a))
    y = 2.80 - 0.10 * side - (rnd.uniform(0.08, 0.16) if i % 2 else rnd.uniform(0.0, 0.03))
    hem.append(around(y, a, prev[i] + 0.16, -0.03))
fur_rows.append(hem)
fur = part("Mantle", "Fur", grid(fur_rows), lambda p: lean(body_w(p), "Spine2", 0.3 * smooth01((abs(p.x) - 0.25) / 0.2)), thick=0.06)

# ---- the shoulder plates: three iron lames round each upper arm, below the fur, each over the one beneath ----
# (as the bracers are, rings on his arm alone: shells over the shoulder reached 0.4 m out behind it as his arms came
# down, a dark bar behind his neck, measured in the game's idle pose, 2026-12-13)
lames = []
for sd in ("Left", "Right"):
    a, b = J[sd + "Arm"], J[sd + "ForeArm"]
    ax = (b - a).normalized()
    u = ax.cross(V((0, 0, 1))).normalized()
    w = ax.cross(u)
    upper = tree_of_bones({sd + "Arm"})
    for k, (t0, t1, flare) in enumerate(((0.12, 0.30, 0.05), (0.24, 0.42, 0.06), (0.36, 0.54, 0.07))):
        rings = []
        for t_, extra in ((t0, 0.0), (t1, flare)):
            c = a.lerp(b, t_)
            ring = []
            for i in range(14):
                d = u * math.cos(math.tau * i / 14) + w * math.sin(math.tau * i / 14)
                hit = upper.ray_cast(c + d * 0.5, -d, 0.5)
                r = min(0.5 - hit[3], 0.3) if hit[0] is not None else 0.2
                ring.append(c + d * (r + 0.035 + 0.012 * k + extra))
            rings.append(ring)
        lames.append(grid(rings))
part("Pauldrons", "Plate", merge(lames), lambda p: only(("Left" if p.x < 0 else "Right") + "Arm"), thick=0.025)

# ---- the bracers: iron on the forearms ----
bracers = []
for sd in ("Left", "Right"):
    a, b = J[sd + "ForeArm"], J[sd + "Hand"]
    ax = (b - a).normalized()
    u = ax.cross(V((0, 0, 1))).normalized()
    w = ax.cross(u)
    fore = tree_of_bones({sd + "ForeArm", sd + "Hand"})  # (his forearm alone: on all of him, the ring could find his hip)
    rings = []
    for t in (0.25, 0.5, 0.75, 0.92):
        c = a.lerp(b, t)
        ring = []
        for i in range(12):
            d = (u * math.cos(math.tau * i / 12) + w * math.sin(math.tau * i / 12))
            hit = fore.ray_cast(c + d * 0.5, -d, 0.5)
            r = 0.5 - hit[3] if hit[0] is not None else 0.14
            ring.append(c + d * (r + 0.03))
        rings.append(ring)
    bracers.append(grid(rings))
part("Bracers", "Plate", merge(bracers), lambda p: body_w(p), thick=0.025)

# ---- the helm: an iron half-helm, a brow band and nasal over the face, cheek guards, folded wings at the sides ----
HN = 24
helm_rows = []
for k, (y, op) in enumerate(((3.30, 0.62), (3.38, 0.62), (3.465, 0.3), (3.55, 0.0), (3.61, 0.0))):  # (his face open under the brow: closed, it hid his eyes)
    row = []
    for i in range(HN + 1):
        a = op + (math.tau - 2 * op) * i / HN
        row.append(clear(around(y, a, outer(y, a, 0.02) + 0.035, 0.02), 0.035))
    helm_rows.append(row)
bm = grid(helm_rows, closed=False)
cap = bm.verts.new((0.0, 3.66, 0.0))
bm.verts.ensure_lookup_table()
last = list(bm.verts)[-(HN + 2):-1]
for a_, b_ in zip(last, last[1:]):
    bm.faces.new((a_, b_, cap))
helm_parts = [bm]
nose = [clear(V((0.0, y, 0.0)) + V((0, 0, outer(y, 0.0, 0.0) + 0.04)), 0.04) for y in (3.44, 3.37, 3.30)]
helm_parts.append(flat_tube([tuple(p) for p in nose], [0.035, 0.03, 0.022], normal=(0, 0, 1), sides=4))
part("Helm", "Helm", merge(helm_parts), lambda p: only("Head"), thick=0.03)
wings = []
for s in (-1, 1):
    root = V((s * (outer(3.45, s * math.pi / 2, 0.02) + 0.05), 3.45, -0.02))
    feathers = []
    for k in range(5):
        f = k / 4.0
        base = root + V((0, -0.02 * k, -0.03 * k))
        tipp = base + V((s * 0.06, 0.26 + 0.1 * (1 - f), -0.12 - 0.12 * f))
        feathers.append(flat_tube([tuple(base), tuple(base.lerp(tipp, 0.5) + V((s * 0.02, 0, 0))), tuple(tipp)], [0.035, 0.04, 0.008], normal=(1, 0, 0), sides=4))
    wings += feathers
part("Wings", "Wings", merge(wings), lambda p: only("Head"))

# ---- the eyes: small, pale ice, set in the face under the brow ----
eyes = []
for s in (-1, 1):
    hit = tree.ray_cast(V((s * 0.075, 3.40, 1.5)), V((0, 0, -1)), 2.0)
    zf = hit[0].z if hit[0] is not None else 0.22
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=1, radius=0.026)
    bmesh.ops.scale(e, vec=(1.0, 0.75, 0.6), verts=e.verts)
    bmesh.ops.translate(e, vec=(s * 0.075, 3.40, zf - 0.004), verts=e.verts)
    eyes.append(e)
EYE_Z = zf
part("Eyes", "Eyes", merge(eyes), lambda p: only("Head"))

# ---- the beard: frost-white, from his jaw and below his mouth down over his throat, in ragged points; a moustache ----
# (a band about his jaw only read as a muzzle or a guard, the user asked what it was: it hangs now, as a beard does)
cols = 13
top_r, rows_ = [], []
for c in range(cols):
    a = -1.05 + 2.1 * c / (cols - 1)
    top_r.append(outer(3.27 - 0.05 * abs(a), a, 0.0))
for r_ in range(6):
    t_ = r_ / 5.0
    row = []
    for c in range(cols):
        a = -1.05 + 2.1 * c / (cols - 1)
        sd = abs(a)
        top = 3.27 - 0.05 * sd
        bottom = 3.07 + 0.12 * sd * sd + (0.045 if c % 2 else 0.0)  # (longest at his chin, in points, ending above the fur: under it they were lost)
        y = top + (bottom - top) * t_
        r = max(top_r[c], outer(y, a, 0.0)) + 0.015 + 0.05 * math.sin(math.pi * min(1.0, t_ * 1.3)) * (1 - sd * 0.5)  # (full over his chin, as hair is)  # (straight down from his jaw, a little out over his throat)
        row.append(around(y, a * (1 - 0.25 * t_), r))
    rows_.append(row)
beard_parts = [grid(rows_, closed=False)]
mo = [around(3.235 - 0.05 * abs(a) ** 1.5, a, outer(3.235, a, 0.0) + 0.018) for a in (-0.75, -0.45, -0.2, 0.0, 0.2, 0.45, 0.75)]
beard_parts.append(flat_tube([tuple(p) for p in mo], [0.012, 0.022, 0.026, 0.024, 0.026, 0.022, 0.012], normal=(0, 0, 1), sides=4))
part("Beard", "Beard", merge(beard_parts), lambda p: only("Head"), thick=0.025)

# ---- the belt: leather, a buckle; the treasure's chain hanging from it with its lock and an old key; the wooden wolf ----
BN = 36
belt_lo, belt_hi = 1.86, 2.00
def belt_ring(y, off):
    rs = smooth_ring([outer(y, math.tau * i / BN, t=hips_tree) for i in range(BN)])
    return [around(y, math.tau * i / BN, rs[i] + off) for i in range(BN)]
br = [belt_ring(belt_hi, 0.0), belt_ring(belt_hi, 0.045), belt_ring(belt_lo, 0.045), belt_ring(belt_lo, 0.0)]
part("Belt", "Belt", grid(br + [br[0]]), lambda p: body_w(p))
front = around(1.93, 0.0, outer(1.93, 0.0, t=hips_tree) + 0.06)
buckle_w = body_w(front)
part("Buckle", "Chain", merge([box(tuple(front), (0.17, 0.16, 0.05))]), lambda p: buckle_w)
# the chain: links in a swag from his left hip round to his front, the lock hanging, the key beside it
links = []
path = [around(1.88 - 0.22 * math.sin(math.pi * t), -1.1 + 0.9 * t, outer(1.88 - 0.22 * math.sin(math.pi * t), -1.1 + 0.9 * t, t=hips_tree) + 0.09) for t in [i / 12 for i in range(13)]]
for k, p in enumerate(path):
    d = (path[min(k + 1, 12)] - path[max(k - 1, 0)]).normalized()
    out_n = (p - V((0, p.y, 0))).normalized()
    plane = out_n if k % 2 == 0 else d.cross(out_n).normalized()
    links.append(tube([tuple(p + d * math.cos(math.tau * i / 8) * 0.05 + plane.cross(d).normalized() * math.sin(math.tau * i / 8) * 0.03) for i in range(8)], 0.012, sides=4, closed=True))
lock_at = path[6] + V((0, -0.14, 0.0))
links.append(box(tuple(lock_at), (0.12, 0.12, 0.05)))
links.append(tube([tuple(lock_at + V((-0.035, 0.06, 0))), tuple(lock_at + V((-0.035, 0.11, 0))), tuple(lock_at + V((0.035, 0.11, 0))), tuple(lock_at + V((0.035, 0.06, 0)))], 0.012, sides=4))
key_at = path[9] + V((0, -0.08, 0.0))
links.append(tube([tuple(key_at), tuple(key_at + V((0, -0.18, 0.01)))], 0.012, sides=4))
links.append(tube([tuple(key_at + V((0.03 * math.cos(math.tau * i / 8), 0.03 * math.sin(math.tau * i / 8), 0))) for i in range(8)], 0.01, sides=4, closed=True))
chain_w = lean(body_w(front), "Hips", 0.5)
part("Chain", "Chain", merge(links), lambda p: chain_w)
# the wolf: a carved toy hanging on a cord from his belt at his right hip, swinging below it, seen side on: low and long,
# a pointed snout, ears up, a heavy tail down (the user: it was pinned to his tabs, and long-legged and head-high it was
# a horse)
WA, WK = 0.75, 1.8
knot = around(belt_lo + 0.01, WA, outer(belt_lo + 0.01, WA, t=hips_tree) + 0.05)
out_dir = V((math.sin(WA), 0.0, math.cos(WA)))
along = V((math.cos(WA), 0.0, -math.sin(WA)))  # (its length across his hip: side on to who stands before him)
wolf_at = knot + out_dir * 0.1 + V((0, -0.26, 0))
def wbox(o, s):
    x, y, z = o
    c = wolf_at + (along * z + V((0, y, 0)) + out_dir * x) * WK
    sx, sy, sz = s
    # (a box along "along": its size turned with it)
    bm = box((0.0, 0.0, 0.0), (sx * WK, sy * WK, sz * WK))
    rot = Matrix((out_dir, V((0, 1, 0)), along)).transposed()
    bmesh.ops.transform(bm, matrix=rot.to_4x4(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=c, verts=bm.verts)
    return bm
wb = [wbox((0, 0, 0), (0.045, 0.04, 0.12)),            # body, low and long
      wbox((0, 0.025, 0.075), (0.042, 0.04, 0.045)),   # head, forward and level
      wbox((0, 0.017, 0.11), (0.024, 0.022, 0.04)),    # snout, pointed
      wbox((0.012, 0.055, 0.07), (0.01, 0.022, 0.012)), wbox((-0.012, 0.055, 0.07), (0.01, 0.022, 0.012)),  # ears up
      wbox((0, 0.005, -0.075), (0.018, 0.018, 0.035)), wbox((0, -0.02, -0.095), (0.016, 0.03, 0.016))]      # tail, down
for dx in (-0.014, 0.014):
    for dz in (-0.042, 0.042):
        wb.append(wbox((dx, -0.033, dz), (0.014, 0.028, 0.014)))  # short legs
wolf_w = lean(body_w(knot), "Hips", 0.5)
part("Wolf", "Wolf", merge(wb), lambda p: wolf_w)
cord = tube([tuple(knot), tuple(knot + out_dir * 0.08 + V((0, -0.12, 0))), tuple(wolf_at + V((0, 0.012 * WK, 0)))], 0.014, sides=5)  # (to his back: it stopped short of him)
part("Cord", "Belt", cord, lambda p: wolf_w)

# ---- the tabs: leather, fur-trimmed, to above his knees, weighted to his hips ----
tabs = []
for k in range(10):
    a0 = math.tau * k / 10 + math.pi / 10
    colsA = [a0 + math.radians(-15 + 30 * c / 3) for c in range(4)]
    top_r = [outer(1.86, a, t=hips_tree) for a in colsA]
    rows = []
    for r, y in enumerate((1.86, 1.70, 1.54, 1.38, 1.24)):
        t = r / 4.0
        row = []
        for c, a in enumerate(colsA):
            yy = y - (0.05 if (r == 4 and (c + k) % 2) else 0.0)
            rr = max(outer(yy, a, t=hips_tree), top_r[c]) + 0.03 + 0.05 * t
            row.append(around(yy, a, rr))
        rows.append(row)
    tabs.append(grid(rows, closed=False))
def tab_w(p):
    a = math.atan2(p.x, p.z)
    t = smooth01((1.86 - p.y) / 0.62)
    top = body_w(around(1.86, a, outer(1.86, a, t=hips_tree)))
    return lean(mix(top, body_w(p), 0.55 * t), "Hips", 0.15)
part("Tabs", "Tabs", merge(tabs), tab_w, thick=0.02)

# ---- fur at the boots' tops ----
cuffs = []
for sd in ("Left", "Right"):
    kn, an = J[sd + "Leg"], J[sd + "Foot"]
    leg = tree_of_bones({sd + "UpLeg", sd + "Leg", sd + "Foot"})  # (his leg alone: on all of him, the inner side found the other leg, a bar between his knees)
    rings = []
    for y, off in ((0.86, 0.02), (0.80, 0.06), (0.70, 0.07), (0.62, 0.03)):
        c = V((kn.x, y, kn.z - 0.02))
        rs = []
        for i in range(14):
            d = V((math.sin(math.tau * i / 14), 0, math.cos(math.tau * i / 14)))
            hit = leg.ray_cast(c + d * 0.5, -d, 0.5)
            r = 0.5 - hit[3] if hit[0] is not None else 0.18
            rs.append(c + d * (r + off))
        rings.append(rs)
    cuffs.append(grid(rings))
part("FurCuffs", "Fur", merge(cuffs), lambda p: lean(body_w(p), ("Left" if p.x < 0 else "Right") + "Leg", 0.7))

# ---- the fingers, on the Jotun's own finger bones (each segment on its bone): they close as his hands close ----
fingers_w = {}
fing = []
fw = []
for sd in ("Left", "Right"):
    for f, r in (("Thumb", 0.042), ("Index", 0.036), ("Middle", 0.038), ("Ring", 0.036), ("Pinky", 0.032)):
        ch = [J[sd + "Hand" + f + str(k)] for k in (1, 2, 3)]
        tipp = ch[2] + (ch[2] - ch[1]).normalized() * 0.07
        start = J[sd + "Hand"].lerp(ch[0], 0.6)
        bm = tube([tuple(start), tuple(ch[0]), tuple(ch[1]), tuple(ch[2]), tuple(tipp)], r, sides=6)
        fing.append((bm, [sd + "Hand", sd + "Hand" + f + "1", sd + "Hand" + f + "2", sd + "Hand" + f + "3"], [start, ch[0], ch[1], ch[2], tipp]))
def finger_w(p):
    best = None
    for bm_, names, joints in fing:
        for k in range(len(joints) - 1):
            a, b = joints[k], joints[k + 1]
            t = max(0.0, min(1.0, (p - a).dot(b - a) / max((b - a).length_squared, 1e-9)))
            d = (a.lerp(b, t) - p).length
            if best is None or d < best[0]:
                best = (d, names[min(k, len(names) - 1)])
    return only(best[1])
part("Fingers", "Skin", merge([f[0] for f in fing]), finger_w)

parts = [o for o in scene().objects if o.type == "MESH" and o is not ob]
print("IoV parts:", ", ".join("%s %d" % (o.name, len(o.data.polygons)) for o in parts))

# the body under the plates and the fur always covered: taken away (it came through them in a pose), the neck kept
bm = bmesh.new()
bm.from_mesh(body)
tunic = ZONES.index("Tunic")
hidden = [f for f in bm.faces if f.material_index == tunic and 2.34 < f.calc_center_median().y < 2.98 and abs(f.calc_center_median().x) < 0.55 and f.calc_center_median().z > -0.05]  # (front only: with no plate behind, his back was a hole, the user saw)
bmesh.ops.delete(bm, geom=hidden, context="FACES_ONLY")
bm.to_mesh(body)
bm.free()

# ---- previews ----
preview = os.environ.get("IOV_LOOK")
def groups_of(o, ws):
    for vg in list(o.vertex_groups):
        o.vertex_groups.remove(vg)
    made = {}
    for i, w in enumerate(ws):
        for b, x in w:
            if x > 0:
                name = rig.bones[b]
                if name not in made:
                    made[name] = o.vertex_groups.new(name=name)
                made[name].add([i], x, "REPLACE")
def look_at(cam, eye, target):
    f = (V(target) - V(eye)).normalized()
    zc = -f
    xc = V((0, 1, 0)).cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = V(eye)
    cam.matrix_world = m
VIEWS = (("0front", (0.0, 2.0, 7.0)), ("1side", (7.0, 2.0, 0.0)), ("2back", (0.0, 2.0, -7.0)), ("3three", (5.0, 3.0, 5.0)))
def shots(prefix, views, colour="MATERIAL", scale=4.2, target=(0.0, 1.85, 0.0)):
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
    shots("grimr_", VIEWS)

# ---- painted ----
for o in [ob] + parts:
    o.parent = None
    o.modifiers.clear()
bpy.data.objects.remove(arm)
smooth_shading()
from _paint import paint
glow = (0.45, 0.75, 1.0)
marks = []
# the breastplate's cracks: lit lines branching over his chest (the only bright colour)
for path_ in (((0.0, 2.78), (0.06, 2.66), (0.02, 2.55), (0.12, 2.44)), ((0.06, 2.66), (0.2, 2.62), (0.28, 2.52)), ((0.02, 2.55), (-0.14, 2.5), (-0.24, 2.4)), ((-0.05, 2.86), (-0.16, 2.72), (-0.26, 2.7))):
    pts3 = [around(y, math.atan2(x, 0.4), outer(y, math.atan2(x, 0.4), t=torso_tree) + 0.1) for x, y in path_]
    marks.append(stroke([tuple(p) for p in pts3], 0.02, (0.55, 0.80, 0.95), part="Plate", depth=0.2, outline=False, glow=glow, min_texels=1.5))
# frost on the iron: pale patches on its top planes; rivets
marks.append(patch((0.0, 2.95, 0.3), 0.25, (0.62, 0.66, 0.70), 0.6, part="Plate"))
marks.append(patch((0.0, 3.6, 0.0), 0.18, (0.66, 0.70, 0.74), 0.6, part="Helm"))
marks.append(dots((0.0, 2.6, 0.3), 0.6, 18, 0.022, (0.55, 0.57, 0.60), part="Plate"))
# the eyes: tired, cold; sockets dark; the nose's shadow
for s in (-1, 1):
    marks.append(patch((s * 0.075, 3.40, EYE_Z), 0.05, (0.18, 0.20, 0.24), 0.8, part="Skin"))  # (the sockets dark about them)
# the beard's strands, darker down it
for x_ in (-0.15, -0.1, -0.05, 0.0, 0.05, 0.1, 0.15):
    marks.append(stroke([(x_, 3.24, 0.4), (x_ * 1.05, 3.16, 0.42), (x_ * 0.9, 3.07, 0.42)], 0.014, (0.52, 0.53, 0.52), part="Beard", depth=0.4, outline=False))
# the boots' leather straps, the fur's tufts darker between, the tabs' fur trim
for lo in (0.22, 0.36, 0.5):
    marks.append(band((0, 1, 0), lo, lo + 0.04, (0.26, 0.20, 0.15), part="Boots"))
marks.append(band((0, 1, 0), 1.18, 1.30, (0.70, 0.70, 0.67), part="Tabs"))
marks.append(band((0, 1, 0), belt_lo + 0.015, belt_lo + 0.03, (0.42, 0.34, 0.25), part="Belt"))
paint(out, "grimr", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=1.6, density=52.0 / 300.0, grains={"Fur": 1.9})  # (to 512)
if preview:
    shots("grimr_tex_", VIEWS, colour="TEXTURE")
    shots("grimr_texclose_", (("0front", (0.0, 3.0, 7.0)), ("1three", (4.0, 3.2, 5.0)), ("2back", (-3.0, 3.4, -6.0)), ("3side", (7.0, 3.0, 0.5))), colour="TEXTURE", scale=1.6, target=(0.0, 3.0, 0.0))
    shots("grimr_texface_", (("0front", (0.0, 3.3, 7.0)), ("1side", (5.0, 3.3, 5.0))), colour="TEXTURE", scale=0.9, target=(0.0, 3.2, 0.0))
    shots("grimr_texwolf_", (("0", (3.5, 1.9, 5.5)), ("1", (6.5, 1.7, 1.0))), colour="TEXTURE", scale=1.2, target=(0.45, 1.55, 0.35))

def part_name(m):
    return m.name.replace("IoV_Grimr", "")
def weights_of(o, vi):
    return weights[vi] if o is ob else part_w[o.name][vi]
write_skin(out, "grimr", rig, [ob] + parts, weights_of, part_of=part_name)
for o in [ob] + parts:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "grimr", icon_from=(0.0, -1.0, 0.2), icon_roll=0.0, painted=True, size=3.0)
with open(os.path.join(out, "grimr_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where his chest's light is, in his body mesh's space: the mod puts his glow there)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ V((0.0, 2.62, outer(2.62, 0.0, t=torso_tree) + 0.25))))
