# Hermóðr's Honey ("the honey Hermóðr always carried on his rides"): a small pot turned from birch, its lid set
# aside askew, golden honey brimming and run over its rim in thick drips, a wooden dipper standing in it, a strip
# of red cloth tied round its neck for a rider's pack.
#   blender --background --factory-startup --python models/hermodhoney.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()

SIDES = 12
POT = [(0.0, 0.0), (0.042, 0.0), (0.050, 0.008), (0.056, 0.040), (0.053, 0.070), (0.046, 0.084), (0.047, 0.094),
       (0.043, 0.096), (0.037, 0.080), (0.0, 0.080)]
def r_at(z):
    for (r0, z0), (r1, z1) in zip(POT[:7], POT[1:7]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0
link("Wood", lathe(POT, SIDES, wobble=lambda a, z: 1.0 + 0.015 * math.sin(3 * a + 1.1)), material("IoV_HoneyPotBirch", (0.62, 0.47, 0.30), 0.85), smooth=False)

# the honey: a domed top just over the rim, and thick drips run down the side
honey = []
honey.append(lathe([(0.0, 0.088), (0.040, 0.088), (0.044, 0.095), (0.030, 0.101), (0.0, 0.104)], SIDES))
for a0, length in ((0.4, 0.042), (2.4, 0.026), (4.3, 0.034)):
    pts = []
    for k in range(5):
        z = 0.094 - length * k / 4
        r = r_at(z) * (1.0 + 0.015 * math.sin(3 * a0 + 1.1)) + 0.0008  # (close on the wood)
        pts.append((r * math.cos(a0), r * math.sin(a0), z))
    d = tube(pts, 0.0034, 5)
    for i, v in enumerate(d.verts):
        ring = i // 5
        p = Vector(pts[min(ring, 4)])
        v.co = p + (v.co - p) * (0.8 + 0.5 * ring / 4)
    honey.append(d)
link("Honey", merge(honey), material("IoV_HoneyGold", (0.92, 0.62, 0.14), 0.15, glow=(0.08, 0.04, 0.0)), smooth=False)

# the dipper standing in it: a handle and its grooved head in the honey
dipper = [tube([(0.004, 0.004, 0.070), (0.018, 0.012, 0.150)], 0.0058, 6)]
for k in range(3):
    dipper.append(lathe([(0.0, -0.004), (0.010, -0.004), (0.011, 0.0), (0.010, 0.004), (0.0, 0.004)], 8))
    for v in dipper[-1].verts:
        v.co = Vector((v.co.x + 0.004, v.co.y + 0.004, v.co.z + 0.080 + 0.010 * k))
link("Dipper", merge(dipper), material("IoV_HoneyDipperWood", (0.56, 0.40, 0.22), 0.9), smooth=False)

# the lid set aside, lying by the pot
lid = lathe([(0.0, 0.0), (0.046, 0.0), (0.048, 0.006), (0.020, 0.010), (0.012, 0.018), (0.0, 0.019)], SIDES)
lean = Matrix.Translation((0.104, -0.018, 0.0)) @ Matrix.Rotation(math.radians(-16), 4, 'Y')  # (lying by the pot, its edge on it: leant up high it seemed to float, Fable's review)
for v in lid.verts:
    v.co = lean @ v.co
link("Lid", lid, material("IoV_HoneyLidBirch", (0.58, 0.44, 0.28), 0.85), smooth=False)

# the red cloth round its neck, its two ends hanging
cloth = [tube([(0.0485 * math.cos(math.tau * i / 12), 0.0485 * math.sin(math.tau * i / 12), 0.082) for i in range(12)], 0.0045, 4, closed=True)]
cloth.append(box((-0.012, -0.052, 0.068), (0.010, 0.004, 0.026), 0.2))
cloth.append(box((0.004, -0.053, 0.064), (0.010, 0.004, 0.030), -0.25))
link("Cloth", merge(cloth), material("IoV_HoneyClothRed", (0.62, 0.18, 0.14), 0.95), smooth=False)

marks = [band((0, 0, 1), 0.0, 0.012, (0.40, 0.28, 0.16), 0.6, part="Pot"),
         patch((0.03, -0.05, 0.05), 0.03, (0.76, 0.52, 0.20), 0.55, part="Pot")]  # (dirt at its foot, a honey smear)
export(out, "hermodhoney", icon_from=(0.30, -0.65, 0.45), icon_roll=-14.0, length=0.32, marks=marks)  # (beside the game's honey and bread: Fable's scale chart)
pictures(out, "hermodhoney", (0.0, 0.0, 0.07), 0.18)
