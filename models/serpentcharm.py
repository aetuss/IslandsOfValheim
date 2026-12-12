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
scale = material("IoV_CharmScale", (0.17, 0.33, 0.37), 0.55, glow=(0.010, 0.036, 0.044))  # (a sea serpent's, dark: not candy cyan)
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

# its dark bands across its back and its pale belly along the ring's inside: painted (as geometry they were
# rings stuck on a hoop: Fable's review)
marks = []
for s in range(3, steps - 1, 3):
    p, q = Vector(points[s]), Vector(points[s + 1])
    d = (q - p).normalized()
    out_dir = Vector((p.x, 0.0, p.z - MIDDLE)).normalized()
    marks.append(stroke([tuple(p + out_dir * radii[s] * 1.2 + d * 0.001), tuple(p - out_dir * radii[s] * 0.2 + d * 0.001)], 0.0030, (0.09, 0.19, 0.14), part="Serpent", depth=0.008))
    for y in (-1, 1):
        marks.append(stroke([tuple(p + Vector((0, y * radii[s], 0)) + out_dir * radii[s] * 0.8), tuple(p + Vector((0, y * radii[s], 0)) - out_dir * radii[s] * 0.6)], 0.0030, (0.09, 0.19, 0.14), part="Serpent", depth=0.006))
marks.append(stroke([at(TAIL + (NECK - TAIL) * s / steps, RING - radii[s]) for s in range(4, steps)], 0.0040, (0.66, 0.58, 0.34), part="Serpent", depth=0.006))
# the head: a long wedge from the neck, leaning in, its jaw over the tail's tip; a ridge for its brow
neck = Vector(points[-1])
ahead = (Vector(at(NECK + 0.05)) - Vector(at(NECK - 0.05))).normalized()
inward = (Vector((0.0, 0.0, MIDDLE)) - neck)
inward.y = 0.0
inward.normalize()
across = Vector((0.0, 1.0, 0.0))
head = bmesh.new()
w, h = 0.0105, 0.0100  # (chunkier: Fable's second review, the serpent barely read)
# a wedge, not a box (Fable's third review: "a literal green cube"): six-sided across, flat on top, wide at the
# cheeks behind its eyes, narrowing to a blunt snout; its jaw a line along each side, painted
SECTION = [(1.0, 0.0), (0.55, 1.0), (-0.55, 1.0), (-1.0, 0.0), (-0.55, -0.85), (0.55, -0.85)]  # (across, up)
def section(at, wk, hk, sink):
    return [neck + ahead * at + across * sy * w * wk + (-inward) * sz * h * hk + inward * sink for sy, sz in SECTION]
rings = [[head.verts.new(p) for p in section(*s)] for s in ((0.0, 0.85, 0.85, 0.0), (0.008, 1.35, 1.00, 0.0010), (0.018, 1.05, 0.72, 0.0025), (0.027, 0.62, 0.46, 0.0038), (0.033, 0.30, 0.26, 0.0046))]
for a, b in zip(rings, rings[1:]):
    for s in range(6):
        t = (s + 1) % 6
        head.faces.new((a[s], a[t], b[t], b[s]))
head.faces.new(list(reversed(rings[0])))
head.faces.new(rings[-1])
bmesh.ops.recalc_face_normals(head, faces=head.faces)
link("Head", head, material("IoV_CharmHead", (0.15, 0.30, 0.21), 0.75), smooth=False)

# its eyes, gold and a little alight, and its mouth's line: painted on the head
for side in (-1, 1):
    c = neck + ahead * 0.011 + across * side * w * 1.25 + (-inward) * h * 0.35
    marks.append(dots(tuple(c), 0.003, 1, 0.0040, (0.86, 0.66, 0.24), glow=(0.10, 0.06, 0.01), part="Head", facing=(0, side, 0)))
    marks.append(stroke([tuple(neck + ahead * 0.004 + across * side * w * 1.2 + inward * h * 0.25), tuple(neck + ahead * 0.016 + across * side * w * 1.0 + inward * h * 0.15), tuple(neck + ahead * 0.032 + across * side * w * 0.3 + inward * h * 0.05)], 0.0022, (0.05, 0.10, 0.07), part="Head", facing=(0, side, 0)))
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

# the scale's ridges painted, round its middle (smooth now, not cut as a gem: Fable's review)
for side in (-1, 1):
    for k in (0.45, 0.75):
        marks.append(stroke([(x * k, side * 0.0068 * (1 - k * 0.6), MIDDLE + z * k) for x, z in outline + outline[:1]], 0.0020, (0.08, 0.26, 0.30), part="Scale", facing=(0, side, 0), facing_min=0.2))
# laid down on its back: made standing, it stood on its edge on the ground, a green line (the user's game, 2026-12-12)
from mathutils import Matrix
marks = turn_all(Matrix.Translation((0, 0, 0.0075)) @ Matrix.Rotation(math.radians(-90), 4, "X") @ Matrix.Translation((0, 0, -MIDDLE)), marks)
export(out, "serpentcharm", icon_from=(0.18, -0.45, 0.85), icon_roll=-14.0, length=0.24, marks=marks, texture=256)  # (beside the game's things: Fable's scale chart)  # (the game's serpent scale it stands in for is small: on the ground it was hard to see)
pictures(out, "serpentcharm", (0.0, 0.0, MIDDLE + 0.006), 0.12)
