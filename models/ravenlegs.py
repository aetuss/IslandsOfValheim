# The Raven's Leggings (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): dark wool trousers to the
# ankle, soft leather boot shafts from the calf down wrapped round with leather thongs (the feet below are the game's
# body, painted in the boots' leather: the item's colouring). Made as the Einherjar's greaves are (on the game's
# skeleton, painted); worn under the jerkin, its tabs over them.
#   blender --background --factory-startup --python models/ravenlegs.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
from _tailor import Tailor
from _gear import proof, LegSides
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
t = Tailor(body, g)
sides = LegSides(g)
thighs = []

HIPS = {0, 1, 45, 49}
seat = [t.ring(y, 0.020, bones=HIPS, count=20) for y in (1.045, 1.00, 0.955, 0.915)]
ring_loft(g, "Wool", seat, t.from_spine, closed=False)
shins = []
for up, knee, foot, tb, sb, other in (("LeftUpLeg", "LeftLeg", "LeftFoot", {45, 46}, {46, 47}, {49, 50, 51, 52}), ("RightUpLeg", "RightLeg", "RightFoot", {49, 50}, {50, 51}, {45, 46, 47, 48})):
    sides.start()
    thigh, thigh_axis, thigh_ring = t.limb(up, knee, tb, far=0.3, exclude=other)
    shin, shin_axis, shin_ring = t.limb(knee, foot, sb, far=0.3, exclude=other)
    NR = 10
    rings = [thigh_ring(tt, NR, 0.020 + 0.004 * (1 - tt) + (0.010 if tt > 0.75 else 0.0)) for tt in (0.05, 0.22, 0.42, 0.62, 0.82, 0.97)]
    # (below the knee each way measured on its own, the calf's back included: the Einherjar's greaves)
    rings += [shin_ring(0.08, NR, 0.036)] + [[shin(tt, math.tau * k / NR, e, least=0.04) for k in range(NR)] for tt, e in ((0.20, 0.020), (0.40, 0.019), (0.55, 0.019))]
    ring_loft(g, "Wool", rings[:6], thigh_axis)
    ring_loft(g, "Wool", rings[5:], shin_axis)
    # the boot's soft shaft from the calf to the ankle, over the trousers, its top turned a little out
    boot = [[shin(tt, math.tau * k / NR, e, least=0.04) for k in range(NR)] for tt, e in ((0.46, 0.026), (0.50, 0.034), (0.62, 0.032), (0.78, 0.030), (0.90, 0.030), (0.94, 0.026))]
    ring_loft(g, "BootLeather", boot, shin_axis)
    shins.append(shin)
    thighs.append(thigh)
    sides.done(up == "LeftUpLeg")

LEFT_LEG, RIGHT_LEG = {0, 45, 46, 47}, {0, 49, 50, 51}
def legs_follow(part, p, w):
    left = sides.left(p)
    left = (p.x < 0) if left is None else left
    if p.y < 0.93:
        return body.weights_at(p, bones=LEFT_LEG if left else RIGHT_LEG)
    return w

looks = {"Wool": material("IoV_RavenTrouserWool", (0.21, 0.21, 0.22), 0.92),  # (neutral: denim blue in the sun, Fable's eighth review)
         "BootLeather": material("IoV_RavenBootLeather", (0.29, 0.25, 0.23), 0.82)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: folded flat, the two legs side by side, the boot shafts rolled at their ends ----
G = Vector((4.0, 0.0, 0.0))
import _iov
def turned(bm, a, about):
    bm.transform(Matrix.Translation(about) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Translation(-about))
    return bm
waist = slab(G + Vector((0.0, 0.160, 0.0)), 0.30, 0.10, 0.030, sides=16, square=3.5)
legs, cuffs = [], []
for side in (-1, 1):
    at = G + Vector((side * 0.078, -0.050, 0.0))
    a = math.radians(-side * 5.0)
    legs.append(turned(slab(at, 0.14, 0.34, 0.028, sides=16, square=3.5, sag=0.004), a, at))
    cuffs.append(turned(_iov.roll(G + Vector((side * 0.078 - side * 0.016, -0.205, -0.004)), 0.15, 0.030, sides=10), a, at))
link("Wool", merge([waist] + legs), looks["Wool"])
link("BootLeather", merge(cuffs), looks["BootLeather"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: the thongs wound crossing round each boot shaft, a stitched seam down each leg, mud low down
marks = []
for shin in shins:
    for k in range(5):
        tt = 0.52 + 0.08 * k
        a_pts = [tuple(shin(tt + 0.05 * (a / 180.0), math.radians(a), 0.036, least=0.04)) for a in range(-180, 181, 15)]
        b_pts = [tuple(shin(tt + 0.05 * (-a / 180.0), math.radians(a), 0.036, least=0.04)) for a in range(-180, 181, 15)]
        marks.append(stroke(a_pts, 0.010, (0.17, 0.14, 0.12), part="BootLeather", depth=0.03))
        marks.append(stroke(b_pts, 0.010, (0.17, 0.14, 0.12), part="BootLeather", depth=0.03))
marks.append(band((0, 1, 0), 0.0, 0.30, (0.20, 0.20, 0.22), 0.4, part="Wool"))
# the wool's folds at the thigh and over the knee, a few dark creases (an unpainted tube, Fable's eighth review)
for thigh in thighs:
    for tt, a0, a1 in ((0.35, -0.9, -0.2), (0.55, 0.3, 1.0), (0.80, -0.6, 0.2), (0.93, -0.4, 0.5)):
        marks.append(stroke([tuple(thigh(tt, a0, 0.024)), tuple(thigh(tt + 0.07, (a0 + a1) / 2, 0.025)), tuple(thigh(tt + 0.03, a1, 0.024))], 0.006, (0.16, 0.15, 0.15), part="Wool", depth=0.03))
paint(out, "ravenlegs", 512, up=(0.0, 1.0, 0.0), grain=0.5, marks=marks)
g.write_objects(out, "ravenlegs", body, worn, adjust=legs_follow)

proof(body, "rlegs", ground, (("front", (0.0, 0.6, 4.0), (0.0, 0.6, 0.0)), ("back", (0.0, 0.6, -4.0), (0.0, 0.6, 0.0)), ("side", (4.0, 0.6, 0.0), (0.0, 0.6, 0.0))), 1.3, (600, 900))

export_icon_shape(out, "ravenlegs", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "ravenlegs", icon_from=(0.22, -1.0, 0.12), icon_roll=0.0, length=0.48, painted=True)
pictures(out, "ravenlegs", (0.0, 0.0, 0.06), 0.5)
