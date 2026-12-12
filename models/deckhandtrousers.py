# The Deckhand's Trousers ("tarred canvas: water runs off it like off a gull"): dark tarred canvas breeches, a
# little sheen to them, to just below the knee where they are rolled up; leather patches stitched on the knees; a rope
# drawstring at the waist, knotted at the front, its ends hanging. Made as the vest is (on the game's skeleton,
# proved in poses, painted); worn under the vest, its tabs over them. On the ground they lie flat.
#   blender --background --factory-startup --python models/deckhandtrousers.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
from _tailor import Tailor, lie_down
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
t = Tailor(body, g)
rnd = random.Random(11)

HIPS = {0, 1, 45, 49}

# the seat: round the hips from the waist down to the fork, then each leg on its own
seat_levels = [1.045, 1.00, 0.955, 0.915]
seat = [t.ring(y, 0.012, bones=HIPS, count=20) for y in seat_levels]
ring_loft(g, "Canvas", seat, t.from_spine, closed=False)

# the legs: from inside the seat down the thigh, past the knee to the middle of the calf
for up, knee, foot, tb, sb, other in (("LeftUpLeg", "LeftLeg", "LeftFoot", {45, 46}, {46, 47}, {49, 50, 51, 52}), ("RightUpLeg", "RightLeg", "RightFoot", {49, 50}, {50, 51}, {45, 46, 47, 48})):
    thigh, thigh_axis, thigh_ring = t.limb(up, knee, tb, far=0.3, exclude=other)
    shin, shin_axis, shin_ring = t.limb(knee, foot, sb, far=0.3, exclude=other)
    N = 10
    rings = [thigh_ring(tt, N, 0.014 + 0.004 * (1 - tt)) for tt in (0.05, 0.22, 0.42, 0.62, 0.82, 0.97)]
    rings += [shin_ring(tt, N, 0.012) for tt in (0.08, 0.17)]  # (to just below the knee: at mid-calf the legs all but touch, and the two cuffs met as a bar, the user saw)
    ring_loft(g, "Canvas", rings[:6], thigh_axis)
    ring_loft(g, "Canvas", rings[5:], shin_axis)
    # rolled up at mid-calf: a thick fold
    roll = [shin_ring(tt, N, e) for tt, e in ((0.14, 0.013), (0.17, 0.021), (0.23, 0.021), (0.26, 0.013))]
    ring_loft(g, "Rolled", roll, shin_axis)
    # a leather patch on the knee, its edge stitched
    patch = [[thigh(tt, math.radians(-55 + 110 * k / 4), 0.022) for k in range(5)] for tt in (0.84, 0.92, 1.0)]
    patch += [[shin(tt, math.radians(-55 + 110 * k / 4), 0.024) for k in range(5)] for tt in (0.06, 0.13)]
    for r0, r1 in zip(patch, patch[1:]):
        for k in range(4):
            mid = (r0[k] + r0[k + 1] + r1[k] + r1[k + 1]) / 4
            g.quad("Patch", r0[k], r0[k + 1], r1[k + 1], r1[k], lambda m: thigh_axis(m) if m.y > body.at[knee].y else shin_axis(m))
    edge = [r[0] for r in patch] + list(patch[-1]) + [r[-1] for r in reversed(patch)] + list(reversed(patch[0]))
    t.trim(edge, "Stitches", r=0.0035)

# the rope drawstring round the waist, knotted at the front, its two ends hanging
waist = t.ring(1.040, 0.024, bones=HIPS, count=20)
t.trim(waist, "Rope", r=0.0075, sides=5)
knot = t.ring(1.040, 0.032, start=0.0, end=0.0, count=1, bones=HIPS)[0]
t.block("Rope", knot, (0.028, 0.026, 0.020))
for side in (-1, 1):
    end = [knot + Vector((side * 0.008, -0.010, 0.006)), knot + Vector((side * 0.018, -0.060, 0.010)), knot + Vector((side * 0.022, -0.105, 0.008))]
    t.trim(end, "Rope", r=0.0055, sides=5)

LEFT_LEG, RIGHT_LEG = {0, 45, 46, 47}, {0, 49, 50, 51}
def legs_follow(part, p, w):
    # the drawstring's hanging ends hang from the hips, not from a thigh
    if part == "Rope" and p.y < 1.03:
        return lean_to(w, 0, 0.85)
    # below the fork, each leg's own: the weights of its own leg's skin only (the left leg is at -x)
    if p.y < 0.93:
        return body.weights_at(p, bones=LEFT_LEG if p.x < 0 else RIGHT_LEG)
    return w

looks = {"Canvas": material("IoV_TrousersTarredCanvas", (0.33, 0.30, 0.25), 0.85),  # (lighter and matt: it went black and shone like plastic, Fable's second review)
         "Rolled": material("IoV_TrousersCanvasRolled", (0.30, 0.27, 0.22), 0.80),
         "Patch": material("IoV_TrousersLeatherPatch", (0.40, 0.28, 0.17), 0.95),
         "Stitches": material("IoV_TrousersStitchLinen", (0.40, 0.33, 0.24), 1.0),  # (darker: read as white piping, Fable's second review)
         "Rope": material("IoV_TrousersRope", (0.52, 0.45, 0.32), 1.0)}

g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: the breeches rolled up and tied with their own drawstring, a knee patch showing on the roll and
# the rolled cuffs at its ends (made apart, far off; Fable's second review: laid flat they were a hollow shell) ----
G = Vector((4.0, 0.0, 0.0))
import _iov
link("Canvas", _iov.roll(G, 0.40, 0.072, sides=12), looks["Canvas"])
link("Rolled", merge([_iov.roll(G + Vector((-0.195, 0.0, -0.004)), 0.05, 0.078, sides=12), _iov.roll(G + Vector((0.195, 0.0, -0.004)), 0.05, 0.078, sides=12)]), looks["Rolled"])
patch_bm = slab(G + Vector((0.06, -0.02, 0.112)), 0.11, 0.09, 0.006, sides=12, square=2.6)
link("Patch", patch_bm, looks["Patch"])
ties = []
for x in (-0.10, 0.12):
    ties.append(tube([tuple(G + Vector((x, 0.079 * math.cos(TAU * i / 12), 0.059 + 0.064 * math.sin(TAU * i / 12)))) for i in range(12)], 0.0060, 5, closed=True))
ties.append(tube([tuple(G + Vector((0.12, -0.02, 0.124))), tuple(G + Vector((0.15, -0.08, 0.10))), tuple(G + Vector((0.17, -0.12, 0.05)))], 0.0055, 5))
link("Rope", merge(ties), looks["Rope"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]

smooth_shading()  # (one rule for every model; the skin carries these normals)
from _paint import paint
paint(out, "deckhandtrousers", 256, up=(0.0, 1.0, 0.0), grain=0.5)
g.write_objects(out, "deckhandtrousers", body, worn, adjust=legs_follow)

proof = os.environ.get("IOV_PROOF")
if proof:
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in body.points]
    for f in body.faces:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    skin_mat = material("IoV_ProofSkin", (0.72, 0.52, 0.42), 0.9)
    skin_mat.diffuse_color = (0.55, 0.36, 0.27, 1.0)
    link("ProofBody", bm, skin_mat, smooth=True)
    for o in ground:
        o.hide_render = True
    sc = scene()
    cam_data = bpy.data.cameras.new("ProofCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 1.3
    cam = bpy.data.objects.new("ProofCam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x = 600
    sc.render.resolution_y = 900
    for nm, at in (("front", (0.0, 0.6, 4.0)), ("back", (0.0, 0.6, -4.0)), ("three", (2.8, 0.9, 2.8))):
        cam.location = at
        cam.rotation_euler = (Vector((0.0, 0.6, 0.0)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(proof, "trousers_" + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.data.objects["ProofBody"])
    bpy.data.objects.remove(cam)

# its icon from the breeches as worn, seen from the front; then the roll alone on the ground, its parts named as the
# worn ones (one look a part)
export_icon_shape(out, "deckhandtrousers", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "deckhandtrousers", icon_from=(0.22, -1.0, 0.12), icon_roll=0.0, length=0.44, painted=True)  # (the icon's view: of the worn shape)
pictures(out, "deckhandtrousers", (0.0, 0.0, 0.06), 0.5)
