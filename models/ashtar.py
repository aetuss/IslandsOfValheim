# Ash-sea Tar ("Hafdís's crew tarred their hulls with this to sail the burning sea"): a heavy lump of black tar in a
# scorched wooden bowl, glossy where it is fresh, cracked across with embers still alight in the cracks, ash lying
# grey on it.
#   blender --background --factory-startup --python models/ashtar.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, noise

out = begin()
rnd = random.Random(41)

# the bowl, scorched: a shallow turned bowl, black at its rim, brown below
bowl = lathe([(0.0, 0.0), (0.060, 0.0), (0.082, 0.016), (0.092, 0.040), (0.086, 0.044), (0.074, 0.022), (0.0, 0.016)], 12,
             wobble=lambda a, z: 1.0 + 0.02 * math.sin(4 * a + 0.3))
link("Wood", bowl, material("IoV_TarBowlWoodScorched", (0.30, 0.20, 0.12), 0.9), smooth=False)

# the tar: a heap swelling up out of the bowl, lumpy, glossy black
heap = bmesh.new()
bmesh.ops.create_icosphere(heap, subdivisions=2, radius=1.0)
for v in heap.verts:
    d = v.co.normalized()
    bump = 1.0 + 0.16 * noise.noise(d * 2.2 + Vector((3.1, 1.7, 0.4)))
    v.co = Vector((d.x * 0.074 * bump, d.y * 0.070 * bump, max(0.0, d.z) * 0.060 * bump + 0.020 + min(0.0, d.z) * 0.006))
link("Tar", heap, material("IoV_TarBlackGlossy", (0.07, 0.06, 0.06), 0.30), smooth=False)

def on_heap(x, y):
    # the heap's top at (x, y)
    r = math.hypot(x / 0.074, y / 0.070)
    return 0.020 + 0.060 * math.sqrt(max(0.0, 1 - r * r)) * 0.95

# cracks across it with embers in them, alight
cracks = []
for k in range(4):
    a = rnd.uniform(0, math.tau)
    pts = []
    for s in range(5):
        t = 0.08 + 0.18 * s
        x = math.cos(a) * 0.062 * t + rnd.uniform(-0.004, 0.004)
        y = math.sin(a) * 0.058 * t + rnd.uniform(-0.004, 0.004)
        pts.append((x, y, on_heap(x, y) - 0.0004))  # (in the tar, not on it)
        a += rnd.uniform(-0.35, 0.35)
    cracks.append(tube(pts, 0.0019, 4))
link("Embers", merge(cracks), material("IoV_TarEmbers", (1.00, 0.40, 0.10), 0.5, glow=(0.85, 0.22, 0.03)), smooth=False)

# ash on top: grey flakes
flakes = []
for k in range(12):
    x, y = rnd.uniform(-0.04, 0.04), rnd.uniform(-0.04, 0.04)
    s = rnd.uniform(0.006, 0.012)
    flakes.append(box((x, y, on_heap(x, y) + 0.001), (s, s * 0.8, 0.0025), rnd.uniform(0, math.tau)))
link("Ash", merge(flakes), material("IoV_TarAshGrey", (0.56, 0.54, 0.52), 1.0), smooth=False)

export(out, "ashtar", icon_from=(0.30, -0.55, 0.65), icon_roll=-14.0, length=0.26)  # (as tall as the game's tar lump it was over half a metre across)
pictures(out, "ashtar", (0.0, 0.0, 0.04), 0.2)
