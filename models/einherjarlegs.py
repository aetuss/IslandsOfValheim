# The Einherjar's Greaves (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): dark wool trousers to the
# ankle; steel knee cops and greaves over the shins, held with leather straps; the turned-down tops of leather boots
# over them at the ankle (the feet below are the game's body, painted in the boots' leather: the item's colouring).
# Made as the Deckhand's trousers are (on the game's skeleton, painted); worn under the hauberk, its tabs over them.
#   blender --background --factory-startup --python models/einherjarlegs.py -- <out folder>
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
SHINS = {}

# the seat: round the hips from the waist down to the fork, then each leg on its own
seat = [t.ring(y, 0.020, bones=HIPS, count=20) for y in (1.045, 1.00, 0.955, 0.915)]
ring_loft(g, "Wool", seat, t.from_spine, closed=False)
straps = []
for up, knee, foot, tb, sb, other in (("LeftUpLeg", "LeftLeg", "LeftFoot", {45, 46}, {46, 47}, {49, 50, 51, 52}), ("RightUpLeg", "RightLeg", "RightFoot", {49, 50}, {50, 51}, {45, 46, 47, 48})):
    sides.start()
    thigh, thigh_axis, thigh_ring = t.limb(up, knee, tb, far=0.3, exclude=other)
    shin, shin_axis, shin_ring = t.limb(knee, foot, sb, far=0.3, exclude=other)
    SHINS[body.bones.index(knee)] = shin_axis
    NR = 10
    # (well off the leg, more at the knee: the body's own leg came through in black shards at a crouch, Fable's
    # fourth review on the Deckhand's)
    rings = [thigh_ring(tt, NR, 0.020 + 0.004 * (1 - tt) + (0.010 if tt > 0.75 else 0.0)) for tt in (0.05, 0.22, 0.42, 0.62, 0.82, 0.97)]
    # (below the knee each way measured on its own, the calf's back included: the ring's median clamp took the calf's
    # bulge back in, and the skin showed behind it)
    rings += [shin_ring(0.08, NR, 0.036)] + [[shin(tt, math.tau * k / NR, e, least=0.04) for k in range(NR)] for tt, e in ((0.20, 0.020), (0.40, 0.019), (0.60, 0.019), (0.80, 0.020), (0.90, 0.022))]
    ring_loft(g, "Wool", rings[:6], thigh_axis)
    ring_loft(g, "Wool", rings[5:], shin_axis)
    # the greave: a steel shell over the shin's front and sides, from below the knee to above the ankle
    greave = [[shin(tt, math.radians(-105 + 210 * k / 8), e) for k in range(9)] for tt, e in ((0.16, 0.036), (0.30, 0.040), (0.50, 0.039), (0.68, 0.036), (0.80, 0.033))]
    ring_loft(g, "Greave", greave, shin_axis, closed=False)
    t.trim(list(greave[0]), "Edge", r=0.006)
    # the knee cop: a little dome over the knee, on the shin's bone alone (a plate on both bones floated off the
    # knee at a crouch, the Deckhand's patches)
    # (from the trousers' own rings round the knee, measured, pushed further out at the front: from a bone's least reach
    # it sat inside the trousers' knee)
    cop = [[shin_ring(tt, 12, e)[k] for k in (10, 11, 0, 1, 2)] for tt, e in ((-0.07, 0.044), (0.0, 0.064), (0.08, 0.064), (0.16, 0.048))]
    ring_loft(g, "Knee", cop, shin_axis, closed=False)
    t.trim(list(cop[0]) , "Edge", r=0.006)
    t.trim(list(cop[-1]), "Edge", r=0.006)
    # the boots' turned-down tops round the ankle, over the trousers' end and the greave's foot
    cuff = [[shin(tt, math.tau * k / NR, e, least=0.04) for k in range(NR)] for tt, e in ((0.78, 0.042), (0.81, 0.050), (0.90, 0.048), (0.93, 0.036))]
    ring_loft(g, "BootLeather", cuff, shin_axis)
    straps.append((shin, shin_axis))
    thighs.append(thigh)
    sides.done(up == "LeftUpLeg")

LEFT_LEG, RIGHT_LEG = {0, 45, 46, 47}, {0, 49, 50, 51}
def legs_follow(part, p, w):
    left = sides.left(p)
    left = (p.x < 0) if left is None else left
    # the knee cop on the shin's bone alone
    if part == "Knee":
        bone = 46 if left else 50
        return [(bone, 1.0), (0, 0.0), (0, 0.0), (0, 0.0)]
    if part == "Edge" and p.y > 0.42 and p.y < 0.68:
        bone = 46 if left else 50
        return [(bone, 1.0), (0, 0.0), (0, 0.0), (0, 0.0)]
    # below the fork, each leg's own: the weights of its own leg's skin only (the left leg is at -x)
    if p.y < 0.93:
        return body.weights_at(p, bones=LEFT_LEG if left else RIGHT_LEG)
    return w

looks = {"Wool": material("IoV_EinherjarTrouserWool", (0.25, 0.23, 0.22), 0.92),  # (khaki in the sun at 0.32, Fable's eighth review; its second: black at 0.2)
         "Greave": material("IoV_EinherjarGreaveSteel", (0.35, 0.35, 0.36), 0.70, 0.25),  # (neutral, little of a mirror: sky-blue in the sun, Fable's eighth review)
         "Knee": material("IoV_EinherjarKneeSteel", (0.35, 0.35, 0.36), 0.70, 0.25),
         "Edge": material("IoV_EinherjarEdgeIron", (0.34, 0.34, 0.34), 0.70, 0.25),
         "BootLeather": material("IoV_EinherjarBootLeather", (0.29, 0.21, 0.15), 0.82)}  # (orange in the sun at 0.36, Fable's eighth review)
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: the trousers folded flat, their two legs side by side, a greave and its knee cop on each, the
# boots' cuffs at their ends (made apart, far off; as the Deckhand's bundle) ----
G = Vector((4.0, 0.0, 0.0))
import _iov
def turned(bm, a, about):
    bm.transform(Matrix.Translation(about) @ Matrix.Rotation(a, 4, "Z") @ Matrix.Translation(-about))
    return bm
waist = slab(G + Vector((0.0, 0.160, 0.0)), 0.30, 0.10, 0.030, sides=16, square=3.5)
legs, cuffs, plates, knees = [], [], [], []
for side in (-1, 1):
    at = G + Vector((side * 0.078, -0.050, 0.0))
    a = math.radians(-side * 5.0)
    legs.append(turned(slab(at, 0.14, 0.34, 0.028, sides=16, square=3.5, sag=0.004), a, at))
    cuffs.append(turned(_iov.roll(G + Vector((side * 0.078 - side * 0.016, -0.225, -0.004)), 0.15, 0.024, sides=10), a, at))
    plates.append(turned(slab(at + Vector((0.0, -0.090, 0.028)), 0.095, 0.15, 0.012, sides=12, square=3.0, sag=-0.02), a, at))
    knees.append(turned(slab(at + Vector((0.0, 0.020, 0.030)), 0.085, 0.075, 0.018, sides=12, square=2.2, sag=-0.02), a, at))
link("Wool", merge([waist] + legs), looks["Wool"])
link("BootLeather", merge(cuffs), looks["BootLeather"])
link("Greave", merge(plates), looks["Greave"])
link("Knee", merge(knees), looks["Knee"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: the greaves' two leather straps crossing round them, their rivets, a ridge down each greave's front, the
# trousers' seams and the wool darker low (mud)
marks = []
for shin, axis in straps:
    for tt in (0.34, 0.62):
        pts = [tuple(shin(tt + 0.05 * math.sin(math.radians(a)), math.radians(a), 0.041)) for a in range(-110, 111, 10)]
        marks.append(stroke(pts, 0.016, (0.30, 0.20, 0.12), part="Greave", depth=0.03))
    marks.append(stroke([tuple(shin(tt, 0.0, 0.041)) for tt in (0.18, 0.4, 0.6, 0.79)], 0.008, (0.62, 0.63, 0.64), part="Greave", depth=0.03))
    for a in (-80, 80):
        marks.append(dots(tuple(shin(0.22, math.radians(a), 0.038)), 0.001, 1, 0.010, (0.64, 0.64, 0.62), part="Greave"))
marks.append(band((0, 1, 0), 0.0, 0.30, (0.18, 0.16, 0.14), 0.5, part="Wool"))
# the wool's folds at the thigh and over the knee, a few dark creases (an unpainted tube, Fable's eighth review)
for thigh in thighs:
    for tt, a0, a1 in ((0.35, -0.9, -0.2), (0.55, 0.3, 1.0), (0.80, -0.6, 0.2), (0.93, -0.4, 0.5)):
        marks.append(stroke([tuple(thigh(tt, a0, 0.024)), tuple(thigh(tt + 0.07, (a0 + a1) / 2, 0.025)), tuple(thigh(tt + 0.03, a1, 0.024))], 0.006, (0.16, 0.15, 0.15), part="Wool", depth=0.03))
paint(out, "einherjarlegs", 512, up=(0.0, 1.0, 0.0), grain=0.5, marks=marks, shine=True)
g.write_objects(out, "einherjarlegs", body, worn, adjust=legs_follow)

proof(body, "legs", ground, (("front", (0.0, 0.6, 4.0), (0.0, 0.6, 0.0)), ("back", (0.0, 0.6, -4.0), (0.0, 0.6, 0.0)), ("side", (4.0, 0.6, 0.0), (0.0, 0.6, 0.0))), 1.3, (600, 900))

export_icon_shape(out, "einherjarlegs", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "einherjarlegs", icon_from=(0.22, -1.0, 0.12), icon_roll=0.0, length=0.48, painted=True)
pictures(out, "einherjarlegs", (0.0, 0.0, 0.06), 0.5)
