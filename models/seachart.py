# The Sea Vegvisir Shard ("a shard of an old Vegvisir, worn smooth by the sea"): a broken piece of a runestone, its
# edges rounded by the waves, grey-green stone with a crust of barnacles and a little weed on its back, and on its
# face the cut lines of the old wayfinder (a ring, its eight arms, a rune at each end) alight with the sea's
# green-blue. Lying on its back, its face up.
#   blender --background --factory-startup --python models/seachart.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(31)

# the shard: an uneven slab, broken edges, worn round, thicker at one end
outline = [(0.070, 0.004), (0.058, 0.046), (0.020, 0.062), (-0.026, 0.058), (-0.064, 0.030), (-0.072, -0.012), (-0.050, -0.050),
           (-0.004, -0.060), (0.040, -0.044), (0.066, -0.026)]
bm = bmesh.new()
def layer(z, k):
    return [bm.verts.new((x * k + rnd.uniform(-0.002, 0.002), y * k + rnd.uniform(-0.002, 0.002), z + 0.004 * (x / 0.07))) for x, y in outline]
bottom = layer(0.0, 0.88)
low = layer(0.010, 1.0)
high = layer(0.022, 0.97)
top = layer(0.028, 0.84)
rings = [bottom, low, high, top]
for r0, r1 in zip(rings, rings[1:]):
    n = len(r0)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
bm.faces.new(list(reversed(bottom)))
bm.faces.new(top)
bmesh.ops.triangulate(bm, faces=bm.faces[:])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
face_z = 0.028
link("Stone", bm, material("IoV_ShardStone", (0.44, 0.47, 0.44), 0.85), smooth=False)

# the wayfinder's lines cut in its face, alight (a ring, eight arms, a mark at each arm's end), barnacles round its
# edge and weed on one end: painted (Fable's review: hair-thin lines and spikes; bolder and brighter, its third: still
# only a carved stone, the wayfinder on it has to be what reads)
cz = face_z
marks = [stroke([(0.017 * math.cos(math.tau * i / 14), 0.017 * math.sin(math.tau * i / 14), cz) for i in range(15)], 0.0070, (0.42, 0.78, 0.70), glow=(0.16, 0.48, 0.42), part="Stone", facing=(0, 0, 1))]
for k in range(8):
    a = math.tau * k / 8 + 0.2
    reach = 0.044 if k % 2 == 0 else 0.035
    p0 = (0.019 * math.cos(a), 0.019 * math.sin(a), cz)
    p1 = (reach * math.cos(a), reach * math.sin(a), cz + 0.004 * reach * math.cos(a) / 0.07)
    marks.append(stroke([p0, p1], 0.0065, (0.42, 0.78, 0.70), glow=(0.16, 0.48, 0.42), part="Stone", facing=(0, 0, 1)))
    side = (-math.sin(a) * 0.007, math.cos(a) * 0.007)
    marks.append(stroke([(p1[0] - side[0], p1[1] - side[1], cz + 0.004 * (p1[0] - side[0]) / 0.07), (p1[0] + side[0], p1[1] + side[1], cz + 0.004 * (p1[0] + side[0]) / 0.07)], 0.0060, (0.42, 0.78, 0.70), glow=(0.16, 0.48, 0.42), part="Stone", facing=(0, 0, 1)))
for k in range(4):
    x, y = outline[rnd.randrange(len(outline))]
    marks.append(dots((x, y, 0.014), 0.022, 7, 0.0045, (0.74, 0.72, 0.64), part="Stone"))
marks.append(patch((-0.066, 0.0, 0.016), 0.03, (0.20, 0.30, 0.16), 0.85, part="Stone"))
marks.append(patch((0.04, 0.03, 0.026), 0.025, (0.50, 0.52, 0.34), 0.45, part="Stone"))  # (lichen)
weed = [tube([(-0.058, -0.008 + k * 0.016, 0.022), (-0.072 - 0.004 * k, -0.012 + k * 0.018, 0.012), (-0.082 - 0.003 * k, -0.022 + k * 0.022, 0.003)], 0.0042, 5) for k in range(2)]
link("Weed", merge(weed), material("IoV_ShardWeed", (0.18, 0.28, 0.14), 0.6), smooth=False)

export(out, "seachart", icon_from=(0.30, -0.45, 0.85), icon_roll=-18.0, length=0.28, marks=marks, texture=256)  # (beside the game's things: Fable's scale chart)
pictures(out, "seachart", (0.0, 0.0, 0.015), 0.16)