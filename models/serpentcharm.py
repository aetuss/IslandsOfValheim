# The Serpent Charm: a sea serpent curled round biting its own tail, holding in its ring a great serpent scale
# (the charm is made of serpent scales), hung on a leather cord. The same from either face, as it may fall on
# either (the user's, 2026-12-11: the first, a bone disc with a serpent coiled on it, didn't please).
#   blender --background --factory-startup --python models/serpentcharm.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

body = material("IoV_CharmSerpent", (0.20, 0.38, 0.26), 0.75)
belly = material("IoV_CharmBelly", (0.66, 0.58, 0.34), 0.80)
scale = material("IoV_CharmScale", (0.14, 0.44, 0.52), 0.55, glow=(0.012, 0.050, 0.062))
cord = material("IoV_CharmCord", (0.34, 0.22, 0.12), 0.95)

MIDDLE = 0.050        # the charm's middle's height (standing; its faces look to -Y and +Y)
RING = 0.034          # the serpent's ring's radius, to the middle of its body
def at(a, r=RING, y=0.0):
    # a point round the ring, a measured from the top, going round to the right
    return (r * math.sin(a), y, MIDDLE + r * math.cos(a))

# the serpent: from its tail (thin, at the top, a little left of it) round to the right and down, up the left,
# thickening to its neck, its head on its tail at the top
TAIL, NECK = -0.55, TAU - 1.0
steps = 30
points, radii = [], []
for s in range(steps + 1):
    t = s / steps
    a = TAIL + (NECK - TAIL) * t
    points.append(at(a))
    radii.append(0.0012 + 0.0040 * math.sin(min(1.0, t * 1.35) * math.pi / 2) - 0.0008 * max(0.0, t - 0.88) / 0.12)
link("Serpent", flat_tube(points, radii, sides=6), body, smooth=False)

# the dark bands across its back, every few rings, as a sea serpent's (so it reads as a serpent, not a hoop)
bands = []
for s in range(3, steps - 1, 3):
    seg = [points[s], tuple(Vector(points[s]) + (Vector(points[s + 1]) - Vector(points[s])) * 0.55)]
    bands.append(flat_tube(seg, radii[s] * 1.12, sides=6))
link("Bands", merge(bands), material("IoV_CharmBands", (0.09, 0.19, 0.14), 0.8), smooth=False)

# its belly: a band of pale scales along the ring's inside, where the body meets the scale it holds
inner = [at(TAIL + (NECK - TAIL) * s / steps, RING - radii[s] * 0.62) for s in range(4, steps)]
link("Belly", flat_tube(inner, [radii[s] * 0.48 for s in range(4, steps)], sides=4), belly, smooth=False)

# the head: a long wedge from the neck, leaning in, its jaw over the tail's tip; a ridge for its brow
neck = Vector(points[-1])
ahead = (Vector(at(NECK + 0.05)) - Vector(at(NECK - 0.05))).normalized()
inward = (Vector((0.0, 0.0, MIDDLE)) - neck)
inward.y = 0.0
inward.normalize()
across = Vector((0.0, 1.0, 0.0))
head = bmesh.new()
w, h = 0.0075, 0.0072
back = [neck + across * sy * w + (-inward) * sz * h for sy, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
mid = [neck + ahead * 0.010 + across * sy * w * 1.25 + (-inward) * sz * h * 1.05 + inward * 0.0015 for sy, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
tip = [neck + ahead * 0.024 + across * sy * w * 0.40 + (-inward) * sz * h * 0.30 + inward * 0.0045 for sy, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
rings = [[head.verts.new(p) for p in ring] for ring in (back, mid, tip)]
for a, b in zip(rings, rings[1:]):
    for s in range(4):
        t = (s + 1) % 4
        head.faces.new((a[s], a[t], b[t], b[s]))
head.faces.new(list(reversed(rings[0])))
head.faces.new(rings[-1])
bmesh.ops.recalc_face_normals(head, faces=head.faces)
link("Head", head, material("IoV_CharmHead", (0.15, 0.30, 0.21), 0.75), smooth=False)

# its eyes: a small gold bead on each side of the head
eyes = []
for side in (-1, 1):
    c = neck + ahead * 0.011 + across * side * w * 1.22 + (-inward) * h * 0.35
    eyes.append(box(tuple(c), (0.0034, 0.0020, 0.0034)))
link("Eyes", merge(eyes), material("IoV_CharmEyes", (0.92, 0.70, 0.22), 0.5, glow=(0.10, 0.06, 0.01)), smooth=False)

# the scale it holds: a broad scale, round above and pointed below, ridged down its middle on both faces
outline = []
n = 12
for i in range(n):
    a = TAU * i / n
    r = 0.0285 * (1.0 - 0.18 * max(0.0, -math.cos(a)) ** 2)
    x, z = r * math.sin(a), r * math.cos(a)
    if math.cos(a) < -0.3:
        x *= 0.78
    outline.append((x, z))
sc = bmesh.new()
edge = [sc.verts.new((x, 0.0, MIDDLE + z)) for x, z in outline]
faces_rings = []
for side in (-1, 1):
    mid_ring = [sc.verts.new((x * 0.55, side * 0.0045, MIDDLE + z * 0.62)) for x, z in outline]
    top = sc.verts.new((0.0, side * 0.0068, MIDDLE + 0.002))
    for i in range(n):
        j = (i + 1) % n
        sc.faces.new((edge[i], edge[j], mid_ring[j], mid_ring[i]))
        sc.faces.new((mid_ring[i], mid_ring[j], top))
bmesh.ops.recalc_face_normals(sc, faces=sc.faces)
link("Scale", sc, scale, smooth=False)

# the cord: a leather loop from the top of the ring, to hang it by
loop = [(0.0085 * math.sin(TAU * i / 8), 0.0, MIDDLE + RING + 0.012 + 0.0105 * math.cos(TAU * i / 8)) for i in range(8)]
link("Cord", flat_tube(loop, 0.0021, sides=4, closed=True), cord, smooth=False)

export(out, "serpentcharm", icon_from=(0.18, -0.62, 0.22), icon_roll=-14.0, size=0.17)  # (the game's serpent scale it stands in for is small: on the ground it was hard to see)
pictures(out, "serpentcharm", (0.0, 0.0, MIDDLE + 0.006), 0.12)
