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

knees, knee_mid = [], []
# the seat: round the hips from the waist down to the fork, then each leg on its own
seat_levels = [1.045, 1.00, 0.955, 0.915]
seat = [t.ring(y, 0.020, bones=HIPS, count=20) for y in seat_levels]
ring_loft(g, "Canvas", seat, t.from_spine, closed=False)

# the legs: from inside the seat down the thigh, past the knee to the middle of the calf
for up, knee, foot, tb, sb, other in (("LeftUpLeg", "LeftLeg", "LeftFoot", {45, 46}, {46, 47}, {49, 50, 51, 52}), ("RightUpLeg", "RightLeg", "RightFoot", {49, 50}, {50, 51}, {45, 46, 47, 48})):
    thigh, thigh_axis, thigh_ring = t.limb(up, knee, tb, far=0.3, exclude=other)
    shin, shin_axis, shin_ring = t.limb(knee, foot, sb, far=0.3, exclude=other)
    N = 10
    # (further off the leg, more at the knee: the body's own leg, its dark underclothes, came through in black shards
    # standing and crouched once the knee plates were gone, Fable's fourth review)
    rings = [thigh_ring(tt, N, 0.020 + 0.004 * (1 - tt) + (0.010 if tt > 0.75 else 0.0)) for tt in (0.05, 0.22, 0.42, 0.62, 0.82, 0.97)]
    rings += [shin_ring(tt, N, e) for tt, e in ((0.08, 0.030), (0.17, 0.020))]  # (to just below the knee: at mid-calf the legs all but touch, and the two cuffs met as a bar, the user saw)
    ring_loft(g, "Canvas", rings[:6], thigh_axis)
    ring_loft(g, "Canvas", rings[5:], shin_axis)
    # rolled up at mid-calf: a thick fold
    roll = [shin_ring(tt, N, e) for tt, e in ((0.14, 0.019), (0.17, 0.024), (0.23, 0.024), (0.26, 0.019))]  # (a little thinner: at a crouch its fold stood out, Fable's third review)
    ring_loft(g, "Rolled", roll, shin_axis)
    # a leather patch on the knee, its edge stitched: painted on the canvas (as plates over it they stood off the knee
    # at a crouch, Fable's third review: "floating plates")
    knees.append([thigh(tt, math.radians(-55 + 110 * k / 4), 0.014) for k in range(5) for tt in (0.84,)] + [thigh(1.0, math.radians(55), 0.014), shin(0.13, math.radians(55), 0.013)]
                 + [shin(0.13, math.radians(55 - 110 * k / 4), 0.013) for k in range(5)] + [shin(0.13, math.radians(-55), 0.013), thigh(1.0, math.radians(-55), 0.014), thigh(0.84, math.radians(-55), 0.014)])
    knee_mid.append(thigh(1.0, 0.0, 0.026))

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

# ---- on the ground: the breeches folded flat, their two legs side by side, the cuffs rolled at their ends, the knee
# patches on them, the drawstring along the waist knotted, its ends lying out (made apart, far off; Fable's second
# review: laid flat they were a hollow shell; its third: rolled, they were the cape's same cylinder) ----
G = Vector((4.0, 0.0, 0.0))
import _iov
def turned(bm, a, about):
    bm.transform(Matrix.Translation(about) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Translation(-about))
    return bm
waist = slab(G + Vector((0.0, 0.150, 0.0)), 0.30, 0.11, 0.032, sides=16, square=3.5)
legs, cuffs, patches = [], [], []
for side in (-1, 1):
    at = G + Vector((side * 0.075, -0.045, 0.0))
    a = math.radians(-side * 5.0)
    legs.append(turned(slab(at, 0.14, 0.31, 0.028, sides=16, square=3.5, sag=0.004), a, at))
    cuffs.append(turned(_iov.roll(G + Vector((side * 0.075 - side * 0.016, -0.205, -0.004)), 0.15, 0.019, sides=10), a, at))
    patches.append(turned(slab(at + Vector((0.0, -0.040, 0.028)), 0.085, 0.075, 0.005, sides=12, square=2.6), a, at))
link("Canvas", merge([waist] + legs), looks["Canvas"])
link("Rolled", merge(cuffs), looks["Rolled"])
link("Patch", merge(patches), looks["Patch"])
string = [tuple(G + Vector((-0.13 + 0.26 * i / 10, 0.200, 0.030 + 0.003 * math.sin(i)))) for i in range(11)]
ends = [tube([tuple(G + Vector((0.0, 0.200, 0.034))), tuple(G + Vector((side * 0.02, 0.150, 0.036))), tuple(G + Vector((side * 0.04, 0.080, 0.034)))], 0.0055, 5) for side in (-1, 1)]
link("Rope", merge([tube(string, 0.0065, 5), box(tuple(G + Vector((0.0, 0.200, 0.036))), (0.024, 0.020, 0.016))] + ends), looks["Rope"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]

smooth_shading()  # (one rule for every model; the skin carries these normals)
from _paint import paint
marks = []
for ring_pts, mid in zip(knees, knee_mid):
    marks.append(patch(tuple(mid), 0.070, (0.44, 0.31, 0.19), 1.0, part="Canvas", facing=(0, 0, 1), facing_min=0.1))
for side in (-1, 1):
    # the bundle's legs' fold lines and a stitched seam down each
    marks.append(stroke([tuple(G + Vector((side * 0.075 + side * 0.002 * k, 0.09 - 0.05 * k, 0.029))) for k in range(6)], 0.0030, (0.24, 0.21, 0.17), part="Canvas", depth=0.02))
paint(out, "deckhandtrousers", 256, up=(0.0, 1.0, 0.0), grain=0.5, marks=marks)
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
