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
    knuckle = pt(wr.lerp(he, 0.75) + V((0, 0, -0.01)), 0.068, wrist)
    pt(he + V((0.0, -0.02, -0.04)), 0.05, knuckle)
    thumb = pt(wr + V((s * 0.03, -0.03, -0.07)), 0.035, wrist)
    pt(wr + V((s * 0.06, -0.08, -0.09)), 0.027, thumb)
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

# (one plain sea-grey for now, before the paint: the first, lighter, read white in the game's sun)
look = material("IoV_KetillSkin", (0.27, 0.30, 0.27), 0.85)
body.materials.append(look)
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

# ---- previews (IOV_LOOK: a folder): the body as it stands, from about ----
preview = os.environ.get("IOV_LOOK")
def look_at(cam, eye, target):
    f = (Vector(target) - Vector(eye)).normalized()
    zc = -f
    xc = Vector((0, 1, 0)).cross(zc).normalized()
    yc = zc.cross(xc)
    m = Matrix((xc, yc, zc)).transposed().to_4x4()
    m.translation = Vector(eye)
    cam.matrix_world = m
def shots(prefix, views):
    sc = scene()
    cd = bpy.data.cameras.new("Cam")
    cd.type = "ORTHO"
    cd.ortho_scale = 2.8
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    sc.display.shading.show_backface_culling = True
    sc.display.shading.show_cavity = True
    sc.render.resolution_x = 520
    sc.render.resolution_y = 720
    for nm, eye in views:
        look_at(cam, eye, (0.0, 1.25, 0.0))
        sc.render.filepath = os.path.join(preview, prefix + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
if preview:
    arm.hide_render = True
    shots("ketill_", (("0front", (0.0, 1.3, -5.0)), ("1side", (-5.0, 1.3, 0.0)), ("2back", (0.0, 1.3, 5.0)), ("3three", (-3.5, 2.2, -3.5))))
    # a hard pose (the weights' proof before the game): an arm raised forward, the other swung back, a thigh up and
    # its knee bent hard, the back bent forward, the head down
    def turn(name, axis, deg):
        pb = arm.pose.bones[name]
        pb.rotation_mode = "XYZ"
        r = Matrix.Rotation(math.radians(deg), 4, axis)
        # (about a world axis through the bone's own head)
        m = pb.matrix.copy()
        h = m.to_translation()
        pb.matrix = Matrix.Translation(h) @ r @ Matrix.Translation(-h) @ m
        bpy.context.view_layer.update()
    turn("Spine1", "X", 25)
    turn("Head", "X", 20)
    turn("LeftArm", "Z", -60)
    turn("LeftArm", "X", 70)
    turn("RightArm", "X", -60)
    turn("LeftForeArm", "X", 60)
    turn("LeftUpLeg", "X", 70)
    turn("LeftLeg", "X", -100)
    turn("RightUpLeg", "X", -25)
    shots("ketill_pose_", (("0front", (0.0, 1.3, -5.0)), ("1side", (-5.0, 1.3, 0.0)), ("2back", (0.0, 1.3, 5.0)), ("3three", (-3.5, 2.2, -3.5))))
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()

write_skin(out, "ketill", rig, [ob], lambda o, vi: weights[vi])
# the bundle's model: the body stood up in Blender's axes (only for its icon and sheet; the game wears the skin)
ob.parent = None
ob.modifiers.clear()
bpy.data.objects.remove(arm)
body.transform(Matrix.Rotation(math.radians(90.0), 4, "X"))
export(out, "ketill", icon_from=(0.0, -1.0, 0.2), icon_roll=0.0, painted=True, size=3.0)
# (one object alone: Unity names its mesh for the file, so its look is given under that name too)
with open(os.path.join(out, "ketill_looks.txt"), "a", encoding="utf-8", newline="\n") as f:
    f.write(" ".join(["ketill"] + ["%.4f" % x for x in look["iov_look"]]) + "\n")
