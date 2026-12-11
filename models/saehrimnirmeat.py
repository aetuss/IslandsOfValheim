# Sæhrímnir's meat ("a plate from the Einherjar's table"): a great roast haunch of Valhalla's boar on a round
# wooden trencher, its bone standing out of it, its crust dark and cracked, fat glistening, a sprig of herbs.
#   blender --background --factory-startup --python models/saehrimnirmeat.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()
rnd = random.Random(23)

# the trencher: a thick round board, a raised rim, a little uneven
board = lathe([(0.0, 0.0), (0.150, 0.0), (0.158, 0.010), (0.156, 0.026), (0.140, 0.030), (0.128, 0.020), (0.0, 0.020)], 16,
              wobble=lambda a, z: 1.0 + 0.015 * math.sin(3 * a + 0.7))
link("Wood", board, material("IoV_MeatTrencherWood", (0.50, 0.35, 0.20), 0.9), smooth=False)

# the haunch: a big teardrop lying on its side, the thick end round, narrowing to the shank
HAUNCH = [(0.0, -0.092), (0.066, -0.092), (0.076, -0.080), (0.082, -0.045), (0.083, -0.005), (0.074, 0.030),
          (0.056, 0.060), (0.038, 0.082), (0.026, 0.096), (0.0, 0.100)]
meat = lathe(HAUNCH, 12, wobble=lambda a, z: 1.0 + 0.05 * math.sin(3 * a + 5 * z) + 0.03 * math.sin(7 * a))
lay = Matrix.Rotation(math.radians(90), 4, 'Y')
for v in meat.verts:
    p = lay @ v.co
    v.co = Vector((p.x, p.y * 0.95, p.z * 0.72 + 0.020 + 0.060))
link("Meat", meat, material("IoV_MeatRoastCrust", (0.42, 0.22, 0.10), 0.55), smooth=False)

# the bone out of the shank's end, with its knuckle
bone = tube([(0.090, 0.0, 0.080), (0.130, 0.0, 0.086), (0.150, 0.0, 0.090)], 0.014, 7)
knob = lathe([(0.0, -0.022), (0.016, -0.016), (0.022, 0.0), (0.016, 0.016), (0.0, 0.022)], 8)
for v in knob.verts:
    v.co = Vector((0.160 + v.co.z * 0.8, v.co.y * 1.1, 0.090 + v.co.x))
link("Bone", merge([bone, knob]), material("IoV_MeatBone", (0.86, 0.80, 0.66), 0.7), smooth=False)

# a sprig of herbs on the board
sprig = []
for k in range(4):
    a = 0.4 + k * 0.35
    sprig.append(box((-0.100 + 0.012 * k, -0.085 + 0.006 * k, 0.024), (0.022, 0.008, 0.004), a))
sprig.append(tube([(-0.112, -0.092, 0.023), (-0.060, -0.070, 0.024)], 0.0035, 5))
link("Herbs", merge(sprig), material("IoV_MeatHerbs", (0.30, 0.42, 0.20), 0.9), smooth=False)

# painted (Fable's review: a faceted egg, no fat, sear or cut face): the cut end's pink meat with its fat round it
# and the bone's middle, the crust's sear marks and cracks, fat glistening on top, the board's grain worn dark
marks = [patch((-0.092, 0.0, 0.080), 0.07, (0.62, 0.34, 0.28), 1.0, part="Meat", facing=(-1, 0, 0), facing_min=0.7),
         patch((-0.092, 0.0, 0.080), 0.022, (0.86, 0.80, 0.66), 1.0, part="Meat", facing=(-1, 0, 0), facing_min=0.7),
         stroke([(-0.092, 0.060 * math.cos(math.tau * i / 16), 0.080 + 0.043 * math.sin(math.tau * i / 16)) for i in range(17)], 0.010, (0.82, 0.70, 0.48), part="Meat", facing=(-1, 0, 0), facing_min=0.5)]
for k in range(5):
    x = -0.06 + 0.03 * k
    marks.append(stroke([(x - 0.012, -0.07, 0.14), (x + 0.012, 0.07, 0.14)], 0.0055, (0.16, 0.08, 0.04), part="Meat", facing=(0, 0, 1)))
marks.append(patch((0.0, 0.01, 0.14), 0.045, (0.70, 0.52, 0.28), 0.55, part="Meat", facing=(0, 0, 1)))
marks.append(dots((0.0, 0.0, 0.12), 0.08, 10, 0.004, (0.24, 0.12, 0.05), part="Meat"))
marks.append(patch((0.05, -0.06, 0.02), 0.06, (0.30, 0.20, 0.12), 0.6, part="Wood", facing=(0, 0, 1)))

export(out, "saehrimnirmeat", icon_from=(0.40, -0.60, 0.55), icon_roll=-14.0, length=0.48, marks=marks, texture=256)  # (beside the game's cooked meat: Fable's scale chart)
pictures(out, "saehrimnirmeat", (0.0, 0.0, 0.06), 0.34)
