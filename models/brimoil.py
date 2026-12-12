# Brim Oil ("the Brim Folk kept their beacons burning with this"): a round-bellied clay oil flask, dark red-brown,
# a narrow neck stopped with a wooden plug under a leather cap tied with cord; amber oil run down its side from the
# lip, glistening; a flame scratched into its belly and filled with the oil, warm with its light.
#   blender --background --factory-startup --python models/brimoil.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

SIDES = 12
BODY = [(0.0, 0.0), (0.030, 0.0), (0.050, 0.010), (0.064, 0.034), (0.068, 0.062), (0.060, 0.092), (0.040, 0.114),
        (0.020, 0.126), (0.016, 0.150), (0.022, 0.158), (0.020, 0.163), (0.0, 0.163)]

def r_at(z):
    for (r0, z0), (r1, z1) in zip(BODY, BODY[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0

def by_hand(a, z):
    return 1.0 + 0.025 * math.sin(2 * a + 0.5) * math.cos(30 * z) + 0.012 * math.sin(5 * a)

link("Clay", lathe(BODY, SIDES, wobble=by_hand), material("IoV_OilClay", (0.46, 0.25, 0.15), 0.85), smooth=False)

# the plug and its leather cap, tied with cord
link("Wood", lathe([(0.0, 0.150), (0.013, 0.150), (0.014, 0.172), (0.0, 0.174)], 8), material("IoV_OilPlugWood", (0.50, 0.36, 0.20), 0.9), smooth=False)
cap = lathe([(0.0, 0.156), (0.030, 0.150), (0.033, 0.156), (0.022, 0.172), (0.0, 0.178)], 9,
            wobble=lambda a, z: 1.0 + 0.16 * max(0.0, math.sin(4 * a)) * max(0.0, 0.162 - z) * 60)
link("Leather", cap, material("IoV_OilCapLeather", (0.30, 0.19, 0.11), 0.8), smooth=False)
cord = [(0.0215 * math.cos(math.tau * i / 10), 0.0215 * math.sin(math.tau * i / 10), 0.154) for i in range(10)]
link("Cord", merge([tube(cord, 0.0045, 5, closed=True), tube([(0.0, -0.024, 0.154), (0.005, -0.032, 0.140), (0.003, -0.036, 0.124)], 0.0040, 5)]),
     material("IoV_OilCordRope", (0.60, 0.52, 0.36), 1.0), smooth=False)

# the oil: one drip run down from the lip, close on the clay (its glistening round the lip is painted: marks)
oil = []
a0 = 0.7
pts = []
for k in range(6):
    z = 0.156 - 0.050 * k / 5
    r = r_at(z) * by_hand(a0, z) + 0.0012
    pts.append((r * math.cos(a0), r * math.sin(a0), z))
drip = tube(pts, 0.0038, 5)
for i, v in enumerate(drip.verts):  # (thicker at its end, as a drop gathers)
    ring = i // 5
    p = Vector(pts[min(ring, len(pts) - 1)])
    v.co = p + (v.co - p) * (0.7 + 0.6 * ring / (len(pts) - 1))
oil.append(drip)
link("Oil", merge(oil), material("IoV_OilAmber", (0.92, 0.58, 0.16), 0.25), smooth=False)  # (no light of its own: only the flame glows, Fable's second review)
# a flame scratched into its belly, filled with the oil: painted, glowing (Fable's review: as a hair-thin tube it
# was illegible); and the oil's sheen round the lip
flame = [(0.0, 0.030), (-0.014, 0.050), (-0.006, 0.068), (0.002, 0.058), (0.010, 0.084), (0.016, 0.056), (0.008, 0.036), (0.0, 0.030)]
pts = []
for x, z in flame:
    r = r_at(z) * by_hand(-math.pi / 2, z)
    pts.append((x, -r, z))
marks = [stroke(pts, 0.0075, (0.95, 0.62, 0.20), glow=(0.55, 0.26, 0.04), part="Clay", facing=(0, -1, 0)),
         stroke([(0.002, -r_at(z) * by_hand(-math.pi / 2, z), z) for z in (0.040, 0.052, 0.064)], 0.007, (0.95, 0.62, 0.20), glow=(0.55, 0.26, 0.04), part="Clay", facing=(0, -1, 0)),
         band((0, 0, 1), 0.140, 0.163, (0.80, 0.50, 0.14), part="Clay"),
         patch((0.03, 0.03, 0.13), 0.035, (0.70, 0.42, 0.12), 0.6, part="Clay")]

export(out, "brimoil", icon_from=(0.30, -0.65, 0.35), icon_roll=-14.0, size=0.26, marks=marks)  # (as tall as the game's mead)
pictures(out, "brimoil", (0.0, 0.0, 0.085), 0.18)