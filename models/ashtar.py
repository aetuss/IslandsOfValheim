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
link("Tar", heap, material("IoV_TarBlackGlossy", (0.07, 0.06, 0.06), 0.65), smooth=False)  # (half the gloss: it shone like a mirror, Fable's third review)

def on_heap(x, y):
    # the heap's top at (x, y)
    r = math.hypot(x / 0.074, y / 0.070)
    return 0.020 + 0.060 * math.sqrt(max(0.0, 1 - r * r)) * 0.95

# cracks across it with embers in them, alight, and grey ash lying on it: painted (Fable's review: thin glowing
# tubes and flakes read as a gem's facets, not tar)
marks = []
for k in range(5):
    a = rnd.uniform(0, math.tau)
    pts = []
    for s in range(6):
        t = 0.06 + 0.17 * s
        x = math.cos(a) * 0.066 * t + rnd.uniform(-0.004, 0.004)
        y = math.sin(a) * 0.062 * t + rnd.uniform(-0.004, 0.004)
        pts.append((x, y, on_heap(x, y)))
        a += rnd.uniform(-0.4, 0.4)
    marks.append(stroke(pts, 0.0050, (0.95, 0.42, 0.10), glow=(0.85, 0.22, 0.03), part="Tar"))
marks.append(dots((0.0, 0.0, 0.08), 0.05, 18, 0.0055, (0.50, 0.48, 0.46), part="Tar", facing=(0, 0, 1)))
marks.append(patch((0.01, 0.01, 0.08), 0.03, (0.36, 0.34, 0.33), 0.45, part="Tar"))
marks.append(band((0, 0, 1), 0.032, 0.05, (0.10, 0.08, 0.07), 0.8, part="Wood"))  # (the rim scorched black)
link("Ash", box((0.02, -0.03, on_heap(0.02, -0.03) - 0.002), (0.016, 0.012, 0.006), 0.6), material("IoV_TarAshGrey", (0.56, 0.54, 0.52), 1.0))  # (one chunk of ash, big enough to read)

export(out, "ashtar", icon_from=(0.30, -0.55, 0.65), icon_roll=-14.0, length=0.32, marks=marks, texture=256)  # (beside the game's things: Fable's scale chart)
pictures(out, "ashtar", (0.0, 0.0, 0.04), 0.2)