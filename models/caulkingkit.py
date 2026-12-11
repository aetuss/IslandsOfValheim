# The Caulking Kit: a small wooden bucket of hot tar bound with iron, a wooden caulking spatula standing in the
# tar, a coil of oakum (tarred rope fibre) hung over the rim, and an iron handle.
#   blender --background --factory-startup --python models/caulkingkit.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

wood = material("IoV_CaulkWood", (0.50, 0.33, 0.18), 0.92)
iron = material("IoV_CaulkIron", (0.30, 0.29, 0.28), 0.55, 0.65)
tar = material("IoV_CaulkTar", (0.07, 0.06, 0.05), 0.35)
paddle = material("IoV_CaulkSpatula", (0.66, 0.50, 0.30), 0.92)
oakum = material("IoV_CaulkOakum", (0.62, 0.50, 0.30), 1.0)

SIDES = 10
def staves(a, z):
    # each stave a little proud or sunk: the same for every height, so the staves run straight up
    return 1.0 + 0.03 * math.sin(7.0 * round(a / (TAU / SIDES)) + 2.0)

# the bucket: wider at the top, its wall thick, its inside hollow down to the tar
H, R0, R1 = 0.085, 0.040, 0.048
wall = [(0.0, 0.0), (R0, 0.0), (R1, H), (R1 - 0.006, H), (R0 - 0.004, 0.068), (0.0, 0.068)]
link("Bucket", lathe(wall, SIDES, wobble=staves), wood, smooth=False)

# the tar inside, a little below the rim, with a heap where the spatula stands in it
tar_top = 0.074
link("Tar", lathe([(0.0, 0.066), (R1 - 0.0075, 0.066), (R1 - 0.0065, tar_top), (0.012, tar_top + 0.003), (0.0, tar_top + 0.004)], SIDES, wobble=staves), tar, smooth=False)

# two iron hoops round it, and the handle: an iron bail from side to side, standing up
def r_at(z):
    return R0 + (R1 - R0) * z / H
hoops = [tube([(r_at(z) * 1.04 * math.cos(TAU * i / SIDES), r_at(z) * 1.04 * math.sin(TAU * i / SIDES), z) for i in range(SIDES)], 0.0045, 5, closed=True)
         for z in (0.016, 0.068)]
bail = [(R1 * 1.06 * math.cos(math.pi * i / 10), 0.0, H - 0.008 + 0.045 * math.sin(math.pi * i / 10)) for i in range(11)]
hoops.append(flat_tube(bail, 0.0040, normal=(0.0, 1.0, 0.0), sides=5))
link("Iron", merge(hoops), iron, smooth=False)

# the spatula: a flat blade standing in the tar, leaning out over the rim, its handle round
lean = Vector((0.45, -0.25, 1.0)).normalized()
foot = Vector((0.010, 0.006, tar_top - 0.010))
side = lean.cross(Vector((0.0, 0.0, 1.0))).normalized()
blade = box((0, 0, 0), (0.018, 0.004, 0.050))
handle = tube([(0, 0, 0.022), (0, 0, 0.085)], 0.0045, 6)
sp = merge([blade, handle])
turn = Vector((0.0, 0.0, 1.0)).rotation_difference(lean)
for v in sp.verts:
    v.co = foot + turn @ (v.co + Vector((0.0, 0.0, 0.025)))
link("Spatula", sp, paddle, smooth=False)

# the oakum: a loose coil of rope fibre hung over the rim on the far side, falling down the wall
coil = []
base = Vector((-R1 * 0.92, 0.012, H + 0.002))
for i in range(15):
    t = i / 14
    a = math.pi * 0.95 * t
    coil.append(tuple(base + Vector((-0.016 * math.sin(a), 0.010 * math.sin(2 * a) * 0.4, 0.012 * math.cos(a) - 0.012 - 0.020 * t * t))))
link("Oakum", tube(coil, 0.0052, 5), oakum, smooth=False)

# the staves' joints and tar run down over the rim, painted
marks = []
for i in range(SIDES):
    a = TAU * (i + 0.5) / SIDES
    marks.append(stroke([(r_at(z) * 1.03 * math.cos(a), r_at(z) * 1.03 * math.sin(a), z) for z in (0.002, H - 0.002)], 0.0030, (0.26, 0.17, 0.10), part="Wood"))
for a in (0.9, 2.6, 4.4):
    marks.append(stroke([(r_at(z) * 1.03 * math.cos(a), r_at(z) * 1.03 * math.sin(a), z) for z in (H, H - 0.012, H - 0.020)], 0.0070, (0.08, 0.07, 0.06), part="Wood"))
export(out, "caulkingkit", icon_from=(0.45, -0.60, 0.40), icon_roll=-16.0, size=0.34, marks=marks)  # (it stands in for the game's hammer)
pictures(out, "caulkingkit", (0.0, 0.0, 0.06), 0.14)
