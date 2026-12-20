# A wicker basket of great eggs (3.0.0's islets: the Meadows eagle pillar, the egg-gatherers' camp at its foot): a
# round basket woven of withies (upright stakes, the weave wound round them in rows, a rolled rim, a bowed handle),
# three of the eagle's eggs in it, as big as the nest's. Made standing: z up, metres, its foot's middle at 0.
#   blender --background --factory-startup --python models/eggbasket.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(77)

R0, R1, H = 0.28, 0.36, 0.40          # the basket's foot and mouth, its height
def radius(z):
    return R0 + (R1 - R0) * (z / H) ** 0.8

weave = []
# the floor
floor = lathe([(0.0, 0.0), (R0 - 0.01, 0.0), (R0 - 0.01, 0.03), (0.0, 0.03)], 16)
weave.append(floor)
# the rows wound round, each a little proud of the last
for k in range(14):
    z = 0.035 + k * (H - 0.06) / 13
    r = radius(z) + 0.004 * (k % 2)
    pts = [(r * math.cos(TAU * j / 28), r * math.sin(TAU * j / 28), z + 0.006 * math.sin(TAU * j / 7 + k)) for j in range(28)]
    weave.append(tube(pts, 0.014, 4, closed=True))
# the stakes up through them
stakes = []
for j in range(16):
    a = TAU * j / 16
    pts = [(radius(z) * math.cos(a), radius(z) * math.sin(a), z) for z in (0.0, H * 0.5, H - 0.01)]
    stakes.append(tube(pts, 0.011, 4))
# the rim, rolled, and the handle bowed over
rim = [tube([((R1 + 0.01) * math.cos(TAU * j / 24), (R1 + 0.01) * math.sin(TAU * j / 24), H) for j in range(24)], 0.025, 6, closed=True)]
handle = [tube([(R1 * math.cos(math.pi * i / 10), 0.0, H + 0.32 * math.sin(math.pi * i / 10)) for i in range(11)], 0.02, 6)]
link("Weave", merge(weave + stakes), from_library("IoV_EggBasketWicker_braid", ((0.56, 0.45, 0.29), 0.95, 0.0)))
link("Rim", merge(rim + handle), from_library("IoV_EggBasketRim_braid", ((0.50, 0.39, 0.25), 0.95, 0.0)))

# the eggs: three, heaped, one leaning on the others
eggs = []
for (x, y, z, tilt, turn) in ((-0.09, -0.06, 0.06, 1.25, 0.3), (0.10, 0.02, 0.06, 1.35, 2.0), (0.0, 0.08, 0.2, 0.7, 4.2)):
    e = lathe([(0.0, 0.0), (0.07, 0.02), (0.11, 0.09), (0.115, 0.16), (0.09, 0.23), (0.05, 0.27), (0.0, 0.28)], 12)
    ct, st = math.cos(tilt), math.sin(tilt)
    cr, sr = math.cos(turn), math.sin(turn)
    for v in e.verts:
        vx, vy, vz = v.co
        vz -= 0.14
        vy, vz = vy * ct - vz * st, vy * st + vz * ct
        vx, vy = vx * cr - vy * sr, vx * sr + vy * cr
        v.co = Vector((x + vx, y + vy, z + 0.12 + vz))
    bmesh.ops.recalc_face_normals(e, faces=e.faces)
    eggs.append(e)
link("Eggs", merge(eggs), from_library("IoV_EggBasketEggs_shell", ((0.80, 0.76, 0.66), 0.7, 0.0)))

link("Col", box((0.0, 0.0, H / 2), (2 * R1 + 0.04, 2 * R1 + 0.04, H)), from_library("IoV_EggBasketCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
export(out, "eggbasket", icon_from=(0.5, -0.8, 0.6), icon_roll=0.0, texture=256)
bpy.data.objects["Col"].hide_render = True
pictures(out, "eggbasket", (0.0, 0.0, 0.3), 1.0)
