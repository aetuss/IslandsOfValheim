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
from _creature import Rig, norm4, write_skin, outwards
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
top = pt((0.0, 2.84, -0.05), 0.4, spine)  # (a broad upper chest: narrow, it read as a bottle's neck between the ruff and the plate, the user saw a gap)
# (his head a quarter bigger about his neck: a pin head on a broad giant, Fable's sixth review; hy() puts a height
# measured on the old head where it is on the new one)
NY, HSC, HSY = 3.04, 1.3, 1.1  # (more across than up: a quarter up as well, his face was a long box, the user saw)
def hy(y):
    return NY + (y - NY) * HSY
neck = chain(top, [((0.0, 3.04, 0.0), 0.18), ((0.0, hy(3.20), 0.06 * HSC), 0.19 * HSC), ((0.0, hy(3.38), 0.04 * HSC), 0.215 * HSC), ((0.0, hy(3.54), 0.0), 0.16 * HSC)])
for s in (-1, 1):
    side = "Left" if s < 0 else "Right"
    sh, el, wr = J[side + "Arm"], J[side + "ForeArm"], J[side + "Hand"]
    clav = pt((s * 0.25, 2.92, -0.04), 0.23, top)  # (a little narrower than at first: over half his height wide)
    shoulder = pt(sh, 0.22, clav)
    wrist = chain(shoulder, [(sh.lerp(el, 0.5), 0.18), (el, 0.145), (el.lerp(wr, 0.45), 0.155), (wr, 0.11)])
    pt(wr.lerp(J[side + "HandMiddle1"], 0.6), 0.085, wrist)  # (the palm: its fingers are modelled apart, on their bones)
    hip, knee, ankle, toe = J[side + "UpLeg"], J[side + "Leg"], J[side + "Foot"], J[side + "Toe"]
    h = pt((s * 0.23, 1.72, 0.0), 0.28, crotch)
    # (thick legs, huge boots: the concept's; thin dark thighs and narrow boots made him a stork, Fable)
    a = chain(h, [(hip.lerp(knee, 0.4) + V((0, 0, 0.01)), 0.29), (knee, 0.22), (knee.lerp(ankle, 0.3) + V((0, 0, -0.03)), 0.235), (knee.lerp(ankle, 0.72), 0.21), (ankle + V((0, 0.04, 0)), 0.2)])
    chain(a, [((ankle.x, 0.09, 0.10), (0.19, 0.12)), ((ankle.x, 0.08, toe.z + 0.08), (0.15, 0.1))])
    pt((ankle.x, 0.1, -0.13), (0.16, 0.11), a)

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
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > 3.05 and v.co.z > -0.06 and abs(v.co.x) < 0.27 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=0.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if all(v.co.y > hy(3.13) and v.co.z > 0.05 and abs(v.co.x) < 0.17 for v in e.verts)], cuts=1, use_grid_fill=True, smooth=0.0)  # (finer: a mouth, a nose)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
bm.to_mesh(body)
bm.free()
for v in body.vertices:
    p = v.co
    torso = smooth01((p.y - 1.55) / 0.18) * smooth01((2.95 - p.y) / 0.15) * smooth01((0.52 - abs(p.x)) / 0.15)
    p.z *= 1.0 - 0.16 * torso
    p.x *= 1.0 - 0.10 * smooth01((p.y - hy(3.12)) / 0.1)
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
# (the face: hard planes after the build, models/_face.py)
for i, v in enumerate(body.vertices):
    p = v.co.copy()
    torso = smooth01((p.y - 1.62) / 0.2) * smooth01((2.96 - p.y) / 0.16) * smooth01((0.52 - abs(p.x)) / 0.14)
    move = normals[i] * (0.035 + 0.055 * smooth01((p.y - 2.0) / 0.55)) * torso * (0.6 + 0.4 * abs(normals[i].x))
    for c, r, amount, way in swell:
        d = V(((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z)).length_squared
        if d < 9.0:
            move += (way if way is not None else normals[i]) * amount * math.exp(-d)
    v.co = p + move
# the face, young (he never got to be a child): smooth cheeks, a short straight nose, a set mouth; planes, not bumps
# (models/_face.py; Fable's sixth review: a can with two lamps)
from _face import shape_face, split_faces, brows, lids
# (2026-12-22, the user: "the lower part of his face is like a balloon": the head ran down into a neck as wide as itself.
# A jaw now: its line from below his ear down to the chin, the cheeks drawn in towards it, and under it a neck of its own)
def jaw_y(a):
    return 3.150 + 0.095 * smooth01(abs(a) / 1.5)
for v in body.vertices:
    p = v.co
    if p.y < 2.97 or p.y > 3.42 or abs(p.x) > 0.36:
        continue
    a = math.atan2(p.x, p.z + 0.01)
    r = math.hypot(p.x, p.z + 0.01)
    ahead = smooth01((1.75 - abs(a)) / 0.5)
    if p.y > jaw_y(a) - 0.03:
        k = smooth01((3.40 - p.y) / 0.22) * ahead
        p.x *= 1.0 - 0.27 * k
        p.z += 0.020 * k * smooth01((0.75 - abs(a)) / 0.5) * smooth01((3.27 - p.y) / 0.08)
    under = smooth01((jaw_y(a) - p.y) / 0.045) * smooth01((p.y - 2.97) / 0.05)
    if under > 0:
        thin = min(r, 0.150)
        p.x += (math.sin(a) * thin - p.x) * under
        p.z += (math.cos(a) * thin - 0.025 - p.z) * under
body.update()
FACE_H = 0.5
EYE_Y = hy(3.40)
EYE_C = V((0.0, EYE_Y, max(v.co.z for v in body.vertices if abs(v.co.x) < 0.03 and abs(v.co.y - EYE_Y) < 0.04)))
shape_face([v.co for v in body.vertices if v.co.y > 3.0], EYE_C, FACE_H, (0, 0, 1), (0, 1, 0),
           dict(brow=0.04, socket=0.045, nose=0.065, nose_w=0.08, cheek=0.028, hollow=0.012, chin=0.036, mouth=0.02, nose_len=0.22,
                eye_u=0.18, frown=0.04, taper=0.6, wing=0.018, fold=0.006, lip=0.022))  # (a short nose: long, it was a wedge)
body.update()# the boots: a flat sole, a long toe
for v in body.vertices:
    p = v.co
    if abs(p.x) > 0.08 and p.y < 0.12:
        if p.y < 0.05:
            p.y = 0.05 + (p.y - 0.05) * 0.15
        if p.z > 0.12:
            p.z += 0.03 * smooth01((p.z - 0.12) / 0.1)

MAT = {
    "Skin": material("IoV_GrimrSkin", (0.53, 0.55, 0.56), 0.85),  # (less blue: in shade the sky made him the Jotun beside him, Fable's seventh review)          # frozen blue-grey
    "Face": material("IoV_GrimrFace", (0.53, 0.55, 0.56), 0.85),          # (his face its own part, its own picture density)
    "Ruff": material("IoV_GrimrRuffWolf", (0.70, 0.70, 0.67), 1.0),  # (as light as the fur: darker, in shade a spiked collar)       # white-grey wolf, in tufts
    "Ice": material("IoV_GrimrIcicles", (0.66, 0.74, 0.80), 0.3, 0.1),    # icicles: the frost giant's
    "Trim": material("IoV_GrimrHelmTrim", (0.52, 0.55, 0.58), 0.5, 0.5),  # (the band, the ridge, the nasal: a lighter iron)
    "Tunic": material("IoV_GrimrTunicWool", (0.27, 0.30, 0.36), 0.95),    # deep navy-grey
    "Trousers": material("IoV_GrimrTrousersWool", (0.24, 0.26, 0.30), 0.95),
    "Boots": material("IoV_GrimrBootsLeather", (0.36, 0.29, 0.22), 0.85),
    "Fur": material("IoV_GrimrFurWolf", (0.70, 0.70, 0.67), 1.0),         # white-grey wolf
    "Plate": material("IoV_GrimrPlateFrosted", (0.36, 0.38, 0.41), 0.6, 0.45),  # (no glow of its own: given, all his plate shone cyan in game; only the cracks' marks glow)  # (painted plain, not rusting: the iron's rust made it brown leather)  # (its cracks lit, painted)
    "Helm": material("IoV_GrimrHelmFrosted", (0.38, 0.40, 0.43), 0.55, 0.5),
    "Wings": material("IoV_GrimrWingsFrosted", (0.55, 0.58, 0.61), 0.6, 0.4),
    "Belt": material("IoV_GrimrBeltLeather", (0.30, 0.23, 0.17), 0.85),
    "Chain": material("IoV_GrimrChainIron", (0.30, 0.31, 0.33), 0.6, 0.5),
    "Wolf": material("IoV_GrimrWolfWood", (0.58, 0.44, 0.28), 0.9),       # the little wooden wolf: the one warm thing on him
    "Tabs": material("IoV_GrimrTabsHide", (0.30, 0.27, 0.25), 0.9),  # (hide, held to 0.25 saturation: the sun turned leather orange)
    "Eyes": material("IoV_GrimrEyesWhite", (0.80, 0.82, 0.83), 0.4),  # (whites: the iris painted on, dark blue; pale blue, they were lost on his blue skin)  # (alive: no glow, a young man's eyes; lit, they read as a machine, Fable)
}
ZONES = ["Skin", "Face", "Tunic", "Trousers", "Boots"]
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
    if name == "Head" and c.z > 0.03 and 3.13 < c.y < hy(3.52) and abs(c.x) < 0.24:
        return "Face"
    if name in ("Head", "Neck"):
        return "Skin"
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
def outer(y, a, cz=0.0, far=2.0, t=None, miss=0.08):
    d = V((math.sin(a), 0.0, math.cos(a)))  # (0: his face's way, +z)
    hit = (t or tree).ray_cast(V((0.0, y, cz)) + d * far, -d, far)
    return far - hit[3] if hit[0] is not None else miss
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
def thicken(bm, thick):
    # a back face for each, thick in along each point's own normal, open edges closed (solidify spiked at folds)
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
def cone(base, d, L, r0, sides=4, flat=1.0, roll=0.0):
    # a tuft or an icicle: a cone from base along d
    bm = bmesh.new()
    d = V(d).normalized()
    u = d.cross(V((0, 1, 0)) if abs(d.y) < 0.9 else V((1, 0, 0))).normalized()
    w = d.cross(u)
    ring = [bm.verts.new(base + (u * math.cos(math.tau * i / sides + roll) + w * flat * math.sin(math.tau * i / sides + roll)) * r0) for i in range(sides)]
    tipv = bm.verts.new(base + d * L)
    for i in range(sides):
        bm.faces.new((ring[i], ring[(i + 1) % sides], tipv))
    bm.faces.new(list(reversed(ring)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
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
plate_top_tree = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder"})
rows = []
for k, y in enumerate((2.92, 2.78, 2.62, 2.45, 2.28)):  # (up under the ruff: no capelet over it now, a gap showed above it)  # (its top just under the fur's hem: higher, where his chest broadens to his shoulders, it stood out as a hat's brim)
    raw = [outer(y, -1.75 + 3.5 * i / N, t=(torso_tree if y < 2.55 else plate_top_tree)) for i in range(N + 1)]  # (its top over his shoulders' start: on his spine alone it was a narrow neck, a gap under the ruff)
    med = sorted(raw)[len(raw) // 2]
    raw = [min(r, med * 1.25) for r in raw]  # (an odd far measure dropped: one made a spike)
    rs = smooth_ring(raw, closed=False)
    rows.append([around(y, -1.75 + 3.5 * i / N, rs[i] + (0.05 if k < 4 else 0.012)) for i in range(N + 1)])  # (its last row in to his body: it stood out as a shelf, Fable)
plate = part("Breastplate", "Plate", slab(rows, 0.035), lambda p: body_w(p))
# (no plate behind: the fur covers his back, and the back plate stood up behind his neck in a spike)

# ---- his shoulders, his own (Fable's sixth review: the three capes were one design): no cape; a ruff of white wolf
# fur in tufts round his neck, highest behind his head; wide steel lames standing out on both shoulders; icicles ----
ruff_tree = tree_of_bones(TORSO | {"LeftShoulder", "RightShoulder"})
tufts, ice = [], []
for row, (y0, ln) in enumerate(((2.98, 0.22), (2.90, 0.17))):
    n_ = 24 - 2 * row
    for k in range(n_):
        a = math.tau * (k + 0.5 * row) / n_
        behind = 0.5 - 0.5 * math.cos(a)
        y = y0 + 0.10 * behind + 0.10 * math.sin(a) ** 2  # (over his shoulders' tops: under them only their tips came out)
        base = around(y, a, max(0.21, min(outer(y, a, -0.03, t=ruff_tree, miss=0.3), 0.45 - 0.17 * math.sin(a) ** 4) - 0.02) + (0.06 * smooth01((1.3 - abs(a if a < math.pi else a - math.tau)) / 0.4) if row else 0.0), -0.03)
        out_ = V((math.sin(a), 0.0, math.cos(a)))
        d = out_ * 0.8 + V((0, -0.45 + 0.22 * behind + 0.22 * math.sin(a) ** 2, 0)) + V((rnd.uniform(-0.15, 0.15), rnd.uniform(-0.1, 0.1), rnd.uniform(-0.15, 0.15)))
        tufts.append(cone(base, d, ln * rnd.uniform(0.8, 1.15), 0.085 + 0.02 * rnd.random(), sides=4, flat=0.55, roll=0.4))
        if row == 1 and k % 4 == 1:
            tip_ = base + d.normalized() * ln * 0.7
            ice.append(cone(tip_, (0, -1, 0), rnd.uniform(0.1, 0.18), 0.022, sides=4))
part("Ruff", "Ruff", merge(tufts), lambda p: lean(body_w(p), "Spine2", 0.7))
lames, ice_l = [], []
for sd in ("Left", "Right"):
    a0, b0 = J[sd + "Arm"], J[sd + "ForeArm"]
    ax = (b0 - a0).normalized()
    upp = (V((0, 1, 0)) - ax * ax.y).normalized()
    w = ax.cross(upp).normalized()
    deltoid = tree_of_bones({sd + "Shoulder", sd + "Arm"})
    Lr = (b0 - a0).length
    for k, (t0, t1) in enumerate(((-0.06, 0.2), (0.1, 0.34), (0.25, 0.48))):
        rows = []
        for rr, (tt, flare) in enumerate(((t0, 0.0), ((t0 + t1) / 2, 0.02), (t1, 0.05))):
            c = a0 + ax * Lr * tt
            row = []
            for i in range(13):
                ph = math.radians(-115 + 230 * i / 12)
                d = upp * math.cos(ph) + w * math.sin(ph)
                hit = deltoid.ray_cast(c + d * 0.7, -d, 0.7)
                r = min(0.7 - hit[3], 0.36) if hit[0] is not None else 0.24
                row.append(c + d * (r + 0.045 + 0.03 * k + flare))  # (close on his shoulder: further out, a gap showed under them)
            rows.append(row)
        lames.append(grid(rows, closed=False))
        if k == 2:
            for i in (3, 5, 7, 9):
                ice_l.append(cone(rows[-1][i] + V((0, -0.01, 0)), (0, -1, 0), rnd.uniform(0.12, 0.22), 0.025, sides=4))
part("Pauldrons", "Plate", merge(lames), lambda p: only(("Left" if p.x < 0 else "Right") + "Arm"), thick=0.03)
# a gorget round his neck, as the concept's: iron, standing out at its top, lower before his chin (his neck ran into the ruff)
gor = []
for y, off in ((2.95, 0.075), (3.00, 0.045), (3.055, 0.034), (3.10, 0.046), (3.108, 0.036)):
    ring = []
    for i in range(24):
        a = math.tau * i / 24
        yy = y - 0.022 * smooth01((0.9 - abs(a if a < math.pi else a - math.tau)) / 0.9) * smooth01((y - 2.95) / 0.1)
        ring.append(around(yy, a, 0.150 + off, -0.02))
    gor.append(ring)
part("Gorget", "Trim", grid(gor), lambda p: lean({idx["Neck"]: 1.0}, "Spine2", 0.6), thick=0.014)
part("Icicles", "Ice", merge(ice + ice_l), lambda p: only(("Left" if p.x < 0 else "Right") + "Arm") if abs(p.x) > 0.5 else lean(body_w(p), "Spine2", 0.7))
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

# ---- the helm: a dome of its own (not the head's shape: a can, Fable), a brow band and a nasal close to his face,
# its rim on his cheeks and a dark lining behind it (no gap); folded wings splayed back from a boss at each temple ----
# (2026-12-22, the user: "the piece of armour on his face looks bad": the nasal was a plank before his nose, joined to
# nothing, and the helm's front an upturned V. As the concept's now: a brow band following his brows, dipping to a short
# ridged nasal that lies on his nose; cheek plates down to his jaw; a ridge over the crown)
HN = 24
brow_y = hy(3.40)
rb = [outer(brow_y, math.tau * i / HN, 0.02) + 0.04 for i in range(HN)]
def rbase(a):
    q = (a % math.tau) / math.tau * HN
    i = int(q) % HN
    return rb[i] + (rb[(i + 1) % HN] - rb[i]) * (q - int(q))
PROFILE = ((hy(3.30), 1.0), (hy(3.38), 1.0), (hy(3.465), 0.99), (hy(3.55), 0.90), (hy(3.61), 0.72), (hy(3.655), 0.42), (hy(3.675), 0.2))
def frof(y):
    if y <= PROFILE[0][0]:
        return PROFILE[0][1]
    for (y0, f0), (y1, f1) in zip(PROFILE, PROFILE[1:]):
        if y <= y1:
            return f0 + (f1 - f0) * (y - y0) / (y1 - y0)
    return PROFILE[-1][1]
def helm_r(y, a):
    head_r = outer(y, a, 0.02, miss=0.0)
    r = max(rbase(a) * frof(y), head_r + 0.03)
    low = smooth01((brow_y + 0.02 - y) / 0.10) * smooth01((1.75 - abs(a)) / 0.35)  # (a cheek plate lies along his cheek)
    return r + (min(r, head_r + 0.034) - r) * low if head_r > 0.02 else r
CHEEK0, CHEEK1 = 0.84, 1.42  # (the cheek plate from .. to, radians from his face's way)
def edge_y(a):
    # the helm's lower edge: over his brows, dipping between them; down his cheeks to the jaw; level behind
    m = abs(a)
    if m <= CHEEK0:
        return EYE_Y + 0.066 + 0.014 * math.sin(math.pi * min(1.0, m / 0.8)) - 0.030 * (1.0 - smooth01(m / 0.26))
    if m <= CHEEK1:
        q = (m - CHEEK0 - 0.05) / (CHEEK1 - CHEEK0 - 0.05)
        return hy(3.225) + 0.075 * max(0.0, q) ** 1.6
    return hy(3.30) - 0.02 * smooth01((m - CHEEK1) / 0.5)
half = [0.0, 0.10, 0.20, 0.32, 0.46, 0.60, 0.73, CHEEK0, CHEEK0 + 0.05, 1.0, 1.12, 1.27, CHEEK1, 1.7, 2.0, 2.3, 2.6, 2.88]
angs = [-a for a in reversed(half[1:])] + half + [math.pi]
helm_rows = []
TOPY = hy(3.675)
for t in (0.0, 0.10, 0.22, 0.36, 0.52, 0.68, 0.82, 0.92, 1.0):
    row = []
    for a in angs:
        y = edge_y(a) + (TOPY - edge_y(a)) * t
        row.append(around(y, a, helm_r(y, a), 0.02))
    helm_rows.append(row)
bm = grid(helm_rows, closed=True)
cap = bm.verts.new((0.0, hy(3.685), 0.02))
bm.verts.ensure_lookup_table()
last = list(bm.verts)[-(len(angs) + 1):-1]
for i_ in range(len(last)):
    bm.faces.new((last[i_], last[(i_ + 1) % len(last)], cap))
part("Helm", "Helm", bm, lambda p: only("Head"), thick=0.028)
trims = []
# the brow band, raised, to behind the cheek plates' front edge
bandA = [-1.0 + 2.0 * i / 20 for i in range(21)]
def band_edge(a):
    return edge_y(max(-CHEEK0, min(CHEEK0, a)))
trims.append(grid([[around(band_edge(a) + dy, a, helm_r(max(band_edge(a) + dy, EYE_Y + 0.05), a) + off, 0.02) for a in bandA]
                   for dy, off in ((-0.006, 0.004), (0.004, 0.017), (0.036, 0.017), (0.046, 0.004))], closed=False))
# the ridge over his crown, from the band to the nape
def over(y, back, w, off):
    r = helm_r(y, math.pi if back else 0.0) + off
    return V((w, y + (off if y > hy(3.62) else 0.0), 0.02 + (-r if back else r)))
ys_ = [EYE_Y + 0.085, hy(3.50), hy(3.55), hy(3.61), hy(3.655), hy(3.675)]
ways = [(y, False) for y in ys_] + [(y, True) for y in reversed([hy(3.31), hy(3.42)] + ys_[1:])]
trims.append(grid([[over(y, b_, w, off) for w, off in ((-0.026, 0.002), (-0.012, 0.018), (0.012, 0.018), (0.026, 0.002))] for y, b_ in ways], closed=False))
# the nasal: out of the band's dip, narrowing down his nose's bridge, ridged, its end a blunt point above the tip
def skin_z(x, y):
    hit = tree.ray_cast(V((x, y, 1.5)), V((0, 0, -1)), 2.0)
    return hit[0].z if hit[0] is not None else 0.25
nas = []
band_z = 0.02 + helm_r(EYE_Y + 0.05, 0.0) + 0.021
for dy, w, k_ in ((0.080, 0.052, 1.0), (0.050, 0.044, 1.0), (0.030, 0.031, 0.92), (0.008, 0.023, 0.62), (-0.014, 0.020, 0.32), (-0.040, 0.021, 0.08), (-0.058, 0.013, 0.0), (-0.070, 0.003, 0.0)):
    y = EYE_Y + dy  # (k_: how far still at the band's depth: it comes down off the band to the nose in one line)
    mid = skin_z(0.0, y) + 0.016
    mid = max(mid, mid + (band_z - mid) * k_)
    nas.append([V((q * w, y, max(skin_z(q * w, y) + 0.004, mid - 0.014 * abs(q)))) for q in (-1.0, -0.45, 0.0, 0.45, 1.0)])
trims.append(grid(nas, closed=False))
part("HelmTrim", "Trim", merge(trims), lambda p: only("Head"), thick=0.012)
wings = []
for s in (-1, 1):
    root = V((s * (outer(hy(3.47), s * math.pi / 2, 0.02) + 0.06), hy(3.47), -0.02))
    wings.append(cone(root + V((-s * 0.02, 0, 0)), (s, 0, 0), 0.06, 0.05, sides=6))  # (the boss at his temple)
    for k in range(5):
        base = root + V((s * 0.02, -0.025 * k, -0.035 * k))
        tipp = base + V((s * (0.10 + 0.05 * k), 0.22 - 0.025 * k, -0.25 - 0.05 * k))
        wings.append(flat_tube([tuple(base), tuple(base.lerp(tipp, 0.5) + V((s * 0.02, 0.01, 0))), tuple(tipp)], [0.05, 0.07, 0.012], normal=(0, 0.6, 0.8), sides=4))
part("Wings", "Wings", merge(wings), lambda p: only("Head"))

# ---- the eyes: a young man's, large, alive (no glow), set under the brow ----
EYE_X = 0.090
eyes, eyelids, irises, pupils = [], [], [], []
def surf_z(x, y):
    hit = tree.ray_cast(V((x, y, 1.5)), V((0, 0, -1)), 2.0)
    return hit[0].z if hit[0] is not None else 0.25
MAT["Brows"] = material("IoV_GrimrBrowsRime", (0.44, 0.46, 0.48), 1.0)  # (ash fair, rimed; painted white they were lamps under his helm)
for s in (-1, 1):
    hit = tree.ray_cast(V((s * EYE_X, EYE_Y, 1.5)), V((0, 0, -1)), 2.0)
    zf = hit[0].z if hit[0] is not None else 0.25
    e = bmesh.new()
    bmesh.ops.create_icosphere(e, subdivisions=2, radius=0.031)
    bmesh.ops.scale(e, vec=(1.0, 0.66, 0.70), verts=e.verts)
    bmesh.ops.translate(e, vec=(s * EYE_X, EYE_Y, zf - 0.0155), verts=e.verts)  # (deep in the socket: they stood out like marbles)
    eyelids.append(lids(V((s * EYE_X, EYE_Y, zf - 0.0155)), (0.031, 0.0205, 0.0217), s * 0.10, 1, upper=0.14, lower=-0.5, grow=1.17))
    for lot, r, out_ in ((irises, 0.0125, 0.0008), (pupils, 0.0056, 0.0016)):  # (shapes: painted, an iris was three pixels)
        d_ = bmesh.new()
        bmesh.ops.create_icosphere(d_, subdivisions=2, radius=r)
        bmesh.ops.scale(d_, vec=(1.0, 1.0, 0.30), verts=d_.verts)
        bmesh.ops.translate(d_, vec=(s * (EYE_X - 0.001), EYE_Y - 0.001, zf - 0.0155 + 0.0217 - r * 0.30 + out_ + 0.0004), verts=d_.verts)
        lot.append(d_)
    eyes.append(e)
EYE_Z = zf
part("Eyes", "Eyes", merge(eyes), lambda p: only("Head"))
MAT["Iris"] = material("IoV_GrimrIris", (0.24, 0.36, 0.47), 0.6)
MAT["Pupil"] = material("IoV_GrimrPupil", (0.07, 0.08, 0.10), 0.6)
part("Iris", "Iris", merge(irises), lambda p: only("Head"))
part("Pupil", "Pupil", merge(pupils), lambda p: only("Head"))
part("Lids", "Face", merge(eyelids), lambda p: only("Head"))
part("Brows", "Brows", merge(brows(surf_z, 1, EYE_X, EYE_Y, 0.050, 0.030, 0.018, 0.0125, rnd)), lambda p: only("Head"))
# (no beard: he is young; a jaw shadow and rime are painted)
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
WA, WK = -0.6, 3.4  # (a little bigger again, and lower against the dark trousers: a khaki smudge on the tabs, Fable's seventh review)  # (front left, 1.6 times as big: a 20-pixel smudge before, Fable)
knot = around(belt_lo + 0.01, WA, outer(belt_lo + 0.01, WA, t=hips_tree) + 0.05)
out_dir = V((math.sin(WA), 0.0, math.cos(WA)))
along = V((math.cos(WA), 0.0, -math.sin(WA)))  # (its length across his hip: side on to who stands before him)
wolf_at = knot + out_dir * 0.17 + V((0, -0.36, 0))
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

# his face a part of its own: its own picture density, flat shaded (models/_face.py)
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

# the body under the plates and the fur always covered: drawn in under them (it came through them in a pose), the neck kept.
# (taken away till 2026-12-22: between the fur, the breastplate and the lames one saw right through him, the user)
bm = bmesh.new()
bm.from_mesh(body)
tunic = ZONES.index("Tunic")
hidden = [f for f in bm.faces if f.material_index == tunic and 2.34 < f.calc_center_median().y < 2.98 and abs(f.calc_center_median().x) < 0.55 and f.calc_center_median().z > -0.05]  # (front only: with no plate behind, his back was a hole, the user saw)
bm.normal_update()
under = set(hidden)
sunk = [(v, v.normal.copy()) for v in bm.verts if v.link_faces and all(f in under for f in v.link_faces)]
for v, n_ in sunk:
    v.co -= n_ * 0.06
print("IoV body points drawn in under the plates:", len(sunk))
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
o_ = bpy.data.objects.get("Face")
if o_ is not None:
    for p_ in o_.data.polygons:
        p_.use_smooth = False  # (planes catch the light flat)
glow = (0.27, 0.45, 0.60)  # (dimmer: at 0.45/0.75/1.0 the crack bloomed into a cyan blob and hid its line, Fable's seventh review)
marks = []
def fz(x, y):
    hit = tree.ray_cast(V((x, y, 1.5)), V((0, 0, -1)), 2.0)
    return hit[0].z if hit[0] is not None else 0.2
def on_plate(x, y):
    return tuple(around(y, math.atan2(x, 0.4), outer(y, math.atan2(x, 0.4), t=torso_tree) + 0.1))
# the breastplate's cracks: one main crack from his heart, three branches, each half its parent's width, lit near the
# root and dim at the ends; frost bloomed round the root (Fable: a clean rune read as a logo)
def crack(path_, w):
    pts3 = [on_plate(x, y) for x, y in path_]
    half = max(2, len(pts3) // 2 + 1)
    marks.append(stroke(pts3[:half], w, (0.55, 0.80, 0.95), part="Plate", depth=0.2, outline=False, glow=glow, min_texels=2.0))
    marks.append(stroke(pts3[half - 1:], w * 0.7, (0.42, 0.56, 0.66), part="Plate", depth=0.2, outline=False, min_texels=1.5))
crack(((0.04, 2.62), (0.0, 2.56), (0.05, 2.49), (0.02, 2.42), (0.08, 2.35)), 0.032)
crack(((0.0, 2.56), (-0.1, 2.53), (-0.2, 2.47), (-0.26, 2.4)), 0.018)
crack(((0.05, 2.49), (0.15, 2.5), (0.24, 2.44)), 0.016)
crack(((0.04, 2.62), (0.12, 2.68), (0.2, 2.7)), 0.016)
marks.append(patch(on_plate(0.03, 2.58), 0.18, (0.60, 0.66, 0.72), 0.55, part="Plate"))
marks.append(dots(on_plate(0.0, 2.5), 0.5, 14, 0.025, (0.55, 0.57, 0.60), part="Plate"))
marks.append(patch((0.0, hy(3.64), 0.0), 0.08, (0.64, 0.68, 0.72), 0.5, part="Helm"))
# the face at its own density: a young man's; large eyes with a dark pupil and a dark upper lid, light brows with rime,
# a short nose lit down its bridge, smooth cheeks, a set mouth; a jaw shadow and rime where a beard would be
F = "Face"
for s in (-1, 1):
    marks.append(patch((s * EYE_X, EYE_Y, fz(s * EYE_X, EYE_Y)), 0.05, (0.36, 0.38, 0.41), 0.5, part=F))
    marks.append(patch((s * 0.12, EYE_Y - 0.08, fz(s * 0.12, EYE_Y - 0.08)), 0.05, (0.55, 0.58, 0.60), 0.18, part=F))
marks.append(patch((0.0, EYE_Y - 0.12, fz(0.0, EYE_Y - 0.12)), 0.022, (0.38, 0.39, 0.41), 0.3, part=F))
marks.append(patch((0.0, EYE_Y - 0.196, fz(0.0, EYE_Y - 0.196)), 0.055, (0.47, 0.42, 0.43), 0.45, part=F))  # (his lips; their shape is modelled)
marks.append(stroke([(-0.044, EYE_Y - 0.199, fz(-0.044, EYE_Y - 0.199)), (0.0, EYE_Y - 0.194, fz(0.0, EYE_Y - 0.194)), (0.044, EYE_Y - 0.199, fz(0.044, EYE_Y - 0.199))], 0.005, (0.36, 0.35, 0.37), part=F, depth=0.15, outline=False, min_texels=0.9))  # (a thin set mouth: thick, it was a blue bar)
marks.append(patch((0.0, EYE_Y - 0.33, fz(0.0, EYE_Y - 0.33)), 0.12, (0.40, 0.44, 0.48), 0.5, part=F))
# the boots' straps crossed, the tabs' fur trim, the belt
for k in range(4):
    marks.append(band((1, 1, 0), 0.18 + 0.13 * k, 0.21 + 0.13 * k, (0.24, 0.20, 0.16), part="Boots"))
    marks.append(band((-1, 1, 0), 0.24 + 0.13 * k, 0.27 + 0.13 * k, (0.24, 0.20, 0.16), part="Boots"))
marks.append(band((0, 1, 0), 1.18, 1.30, (0.70, 0.70, 0.67), part="Tabs"))
marks.append(band((0, 1, 0), belt_lo + 0.015, belt_lo + 0.03, (0.40, 0.34, 0.28), part="Belt"))
paint(out, "grimr", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.8, density=0.160, grains={"Ruff": 1.4, "Fur": 1.4, "Face": 0.5}, grain_cap=(0.08, 0.035), densities={"Face": 2.8, "Lids": 2.5, "Eyes": 2.5, "Iris": 2.5, "Pupil": 2.5})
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
