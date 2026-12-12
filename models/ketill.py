# Ketill, the drowned Brim captain: his own body (the user's choice, 2026-12-12, "path 2": no one should know the
# Elite Draugr in him), made on the Elite Draugr's skeleton so its animations and its fight still work. A broad,
# heavy sea captain, upright where the draugr is hunched: thick neck and shoulders, a barrel chest, heavy arms, a
# seaman's boots. First the bare body (proved in the game's poses beside the draugr, the user's OK before the
# rest); his mantle, shoulder plate, chain, pouches and sword come after, and the paint.
# Its skeleton and its body mesh's space: models/_creature.py (the rig dump). Built as a skeleton of points with a
# thickness each (Blender's skin modifier), smoothed, shaped, then bound to the draugr's bones by Blender's own
# weighting (bone heat) on segments laid along them.
#   blender --background --factory-startup --python models/ketill.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _creature import Rig, norm4, write_skin
import bpy, bmesh
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

out = begin()
rig = Rig("IoV_Ketill", "Cube.001")

def joint(name):
    return rig.bone_world(rig.index[name]).to_translation()

def end(name):
    # a bone's end (its "_end" node), in the bind pose's space (the dump's nodes stand where the prefab has them,
    # moved off the bind pose by the armature's offset: taken back by the bone's own)
    b = rig.index[name]
    return joint(name) + (rig.node(name + "_end") - rig.at[name])

# the skeleton's joints in the bind pose (y up, metres; he faces -z)
J = {n: joint(n) for n in rig.bones}
J["Head_end"] = end("Head")
for s in ("Left", "Right"):
    J[s + "Hand_end"] = end(s + "Hand")
    J[s + "Foot_end"] = end(s + "Foot")

# ---- the skeleton of points, each with its thickness (x across, z front to back) ----
pts, rad, edges = [], [], []
def pt(p, r, link=None):
    pts.append(Vector(p))
    rad.append(r if isinstance(r, tuple) else (r, r))
    if link is not None:
        edges.append((link, len(pts) - 1))
    return len(pts) - 1

def chain(start, points):
    last = start
    for p, r in points:
        last = pt(p, r, last)
    return last

V = Vector
# the held sword's grip, as the game holds it (measured in the game, BossTour's "grip": its line in the body mesh's
# space, through the right hand's bone): its middle, its way (towards the guard), and how big the sword's metre is here
# (the sword isn't scaled with him: his 1.3 isn't its)
_g0 = rig.to_root @ V((-0.007027945, -2.379793e-07, 0.0112463))
_g1 = rig.to_root @ V((-0.00702785, 0.000640323, 0.01124625))
GRIP, GRIP_WAY, SWORD_M = _g0, (_g1 - _g0).normalized(), (_g1 - _g0).length / 0.1
# (the skin modifier's hulls break with the torso any thicker: a gap opened across the chest; its bulk comes after,
# swelled out along the skin)
crotch = pt((0.0, 1.10, 0.01), 0.16)
spine = chain(crotch, [((0.0, 1.22, 0.0), 0.24), ((0.0, 1.40, -0.02), 0.25), ((0.0, 1.58, -0.02), 0.27), ((0.0, 1.76, 0.0), 0.28)])
top = pt((0.0, 1.90, 0.02), 0.22, spine)
# (the head a little bigger than a man's of his build would be: from behind, in the game, it looked small on the
# shoulders, an ape's)
neck = chain(top, [((0.0, 2.02, 0.0), 0.11), ((0.0, 2.15, -0.03), 0.14), ((0.0, 2.28, -0.01), 0.16), ((0.0, 2.39, 0.0), 0.12)])
for s in (1, -1):
    side = "Left" if s > 0 else "Right"
    sh, el, wr, he = J[side + "Arm"], J[side + "ForeArm"], J[side + "Hand"], J[side + "Hand_end"]
    clav = pt((s * 0.17, 1.93, 0.02), 0.15, top)
    shoulder = pt(sh, 0.15, clav)
    wrist = chain(shoulder, [(sh.lerp(el, 0.5), 0.125), (el, 0.10), (el.lerp(wr, 0.45), 0.11), (wr, 0.075)])
    # the palms only: the fingers are modelled apart below (a mitten before, the user saw; the right one a fist round the
    # sword's grip, which runs through the palm)
    if s < 0:
        pt(GRIP, 0.05, wrist)
    else:
        pt(wr.lerp(he, 0.5), 0.05, wrist)
    hip, knee, ankle, toe = J[side + "UpLeg"], J[side + "Leg"], J[side + "Foot"], J[side + "Foot_end"]
    h = pt((s * 0.15, 1.15, 0.0), 0.17, crotch)
    a = chain(h, [(hip.lerp(knee, 0.35) + V((0, 0, -0.01)), 0.15), (knee, 0.12), (knee.lerp(ankle, 0.30) + V((0, 0, 0.02)), 0.125), (knee.lerp(ankle, 0.72), 0.11), (ankle + V((0, 0.02, 0)), 0.10)])
    chain(a, [((ankle.x, 0.05, -0.10), 0.095), ((ankle.x, 0.05, toe.z - 0.03), 0.075)])
    pt((ankle.x, 0.07, 0.06), 0.08, a)

me = bpy.data.meshes.new("KetillSkeleton")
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

# ---- shaped: the torso not round but broad and deep as a man's, the head narrower than it is long ----
def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

# the head finer first (its face is shaped below): its faces cut in four
bm = bmesh.new()
bm.from_mesh(body)
head_edges = [e for e in bm.edges if all(v.co.y > 2.05 for v in e.verts)]
bmesh.ops.subdivide_edges(bm, edges=head_edges, cuts=1, use_grid_fill=True, smooth=1.0)
bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
bm.to_mesh(body)
bm.free()

for v in body.vertices:
    p = v.co
    torso = smooth01((p.y - 1.02) / 0.12) * smooth01((2.0 - p.y) / 0.1) * smooth01((0.36 - abs(p.x)) / 0.12)
    p.z *= 1.0 - 0.16 * torso
    head = smooth01((p.y - 2.08) / 0.06)
    p.x *= 1.0 - 0.10 * head

# muscle and the face: soft swellings (an ellipsoid each: its middle, its reach x y z, how far, which way: a
# direction, or None along the skin's own normal)
body.update()
normals = [v.normal.copy() for v in body.vertices]
FRONT, UP, BACK = V((0, 0, -1)), V((0, 1, 0)), V((0, 0, 1))
swell = []
def bump(c, r, amount, way=None, mirror=True):
    swell.append((V(c), V(r), amount, way))
    if mirror and abs(c[0]) > 1e-4:
        swell.append((V((-c[0], c[1], c[2])), V(r), amount, V((-way.x, way.y, way.z)) if way is not None else None))
# the torso: a barrel chest, heavy pectorals, the trapezius up into the neck, deltoids, the shoulder blades, a solid belly,
# the seat
bump((0.12, 1.77, -0.20), (0.12, 0.08, 0.08), 0.035)
bump((0.0, 1.62, -0.22), (0.16, 0.12, 0.1), 0.02, FRONT)
bump((0.14, 1.99, 0.03), (0.11, 0.06, 0.11), 0.05, UP)
bump((J["LeftArm"].x + 0.01, J["LeftArm"].y + 0.05, 0.0), (0.12, 0.1, 0.12), 0.05)
bump((0.26, 1.95, 0.0), (0.1, 0.06, 0.12), 0.03, UP)  # (the shoulders square, not sloping)
bump((0.13, 1.78, 0.20), (0.1, 0.11, 0.08), 0.022)
bump((0.0, 1.40, -0.22), (0.2, 0.14, 0.12), 0.03, FRONT)
bump((0.10, 1.13, 0.17), (0.1, 0.09, 0.09), 0.035, BACK)
bump((0.24, 1.20, 0.0), (0.07, 0.12, 0.14), 0.03, V((1, 0, 0)))  # (the hips filled out: the torso narrowed to them like an egg)
# the arms: biceps, the forearm thick (a bracer goes on it), the calves
for s in (1,):
    sh, el, wr = J["LeftArm"], J["LeftForeArm"], J["LeftHand"]
    bump(tuple(sh.lerp(el, 0.5) + V((0, 0.02, -0.05))), (0.07, 0.07, 0.06), 0.025)
    bump(tuple(el.lerp(wr, 0.3) + V((0, 0.0, -0.03))), (0.07, 0.07, 0.07), 0.015)
    kn, an = J["LeftLeg"], J["LeftFoot"]
    up = J["LeftUpLeg"]
    bump(tuple(up.lerp(kn, 0.45) + V((0.0, 0.0, -0.10))), (0.08, 0.16, 0.06), 0.025)  # (the thigh's front and outside)
    bump(tuple(up.lerp(kn, 0.35) + V((0.10, 0.0, 0.0))), (0.06, 0.16, 0.08), 0.02)
    bump(tuple(kn.lerp(an, 0.28) + V((0, 0, 0.09))), (0.07, 0.1, 0.06), 0.03, BACK)
    # the boots' tops: a turned-down cuff round the shin
    for a in range(12):
        t = math.tau * a / 12
        c = kn.lerp(an, 0.12) + V((math.sin(t) * 0.12, 0.0, math.cos(t) * 0.12))
        bump(tuple(c), (0.06, 0.03, 0.06), 0.022)
    bump(tuple(kn + V((0, 0.01, -0.09))), (0.06, 0.06, 0.05), 0.015)  # (the knee)
# the face (he faces -z): a heavy brow, deep sockets, a broken nose, cheekbones; a full beard down onto the chest
bump((0.0, 2.315, -0.14), (0.085, 0.022, 0.05), 0.025, FRONT, mirror=False)
bump((0.045, 2.29, -0.14), (0.026, 0.016, 0.04), -0.018, FRONT)
bump((0.0, 2.245, -0.15), (0.017, 0.04, 0.05), 0.04, FRONT, mirror=False)
bump((0.0, 2.215, -0.165), (0.022, 0.015, 0.04), 0.012, FRONT, mirror=False)
bump((0.068, 2.26, -0.11), (0.03, 0.02, 0.04), 0.012)
bump((0.062, 2.205, -0.12), (0.028, 0.028, 0.04), -0.012)  # (the cheeks sunk under the cheekbones: drowned, gaunt)
bump((0.0, 2.13, -0.11), (0.10, 0.08, 0.08), 0.06, V((0, -0.35, -0.94)), mirror=False)
bump((0.075, 2.17, -0.09), (0.05, 0.06, 0.06), 0.03, V((0.5, -0.2, -0.84)))
bump((0.0, 2.045, -0.17), (0.07, 0.06, 0.06), 0.035, V((0, -0.6, -0.8)), mirror=False)
for i, v in enumerate(body.vertices):
    p = v.co.copy()
    # the torso's bulk, out along the skin (broad across, not deep: less at the sides' front and back)
    torso = smooth01((p.y - 1.05) / 0.15) * smooth01((1.97 - p.y) / 0.12) * smooth01((0.36 - abs(p.x)) / 0.1)
    chest = 0.025 + 0.04 * smooth01((p.y - 1.35) / 0.4)  # (broad above, a seaman's solid waist below)
    move = normals[i] * chest * torso * (0.6 + 0.4 * abs(normals[i].x))
    for c, r, amount, way in swell:
        d = V(((p.x - c.x) / r.x, (p.y - c.y) / r.y, (p.z - c.z) / r.z)).length_squared
        if d < 9.0:
            move += (way if way is not None else normals[i]) * amount * math.exp(-d)
    v.co = p + move
# the boots: a flat sole and a longer toe (round balls before, the user saw)
for v in body.vertices:
    p = v.co
    if abs(p.x) > 0.04 and p.y < 0.075:
        p.y = 0.035 + (p.y - 0.035) * 0.15 if p.y < 0.035 else p.y  # (flat under)
        if p.z < -0.08:
            p.z -= 0.025 * smooth01((-0.08 - p.z) / 0.08)  # (the toe drawn out)

# his materials (Fable's boss method: saturation at most 0.4, values 0.15-0.75, one accent hue: the amber shard's
# alone; the family's sea-grey, iron, rope and leather; the Brim knot band). A part a material each, in the skin.
MAT = {
    "Skin": material("IoV_KetillSkin", (0.50, 0.52, 0.42), 0.85),           # grey-green, drowned
    "Beard": material("IoV_KetillBeardFur", (0.36, 0.33, 0.27), 1.0),
    "Tunic": material("IoV_KetillTunicWool", (0.24, 0.33, 0.30), 0.95),     # the sea-green tunic
    "Trousers": material("IoV_KetillTrousersWool", (0.31, 0.32, 0.29), 0.95),
    "Boots": material("IoV_KetillBootsLeather", (0.36, 0.29, 0.22), 0.85),
    "Bracers": material("IoV_KetillBracersLeather", (0.31, 0.25, 0.19), 0.85),
    "Mantle": material("IoV_KetillMantleCanvas", (0.66, 0.615, 0.505), 1.0),  # torn bone-white sailcloth
    "Plate": material("IoV_KetillPlateIron", (0.34, 0.33, 0.31), 0.6, 0.45),  # (dark iron, rust painted on: all rust, it read as a stain on the mantle, the user saw)
    "Chain": material("IoV_KetillChainIron", (0.30, 0.27, 0.24), 0.7, 0.4),
    "Shard": material("IoV_KetillShardAmber", (0.85, 0.52, 0.20), 0.3, 0.0, (1.0, 0.55, 0.15)),
    "Belt": material("IoV_KetillBeltLeather", (0.28, 0.22, 0.17), 0.85),
    "Buckle": material("IoV_KetillBuckleIron", (0.33, 0.29, 0.26), 0.7, 0.4),
    "Pouch": material("IoV_KetillPouchLeather", (0.38, 0.31, 0.23), 0.9),
    "Tabs": material("IoV_KetillTabsWool", (0.22, 0.32, 0.28), 0.95),
}
ZONES = ["Skin", "Beard", "Tunic", "Trousers", "Boots", "Bracers"]
for z in ZONES:
    body.materials.append(MAT[z])
for p in body.polygons:
    p.use_smooth = True

# ---- the draugr's bones as segments to weigh by (Blender's armature: only for the weights, never exported) ----
arm_data = bpy.data.armatures.new("Rig")
arm = bpy.data.objects.new("Rig", arm_data)
scene().collection.objects.link(arm)
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="EDIT")
SEG = {"Spine0": (V((0, 1.12, 0)), J["Spine1"]), "Spine1": (J["Spine1"], J["Spine2"]), "Spine2": (J["Spine2"], J["Head"]),
       "Head": (J["Head"], J["Head_end"])}
for s in ("Left", "Right"):
    SEG[s + "Shoulder"] = (J[s + "Shoulder"].lerp(J[s + "Arm"], 0.2), J[s + "Arm"])
    SEG[s + "Arm"] = (J[s + "Arm"], J[s + "ForeArm"])
    SEG[s + "ForeArm"] = (J[s + "ForeArm"], J[s + "Hand"])
    SEG[s + "Hand"] = (J[s + "Hand"], J[s + "Hand_end"])
    SEG[s + "UpLeg"] = (J[s + "UpLeg"], J[s + "Leg"])
    SEG[s + "Leg"] = (J[s + "Leg"], J[s + "Foot"])
    SEG[s + "Foot"] = (J[s + "Foot"], J[s + "Foot_end"])
for name, (h, t) in SEG.items():
    eb = arm_data.edit_bones.new(name)
    eb.head, eb.tail = h, t
for name in SEG:  # (the draugr's own hierarchy, for the posed proof; a bone whose parent isn't here hangs free)
    up = rig.parent[rig.index[name]]
    if up in SEG:
        arm_data.edit_bones[name].parent = arm_data.edit_bones[up]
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
        # (each side its own side's bones: the heat crossed the gap between the boots, and a bent leg's foot pulled the
        # other boot out in a sheet, the posed proof)
        if v.co.x > 0.04 and name.startswith("Right") or v.co.x < -0.04 and name.startswith("Left"):
            continue
        if g.weight > 0 and name in rig.index:
            sums[rig.index[name]] = g.weight
    if not sums:
        sums = {rig.index["Spine0"]: 1.0}
    weights.append(norm4(sums))
print("IoV weights: points with none from the heat:", sum(1 for v in body.vertices if not v.groups))
# (the groups made what is written: the posed proof below shows the very weights the game gets)
for vg in list(ob.vertex_groups):
    ob.vertex_groups.remove(vg)
made = {}
for i, w in enumerate(weights):
    for b, x in w:
        if x > 0:
            name = rig.bones[b]
            if name not in made:
                made[name] = ob.vertex_groups.new(name=name)
            made[name].add([i], x, "REPLACE")

# ---- the body's zones (painted, not modelled: the tunic, the trousers, the boots, the bracers, the beard, the skin),
# by the bone each face leans on most and where it is ----
idx = {n: i for i, n in enumerate(rig.bones)}
kn_cuff = J["LeftLeg"].lerp(J["LeftFoot"], 0.12).y + 0.035  # (the boots' turned-down cuffs: modelled, the boots from there)
def zone(poly):
    c = sum((body.vertices[v].co for v in poly.vertices), V((0, 0, 0))) / len(poly.vertices)
    sums = {}
    for v in poly.vertices:
        for b, x in weights[v]:
            sums[b] = sums.get(b, 0.0) + x
    name = rig.bones[max(sums, key=sums.get)]
    if name == "Head" or (name == "Spine2" and c.y > 1.99 and abs(c.x) < 0.14):
        top = 2.215 - 0.9 * max(0.0, abs(c.x) - 0.035)  # (moustache and chin, lower along the jaw: not a mask)
        return "Beard" if (2.0 < c.y < top and c.z < -0.035) or (c.y < 2.06 and c.z < -0.09) else "Skin"
    if name.endswith("Hand"):
        return "Skin"
    if name.endswith("ForeArm"):
        s = "Left" if name.startswith("Left") else "Right"
        a, b = J[s + "ForeArm"], J[s + "Hand"]
        t = (c - a).dot(b - a) / (b - a).length_squared
        return "Bracers" if t > 0.18 else "Tunic"
    if name.endswith("Foot"):
        return "Boots"
    if name.endswith("Leg") and not name.endswith("UpLeg"):
        return "Boots" if c.y < kn_cuff else "Trousers"
    if name.endswith("UpLeg") or name == "Spine0":
        return "Tunic" if c.y > 1.0 else "Trousers"
    return "Tunic"
for p in body.polygons:
    p.material_index = ZONES.index(zone(p))
print("IoV zones:", {z: sum(1 for p in body.polygons if p.material_index == i) for i, z in enumerate(ZONES)})

# ---- what is measured on our own body: its surface (outermost from a line, nearest from a point) and its weights there ----
body.calc_loop_triangles()
tris = [tuple(lt.vertices) for lt in body.loop_triangles]
verts = [v.co.copy() for v in body.vertices]
tree = BVHTree.FromPolygons([tuple(p) for p in verts], tris)

def body_w(p):
    # the weights of our body right under p: its nearest surface point's triangle, mixed as p lies on it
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
    # two weight sums, k of the way from a to b
    out = {}
    for d, f in ((a, 1.0 - k), (b, k)):
        t = sum(d.values()) or 1.0
        for bone, w in d.items():
            out[bone] = out.get(bone, 0.0) + w / t * f
    return out

def lean(d, bone, k):
    return mix(d, {idx[bone]: 1.0}, k)

def outer(y, a, cz=0.0, far=1.4, t=None):
    # how far out our body reaches from the up line through (0, y, cz), the way a (0 = his face's way, -z; +a towards +x)
    d = V((math.sin(a), 0.0, -math.cos(a)))
    hit = (t or tree).ray_cast(V((0.0, y, cz)) + d * far, -d, far)
    return far - hit[3] if hit[0] is not None else 0.05

def clear(p, gap, t=None):
    # p out along the surface's own normal if it lies within gap of it (a cloth's points over a sloping shoulder: a ring
    # measured level stood inside it there, the tunic showing through in green ovals)
    near, normal, index, dist = (t or tree).find_nearest(p)
    if near is None:
        return p
    h = (p - near).dot(normal)
    return p + normal * (gap - h) if h < gap else p

def around(y, a, r, cz=0.0):
    return V((math.sin(a) * r, y, cz - math.cos(a) * r))

def smooth_ring(rs, closed=True, passes=2):
    for _ in range(passes):
        n = len(rs)
        rs = [max(rs[i], (rs[(i - 1) % n if closed else max(i - 1, 0)] + 2 * rs[i] + rs[(i + 1) % n if closed else min(i + 1, n - 1)]) / 4) for i in range(n)]
    return rs

part_w = {}   # object name -> [weights of each of its points]
def part(name, mat, bm, weigh, thick=None):
    # a modelled part: its faces outwards (thick: a cloth given its thickness, both sides drawn), its weights
    if thick:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thick)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = link(name, bm, MAT[mat])
    part_w[name] = [norm4(weigh(v.co.copy())) for v in o.data.vertices]
    return o

def grid(rings, closed=True):
    # quads between rings of points (each the same count)
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    for r0, r1 in zip(vs, vs[1:]):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    return bm

import random
rnd = random.Random(5)

# ---- the mantle: a hooded capelet of torn bone-white sailcloth over the shoulders, to the chest before and behind,
# lower over the upper arms; its hem torn; the Brim knot band painted along it ----
N = 48
mantle_y = [1.995, 1.96, 1.91, 1.85, 1.79, 1.73]
rings, last_r = [], None
for k, y in enumerate(mantle_y):
    rs = smooth_ring([outer(y, math.tau * i / N, 0.01) for i in range(N)])
    off = 0.045 + 0.012 * k  # (further off at the top: in the game's idle the shoulders rose through it)
    # (its sides fall lower over the arms, row by row: level, it read as a rigid lampshade, Fable's fifth review)
    drop = [0.05 * max(0, k - 1) / 4.0 * abs(math.sin(math.tau * i / N)) ** 1.5 for i in range(N)]
    rings.append([clear(around(y - drop[i], math.tau * i / N, rs[i] + off, 0.01), off + 0.012) for i in range(N)])
hem = []
for i in range(N):
    a = math.tau * i / N
    side = abs(math.sin(a))
    y = 1.66 - 0.10 * side - (rnd.uniform(0.03, 0.075) if i % 2 else rnd.uniform(0.0, 0.015))  # (torn: every other point cut short, unevenly)
    hem.append(around(y, a, outer(y, a, 0.01) + 0.075, 0.01))
# (the hem's radius at least the ring's above it: hanging, not drawn in)
hem = [h if (h - V((0, h.y, 0.01))).length >= (rings[-1][i] - V((0, rings[-1][i].y, 0.01))).length else around(h.y, math.tau * i / N, (rings[-1][i] - V((0, rings[-1][i].y, 0.01))).length + 0.01, 0.01) for i, h in enumerate(hem)]
rings.append(hem)
band_pts = [rings[-2][i].lerp(hem[i], 0.35) for i in range(N)]  # (where the knot band runs, just above the tears)
# (over the arms it leans to the chest: in the swing it crumpled into spikes at the shoulder, Fable's fifth review)
mantle = part("Mantle", "Mantle", grid(rings), lambda p: lean(body_w(p), "Spine2", 0.3 * smooth01((abs(p.x) - 0.2) / 0.15)), thick=0.014)

# the hood: over the head, loose, open before the face, its peak drooping back
hood_rings = []
for y, opening, off in ((1.93, 0.40, 0.095), (1.97, 0.44, 0.075), (2.04, 0.55, 0.06), (2.12, 0.78, 0.055), (2.20, 0.86, 0.055), (2.28, 0.84, 0.055), (2.36, 0.70, 0.06), (2.43, 0.45, 0.05), (2.48, 0.25, 0.04)):  # (a ring more under the peak: its fan stretched the picture in streaks)
    M = 22
    row = []
    for i in range(M + 1):
        a = opening + (math.tau - 2 * opening) * i / M
        row.append(clear(around(y, a, outer(y, a, 0.0) + off, 0.0), off))
    hood_rings.append(row)
bm = grid(hood_rings, closed=False)
peak = bm.verts.new((0.0, 2.535, 0.06))
bm.verts.ensure_lookup_table()
top_row = list(bm.verts)[-(23 + 1):-1]
for a_, b_ in zip(top_row, top_row[1:]):
    bm.faces.new((a_, b_, peak))
hood = part("Hood", "Mantle", bm, lambda p: lean(body_w(p), "Head", smooth01((p.y - 1.97) / 0.09)), thick=0.014)

def tree_of(objs):
    vs, fs = [], []
    for o in objs:
        me = o.data
        me.calc_loop_triangles()
        base = len(vs)
        vs += [v.co.copy() for v in me.vertices]
        fs += [tuple(base + i for i in lt.vertices) for lt in me.loop_triangles]
    return BVHTree.FromPolygons([tuple(p) for p in vs], fs)
worn = tree_of([ob, mantle, hood])  # (him as dressed: what goes over the mantle sits on it)

# ---- the beard: one mass on the jaw and chin, its top along the jaw line (up to the nose it was a bandana), hanging
# below the chin with some body, its end ragged as the mantle's hem (a wedge of it was a beak, locks of it were fangs:
# the user's pictures, 2026-12-12), on the head ----
cols = 13
def beard_y(c, t_, r_):
    a = -1.1 + 2.2 * c / (cols - 1)
    side = abs(a) / 1.1
    # its top down from the moustache's middle to the jaw at the sides (level across the face, it was a bandana), a
    # little ragged; its end ragged as the mantle's hem
    y_top = 2.212 - 0.075 * min(1.0, side * 1.6) + 0.02 * max(0.0, side - 0.6) - (0.008 if c % 2 else 0.0)
    y_bot = 2.0 + 0.10 * side * side + (0.035 if c % 2 else 0.0)
    return y_top + (y_bot - y_top) * t_
rows_, prev = [], None
for r_ in range(7):
    t_ = r_ / 6.0
    ys = [beard_y(c, t_, r_) for c in range(cols)]
    rs = []
    for c in range(cols):
        a = -1.1 + 2.2 * c / (cols - 1)
        r = outer(ys[c], a, 0.0)
        if prev is not None:
            r = max(r, prev[c] - 0.012)  # (it hangs, not back along the throat)
        rs.append(r)
    prev = rs
    # (its top edge sunk into the skin: standing off it, the edge was a mask's)
    rows_.append([around(ys[c], -1.1 + 2.2 * c / (cols - 1), rs[c] - 0.004 + 0.028 * t_) for c in range(cols)])
beard_front = [row[cols // 2] for row in rows_]
part("Beard", "Beard", grid(rows_, closed=False), lambda p: {idx["Head"]: 1.0}, thick=0.016)

# ---- the shoulder plate: one, the left (+x), rusted and barnacled, no spikes: a curved shell over the deltoid, a
# second lame under it ----
sh = J["LeftArm"]
up_out = V((1.0, 0.75, 0.0)).normalized()  # (out over the deltoid, not up: up, it reached over the hood, a slab)
def shell(centre, axis, spread, off, rows=6, cols=10, squash=1.0, t=None):
    # a cap of the body's surface round axis (spread radians), off beyond it
    side = axis.cross(V((0, 0, 1))).normalized()
    fwd = axis.cross(side).normalized()
    rs = []
    for r in range(rows + 1):
        th = spread * r / rows
        row = []
        for c in range(cols + 1):
            ph = -math.pi * 0.62 + math.pi * 1.24 * c / cols  # (round the front, over the top, round the back)
            d = (axis * math.cos(th) + (side * math.cos(ph) * squash + fwd * math.sin(ph)) * math.sin(th)).normalized()
            hit = (t or tree).ray_cast(centre + d * 0.6, -d, 0.6)
            dist = 0.6 - hit[3] if hit[0] is not None else 0.15
            row.append(centre + d * (dist + off))
        rs.append(row)
    return grid(rs, closed=False)
plate_c = sh + V((-0.02, 0.0, 0.0))
# (on the mantle, over it: inside it, it showed only in patches)
plate = shell(plate_c, up_out, 0.78, 0.05, rows=6, cols=12, t=worn)  # (smaller, domed off the mantle)
lame = shell(plate_c, V((0.9, 0.1, 0.0)).normalized(), 0.42, 0.06, rows=3, cols=12, t=worn)
def plate_w(p):
    return lean(body_w(p), "LeftArm", 0.45)
part("Plate", "Plate", merge([plate, lame]), plate_w, thick=0.022)

# ---- the chain: thick rusted links round the neck, over the mantle, down to the chest; the fragment at the bottom:
# a small amber shard, ember-glowing, in an iron clasp (the story's first fragment; the only bright colour) ----
chain_path = []
for i in range(25):
    t = i / 24.0
    a = -1.35 + 2.7 * t
    y = 1.985 - 0.20 * math.cos(math.pi * (t - 0.5)) ** 2
    r = outer(y, a, 0.01, t=worn) + 0.022
    chain_path.append(around(y, a, r, 0.01))
links = []
dist_along = [0.0]
for a_, b_ in zip(chain_path, chain_path[1:]):
    dist_along.append(dist_along[-1] + (b_ - a_).length)
L = dist_along[-1]
step = 0.058
n_links = int(L / step)
def at_len(s):
    for k in range(len(dist_along) - 1):
        if dist_along[k + 1] >= s:
            f = (s - dist_along[k]) / max(1e-9, dist_along[k + 1] - dist_along[k])
            return chain_path[k].lerp(chain_path[k + 1], f), (chain_path[k + 1] - chain_path[k]).normalized()
    return chain_path[-1], (chain_path[-1] - chain_path[-2]).normalized()
for k in range(n_links + 1):
    p, d = at_len(min(L, k * step))
    out_n = (p - V((0.0, p.y, 0.01))).normalized()
    side = d.cross(out_n).normalized()
    # a link: an oval ring along the chain, every other one turned flat against the mantle
    plane = out_n if k % 2 == 0 else side
    bm = bmesh.new()
    S, R = 8, 5
    ring_v = []
    for i in range(S):
        th = math.tau * i / S
        c = p + d * math.cos(th) * 0.036 + plane.cross(d).normalized() * math.sin(th) * 0.022
        cdir = (d * math.cos(th) + plane.cross(d).normalized() * math.sin(th)).normalized()
        row = []
        for j in range(R):
            ph = math.tau * j / R
            row.append(bm.verts.new(c + (cdir * math.cos(ph) + plane * math.sin(ph)) * 0.011))
        ring_v.append(row)
    for i in range(S):
        for j in range(R):
            bm.faces.new((ring_v[i][j], ring_v[(i + 1) % S][j], ring_v[(i + 1) % S][(j + 1) % R], ring_v[i][(j + 1) % R]))
    links.append(bm)
part("Chain", "Chain", merge(links), lambda p: body_w(p))
bottom, _d = at_len(L / 2)
fwd_out = (bottom - V((0.0, bottom.y, 0.01))).normalized()
shard_c = bottom + V((0.0, -0.12, 0.0)) + fwd_out * 0.02
def gem(c, w, h, sides=6):
    # a long six-sided crystal, pointed at both ends, a little skew
    bm = bmesh.new()
    top = bm.verts.new(c + V((0.004, h * 0.55, 0.0)))
    bot = bm.verts.new(c + V((-0.003, -h * 0.45, 0.0)))
    mid = [bm.verts.new(c + V((math.cos(math.tau * i / sides) * w, (0.012 if i % 2 else -0.008), math.sin(math.tau * i / sides) * w * 0.9))) for i in range(sides)]
    for i in range(sides):
        bm.faces.new((mid[i], mid[(i + 1) % sides], top))
        bm.faces.new((mid[(i + 1) % sides], mid[i], bot))
    return bm
shard_w = body_w(shard_c)
part("Shard", "Shard", gem(shard_c, 0.045, 0.165), lambda p: shard_w)  # (half as big again: at 10 m it went unseen)
print("IoV shard at", tuple(round(x, 4) for x in shard_c))
clasp = lathe([(0.0, 0.0), (0.024, 0.0), (0.028, 0.018), (0.016, 0.034), (0.0, 0.036)], 8)
for v in clasp.verts:
    x, y_, z = v.co
    v.co = shard_c + V((x, 0.075 + z, y_ * 0.75))
part("Clasp", "Chain", clasp, lambda p: shard_w)

# ---- the belt: wide, leather, over the tunic at the hips; an iron buckle; heavy coin pouches on it ----
BN = 32
belt_lo, belt_hi = 1.185, 1.29
def belt_ring(y, off):
    rs = smooth_ring([outer(y, math.tau * i / BN) for i in range(BN)])
    return [around(y, math.tau * i / BN, rs[i] + off) for i in range(BN)]
br = [belt_ring(belt_hi, 0.0), belt_ring(belt_hi, 0.03), belt_ring(belt_lo, 0.03), belt_ring(belt_lo, 0.0)]
bm = grid(br + [br[0]])
part("Belt", "Belt", bm, lambda p: body_w(p))
front = around(1.237, 0.0, outer(1.237, 0.0) + 0.045)
bk = box(tuple(front), (0.12, 0.12, 0.04))
bk2 = box(tuple(front + V((0.0, 0.0, -0.022))), (0.07, 0.07, 0.02))  # (its tongue's plate, standing out)
buckle_w = body_w(front)
part("Buckle", "Buckle", merge([bk, bk2]), lambda p: buckle_w)
pouches = []
pouch_ws = []
for a in (1.15, -1.2, 2.55):
    topp = around(belt_lo, a, outer(belt_lo, a) + 0.075)
    bm = lathe([(0.0, 0.0), (0.065, 0.015), (0.092, 0.065), (0.094, 0.12), (0.075, 0.165), (0.036, 0.185), (0.048, 0.203), (0.03, 0.225), (0.0, 0.228)], 9)  # (heavy: coins)
    d_out = (topp - V((0.0, topp.y, 0.0))).normalized()
    side = V((0, 1, 0)).cross(d_out).normalized()
    for v in bm.verts:
        x, y_, z = v.co
        v.co = topp + side * x + d_out * (y_ * 0.65) + V((0.0, z - 0.215, 0.0))
    pouches.append(bm)
    pouch_ws.append((topp, lean(body_w(topp + V((0, 0.06, 0))), "Spine0", 0.5)))
def pouch_w(p):
    return min(pouch_ws, key=lambda tw: (tw[0] - p).length)[1]
part("Pouch", "Pouch", merge(pouches), pouch_w)

# ---- the tunic's tabs below the belt (the concept's skirt made short and weighted to the hips: a long skirt between the
# legs deforms badly) ----
tabs = []
tab_tops = []
for k in range(8):
    a0 = math.tau * k / 8 + math.pi / 8
    cols = [a0 + math.radians(-19 + 38 * c / 3) for c in range(4)]
    rows = []
    top_r = [outer(1.19, a) for a in cols]
    for r, y in enumerate((1.20, 1.10, 1.00, 0.90, 0.80)):  # (longer tatters)
        t = r / 4.0
        row = []
        for c, a in enumerate(cols):
            yy = y - (0.035 if (r == 4 and (c + k) % 2) else 0.0) - (rnd.uniform(0, 0.02) if r == 4 else 0.0)
            rr = max(outer(yy, a), top_r[c]) + 0.018 + 0.03 * t
            row.append(around(yy, a, rr))
        rows.append(row)
    tabs.append(grid(rows, closed=False))
    tab_tops.append(a0)
def tab_w(p):
    a = math.atan2(p.x, -p.z)
    t = smooth01((1.19 - p.y) / 0.39)
    top = body_w(around(1.19, a, outer(1.19, a)))
    return lean(mix(top, body_w(p), 0.55 * t), "Spine0", 0.15)
part("Tabs", "Tabs", merge(tabs), tab_w, thick=0.012)

# ---- the hands' fingers (a mitten each before, the user saw; and the sword hung below the hand, not in it) ----
# the right: a fist round the sword's grip, four fingers curled round it between the guard and the pommel, the thumb
# over them by the guard
g = GRIP_WAY
hw = (J["RightHand_end"] - J["RightHand"]).normalized()
u = (hw - g * hw.dot(g)).normalized()
v = g.cross(u).normalized()
if v.x < 0:
    v = -v  # (the thumb on the hand's inner side, towards him: on the outer, the hand looked turned the wrong way, the user saw)
fist = []
for k, along in enumerate((-0.026, 0.004, 0.034, 0.062)):
    c = GRIP + g * along
    R = 0.034 - (0.003 if k == 3 else 0.0)
    fist.append(tube([tuple(c + (u * math.cos(math.tau * i / 10) + v * math.sin(math.tau * i / 10)) * R) for i in range(10)], 0.0145, sides=6, closed=True))
fist.append(tube([tuple(J["RightHand"] + hw * 0.025 + v * 0.03 + g * 0.035), tuple(GRIP + g * 0.058 + v * 0.045 - u * 0.012), tuple(GRIP + g * 0.05 + v * 0.036 + u * 0.022)], 0.016, sides=6))  # (laid over the fingers: standing, it was a thumbs-up)
part("FistR", "Skin", merge(fist), lambda p: {idx["RightHand"]: 1.0})
# the left: open, its four fingers a little curled towards the palm, the thumb before them
wr, he = J["LeftHand"], J["LeftHand_end"]
hw = (he - wr).normalized()
wdir = (V((0, 0, 1)) - hw * hw.z).normalized()
palm = hw.cross(wdir).normalized()
if palm.x > 0:
    palm = -palm  # (the palm towards him)
fingers = []
K = wr + hw * 0.074
for off, ln in ((-0.033, 0.92), (-0.011, 1.0), (0.011, 0.97), (0.033, 0.82)):
    b = K + wdir * off
    p1 = b + hw * 0.032 * ln
    p2 = p1 + (hw * 0.022 + palm * 0.012) * ln
    p3 = p2 + (hw * 0.010 + palm * 0.020) * ln
    fingers.append(tube([tuple(b - hw * 0.012), tuple(p1), tuple(p2), tuple(p3)], 0.0125, sides=6))
t0 = wr + hw * 0.03 + wdir * -0.042 + palm * 0.012
fingers.append(tube([tuple(t0), tuple(t0 + hw * 0.028 + wdir * -0.012 + palm * 0.012), tuple(t0 + hw * 0.05 + wdir * -0.006 + palm * 0.03)], 0.0145, sides=6))
part("FingersL", "Skin", merge(fingers), lambda p: {idx["LeftHand"]: 1.0})

# the body's faces the mantle always covers taken away (its shoulders, raised in the game's idle, came up through the
# mantle in dark patches; nothing there is ever seen): the tunic's above the chest, between the shoulder joints. Only
# faces: the points stay, their weights' order kept.
bm = bmesh.new()
bm.from_mesh(body)
tunic = ZONES.index("Tunic")
hidden = [f for f in bm.faces if f.material_index == tunic and f.calc_center_median().y > 1.79 and abs(f.calc_center_median().x) < 0.50 and not (abs(f.calc_center_median().x) < 0.17 and f.calc_center_median().y > 1.92)]  # (the neck's kept: where the hood and the mantle part in a turn, a hole showed)  # (to the shoulder joints' outside: the deltoids still came through in small dark triangles)
bmesh.ops.delete(bm, geom=hidden, context="FACES_ONLY")
bm.to_mesh(body)
bm.free()
print("IoV body faces under the mantle taken away:", len(hidden))

parts = [o for o in scene().objects if o.type == "MESH" and o is not ob]
print("IoV parts:", ", ".join("%s %d" % (o.name, len(o.data.polygons)) for o in parts))

# ---- previews (IOV_LOOK: a folder): as he stands, from about, and posed ----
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
for o in parts:
    groups_of(o, part_w[o.name])
    mod = o.modifiers.new("Rig", "ARMATURE")
    mod.object = arm
def look_at(cam, eye, target):
    f = (Vector(target) - Vector(eye)).normalized()
    zc = -f
    xc = Vector((0, 1, 0)).cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = Vector(eye)
    cam.matrix_world = m
VIEWS = (("0front", (0.0, 1.3, -5.0)), ("1side", (-5.0, 1.3, 0.0)), ("2back", (0.0, 1.3, 5.0)), ("3three", (-3.5, 2.2, -3.5)))
def shots(prefix, views, colour="MATERIAL", scale=2.8, target=(0.0, 1.25, 0.0)):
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
    shots("ketill_", VIEWS)
    shots("ketill_close_", (("0front", (0.0, 2.0, -5.0)), ("1three", (-3.0, 2.3, -3.5))), scale=1.0, target=(0.0, 1.95, 0.0))
    # the hands close, the right with the sword's grip and guard where the game holds them (only for the picture)
    proxy = link("SwordProxy", merge([tube([tuple(GRIP - GRIP_WAY * 0.06 * SWORD_M), tuple(GRIP + GRIP_WAY * 0.10 * SWORD_M)], 0.028 * SWORD_M, sides=8),
                                      box(tuple(GRIP + GRIP_WAY * 0.125 * SWORD_M), (0.34 * SWORD_M, 0.07 * SWORD_M, 0.05 * SWORD_M)),
                                      tube([tuple(GRIP + GRIP_WAY * 0.15 * SWORD_M), tuple(GRIP + GRIP_WAY * 0.6 * SWORD_M)], 0.03, sides=4)]), MAT["Chain"])
    rh, lh = tuple(J["RightHand"]), tuple(J["LeftHand"])
    shots("ketill_hand_", (("0right_front", (rh[0] - 0.3, rh[1] + 0.2, rh[2] - 2.0)), ("1right_out", (rh[0] - 2.0, rh[1] + 0.3, rh[2] - 0.4))), scale=0.45, target=rh)
    shots("ketill_hand_", (("2left_front", (lh[0] + 0.3, lh[1] + 0.2, lh[2] - 2.0)), ("3left_out", (lh[0] + 2.0, lh[1] + 0.3, lh[2] - 0.4))), scale=0.45, target=lh)
    bpy.data.objects.remove(proxy)
    def turn(name, axis, deg):
        pb = arm.pose.bones[name]
        pb.rotation_mode = "XYZ"
        r = Matrix.Rotation(math.radians(deg), 4, axis)
        m = pb.matrix.copy()
        h = m.to_translation()
        pb.matrix = Matrix.Translation(h) @ r @ Matrix.Translation(-h) @ m
        bpy.context.view_layer.update()
    turn("Spine1", "X", -20)
    turn("Head", "X", -25)
    turn("Head", "Y", 35)
    turn("LeftArm", "Z", -70)
    turn("RightArm", "X", 60)
    turn("LeftUpLeg", "X", -60)
    turn("LeftLeg", "X", 90)
    turn("RightUpLeg", "X", 25)
    shots("ketill_pose_", VIEWS)
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

# ---- painted (at the Elite Draugr's own density: 59 texels a metre in the world, 77 on him before his 1.3 scale;
# big zones on the anatomy, at twice the items' contrast) ----
for o in [ob] + parts:
    o.parent = None
    o.modifiers.clear()
bpy.data.objects.remove(arm)
smooth_shading()
from _paint import paint
eye_glow = (0.70, 0.80, 0.82)
marks = []
for s in (1, -1):
    side_name = "Left" if s > 0 else "Right"
    # the eyes: deep sockets, a small pale glow in them (half the first: big white squares, Fable's fifth review); a
    # dark brow line over each, a shadow by the nose
    marks.append(patch((s * 0.045, 2.29, -0.135), 0.03, (0.24, 0.26, 0.21), 0.75, part="Skin"))
    marks.append(patch((s * 0.045, 2.289, -0.14), 0.009, (0.70, 0.80, 0.72), 1.0, part="Skin", glow=eye_glow))
    # (no brow line: drawn dark it made a cartoon of him, the user saw)
    marks.append(patch((s * 0.022, 2.24, -0.17), 0.022, (0.30, 0.31, 0.25), 0.7, part="Skin"))
    # dark creases at the joints, light on the top planes (the shoulders')
    marks.append(patch(tuple(J[side_name + "ForeArm"]), 0.07, (0.16, 0.20, 0.18), 0.5, part="Tunic"))
    marks.append(patch((s * 0.24, 1.70, 0.0), 0.12, (0.15, 0.22, 0.19), 0.55, part="Tunic"))  # (the armpits)
    marks.append(patch((s * 0.15, 1.02, -0.05), 0.10, (0.15, 0.16, 0.15), 0.5, part="Trousers"))  # (the groin)
    kn = J[side_name + "Leg"]
    marks.append(patch(tuple(kn + V((0, 0, 0.1))), 0.08, (0.15, 0.16, 0.15), 0.5, part="Trousers"))  # (behind the knee)
    # the bracers' straps, round the forearm twice
    a, b = J[side_name + "ForeArm"], J[side_name + "Hand"]
    ax = (b - a).normalized()
    u = ax.cross(V((0, 0, 1))).normalized()
    w = ax.cross(u)
    for t in (0.42, 0.78):
        c = a.lerp(b, t)
        marks.append(stroke([tuple(c + (u * math.cos(math.tau * i / 16) + w * math.sin(math.tau * i / 16)) * 0.12) for i in range(17)], 0.03, (0.18, 0.14, 0.11), part="Bracers", depth=0.08))
# the beard: dark, its strands lighter down the wedge, the mouth under the moustache
marks.append(patch((0.0, 2.12, -0.17), 0.18, (0.34, 0.31, 0.25), 1.0, part="Beard", shaded=False))
for k in range(0):  # (no painted strands: on the beard's faces they came out as a chequer)
    x = -0.075 + 0.15 * k / 6
    marks.append(stroke([tuple(p + V((x * (1.0 - 0.5 * i / max(1, len(beard_front) - 1)), 0.0, 0.0))) for i, p in enumerate(beard_front[1:-1])], 0.013, (0.47, 0.43, 0.35), part="Beard", depth=0.09, outline=False, min_texels=1.5))
marks.append(stroke([(-0.05, 2.2, -0.16), (0.0, 2.195, -0.17), (0.05, 2.2, -0.16)], 0.014, (0.12, 0.11, 0.10), part="Beard", depth=0.05, outline=False))
# the boots: two rope wraps at the ankle, a crease, the turned-down cuff's leather darker (not stripes up the shin)
for lo in (0.12,):
    marks.append(band((0, 1, 0), lo, lo + 0.03, (0.46, 0.40, 0.29), part="Boots"))  # (one rope, dull: two pale ones were a trainer's stripes)
marks.append(band((0, 1, 0), -0.1, 0.045, (0.17, 0.13, 0.10), part="Boots"))  # (the sole)
marks.append(band((0, 1, 0), 0.085, 0.100, (0.20, 0.15, 0.11), part="Boots"))
marks.append(band((0, 1, 0), kn_cuff - 0.03, kn_cuff + 0.05, (0.30, 0.23, 0.17), part="Boots"))
# the tunic: its hem, a seam down the front, torn and stained in long strokes, its chest plane lighter
marks.append(band((0, 1, 0), 0.995, 1.03, (0.15, 0.22, 0.19), part="Tunic"))
marks.append(stroke([(0.0, 1.95, -0.30), (0.0, 1.6, -0.33), (0.0, 1.30, -0.31)], 0.02, (0.16, 0.24, 0.20), part="Tunic", depth=0.1))
marks.append(patch((0.0, 1.56, -0.31), 0.16, (0.30, 0.40, 0.36), 0.4, part="Tunic"))
for x, z, top, bot in ((-0.16, -0.27, 1.52, 1.30), (0.10, -0.29, 1.48, 1.32), (0.22, -0.2, 1.55, 1.34), (-0.12, 0.26, 1.55, 1.31), (0.15, 0.27, 1.50, 1.30)):
    marks.append(stroke([(x, top, z), (x + 0.01, (top + bot) / 2, z), (x - 0.005, bot, z)], 0.016, (0.17, 0.24, 0.22), part="Tunic", depth=0.12, outline=False))
# the mantle's Brim knot band along its hem: a dark band, a pale knot line weaving in it
marks.append(stroke([tuple(p) for p in band_pts + band_pts[:1]], 0.085, (0.30, 0.27, 0.22), part="Mantle", depth=0.06, outline=False))
weave = []
for i in range(N * 2 + 1):
    j = i / 2.0
    p0 = band_pts[int(j) % N].lerp(band_pts[(int(j) + 1) % N], j - int(j))
    weave.append(tuple(p0 + V((0.0, 0.022 * math.sin(i * math.pi / 2), 0.0))))
marks.append(stroke(weave, 0.018, (0.66, 0.62, 0.51), part="Mantle", depth=0.06, outline=False, min_texels=1.5))
# the mantle near plain sailcloth: a few hard-edged stains running down from the shoulders and up from the hem
for i in (3, 11, 19, 28, 36, 43):
    hp = rings[-1][i]
    marks.append(stroke([tuple(hp), tuple(hp.lerp(rings[-3][i], 0.6))], 0.05, (0.52, 0.48, 0.39), part="Mantle", depth=0.06, outline=False))
for i in (8, 16, 33, 40):
    sp = rings[1][i]
    marks.append(stroke([tuple(sp), tuple(sp.lerp(rings[4][i], 0.7))], 0.04, (0.54, 0.50, 0.41), part="Mantle", depth=0.06, outline=False))
# the shard's warm light on the cloth behind it
marks.append(patch(tuple(shard_c + V((0.0, 0.01, 0.03))), 0.10, (0.75, 0.50, 0.28), 0.6, part="Mantle"))
# the plate's barnacles and rust
marks.append(dots(tuple(plate_c + up_out * 0.13), 0.12, 6, 0.018, (0.62, 0.59, 0.52), part="Plate"))
marks.append(patch(tuple(plate_c + up_out * 0.2 + V((0.0, 0.0, -0.05))), 0.06, (0.38, 0.24, 0.15), 0.8, part="Plate"))
marks.append(patch(tuple(plate_c + V((0.12, 0.05, 0.06))), 0.07, (0.36, 0.20, 0.11), 0.7, part="Plate"))
# the pouches' ties and the coins' weight (darker low), the belt's stitching
marks.append(band((0, 1, 0), 1.03, 1.06, (0.50, 0.44, 0.33), part="Pouch"))
marks.append(band((0, 1, 0), belt_lo + 0.012, belt_lo + 0.024, (0.40, 0.33, 0.25), part="Belt"))
marks.append(band((0, 1, 0), belt_hi - 0.024, belt_hi - 0.012, (0.40, 0.33, 0.25), part="Belt"))
# the tabs' hems
marks.append(band((0, 1, 0), 0.76, 0.84, (0.14, 0.20, 0.17), 0.8, part="Tabs"))
paint(out, "ketill", 256, up=(0.0, 1.0, 0.0), marks=marks, grain=1.6, density=86.0 / 300.0, grains={"Mantle": 0.35})  # (to 512: the game's import scales any other size to a power of two, blurring its texels)
if preview:
    shots("ketill_tex_", VIEWS, colour="TEXTURE")
    shots("ketill_texclose_", (("0front", (0.0, 2.0, -5.0)), ("1three", (-3.0, 2.3, -3.5)), ("2back", (2.0, 2.1, 4.0))), colour="TEXTURE", scale=1.1, target=(0.0, 1.9, 0.0))

def part_name(m):
    return m.name.replace("IoV_Ketill", "")
def weights_of(o, vi):
    return weights[vi] if o is ob else part_w[o.name][vi]
write_skin(out, "ketill", rig, [ob] + parts, weights_of, part_of=part_name)
# the bundle's model: him stood up in Blender's axes (only for its icon and sheet; the game wears the skin)
for o in [ob] + parts:
    o.data.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "ketill", icon_from=(0.0, -1.0, 0.2), icon_roll=0.0, painted=True, size=3.0)
# (the looks by part, for the game; and by object, for the bundle's check)
with open(os.path.join(out, "ketill_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    for m in MAT.values():
        f.write(" ".join([part_name(m)] + ["%.4f" % x for x in m["iov_look"]]) + "\n")
    # (where the fragment hangs, in his body mesh's space: the mod puts its light there, by the chest's bone, KetillBoss)
    f.write("@glowat %.7g %.7g %.7g\n" % tuple(rig.to_mesh @ shard_c))
    f.write("@glowboost 2\n")  # (the shard twice as bright, Fable's fifth review)
