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

# the wayfinder's lines cut in its face: a ring, eight arms, a small rune mark at each arm's end, alight
lines = []
cz = face_z + 0.0025
ring = [(0.016 * math.cos(math.tau * i / 10), 0.016 * math.sin(math.tau * i / 10), cz) for i in range(10)]
lines.append(tube(ring, 0.0018, 4, closed=True))
for k in range(8):
    a = math.tau * k / 8 + 0.2
    reach = 0.040 if k % 2 == 0 else 0.032
    p0 = (0.018 * math.cos(a), 0.018 * math.sin(a), cz)
    p1 = (reach * math.cos(a), reach * math.sin(a), cz)
    lines.append(tube([p0, p1], 0.0016, 4))
    side = (-math.sin(a) * 0.006, math.cos(a) * 0.006)
    lines.append(tube([(p1[0] - side[0], p1[1] - side[1], cz), (p1[0] + side[0], p1[1] + side[1], cz)], 0.0015, 4))
link("Runes", merge(lines), material("IoV_ShardRunes", (0.40, 0.90, 0.80), 0.5, glow=(0.10, 0.36, 0.32)), smooth=False)

# barnacles round its edge and a little weed on one end
barns = []
for k in range(9):
    i = rnd.randrange(len(outline))
    x, y = outline[i]
    s = rnd.uniform(0.004, 0.007)
    c = lathe([(0.0, 0.0), (s, 0.0), (s * 0.8, s * 0.9), (s * 0.35, s * 1.1), (0.0, s * 0.8)], 6)
    for v in c.verts:
        v.co = Vector((x * 0.96 + v.co.x, y * 0.96 + v.co.y, 0.012 + rnd.uniform(0, 0.008) + v.co.z))
    barns.append(c)
link("Barnacles", merge(barns), material("IoV_ShardBarnacles", (0.80, 0.78, 0.70), 0.8), smooth=False)
weed = []
for k in range(2):
    weed.append(tube([(-0.058, -0.008 + k * 0.014, 0.022), (-0.072 - 0.004 * k, -0.012 + k * 0.016, 0.012), (-0.080 - 0.003 * k, -0.022 + k * 0.020, 0.003)], 0.0020, 4))
link("Weed", merge(weed), material("IoV_ShardWeed", (0.18, 0.28, 0.14), 0.6), smooth=False)

export(out, "seachart", icon_from=(0.30, -0.45, 0.85), icon_roll=-18.0, length=0.17)
pictures(out, "seachart", (0.0, 0.0, 0.015), 0.16)
