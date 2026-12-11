# The Serpent Charm: a disc of bone the dvergr carved, a serpent coiled on its face, a ring at the top to hang it.
#   blender --background --factory-startup --python models/serpentcharm.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

# colours as the game shows them (the same as Models.SerpentCharm in the mod)
bone = material("IoV_CharmBone", (0.74, 0.67, 0.52), 0.85)
serpent = material("IoV_CharmSerpent", (0.20, 0.42, 0.36), 0.6)
iron = material("IoV_CharmRing", (0.32, 0.30, 0.28), 0.5, 0.7)

R, THICK, MIDDLE = 0.040, 0.009, 0.050  # the disc's radius and thickness, its middle's height (standing up)

# the disc, standing upright (its face towards -Y), twelve-sided with a raised rim, a little uneven
disc = lathe([(0.0, -THICK / 2), (R, -THICK / 2), (R + 0.002, 0.0), (R, THICK / 2), (R * 0.86, THICK / 2 + 0.002), (0.0, THICK / 2 + 0.001)], 12)
for v in disc.verts:
    x, y, z = v.co.x, v.co.y, v.co.z
    v.co = Vector((x, -z, y + MIDDLE))  # lay the turned disc on its edge: its face looks to -Y
link("Disc", disc, bone, smooth=False)

# the serpent: coiled on the face, its tail thin in the middle, thickening outwards to its head at the rim
points = []
turns = 1.5
steps = 26
for s in range(steps + 1):
    t = s / steps
    a = math.tau * turns * t + 2.2
    r = 0.004 + (R * 0.72 - 0.004) * t
    points.append((r * math.cos(a), -(THICK / 2 + 0.004), MIDDLE + r * math.sin(a)))
body = tube(points, 0.0046, 5)
for i, v in enumerate(body.verts):
    ring = min(i // 5, steps)
    p = Vector(points[ring])
    k = 0.35 + 0.65 * (ring / steps)
    v.co = p + (v.co - p) * k
# the head: a wedge at the end of the coil, pointing on round the way it was going
hx, hy, hz = points[-1]
px, py, pz = points[-2]
d = Vector((hx - px, 0.0, hz - pz)).normalized()
side = Vector((-d.z, 0.0, d.x))
head = bmesh.new()
tip = Vector((hx, hy, hz)) + d * 0.014
back_l = Vector((hx, hy, hz)) + side * 0.0075 - d * 0.002
back_r = Vector((hx, hy, hz)) - side * 0.0075 - d * 0.002
top = Vector((hx, hy - 0.006, hz)) + d * 0.003
vs = [head.verts.new(p) for p in (tip, back_l, back_r, top)]
head.faces.new((vs[0], vs[1], vs[3]))
head.faces.new((vs[0], vs[3], vs[2]))
head.faces.new((vs[1], vs[2], vs[3]))
head.faces.new((vs[0], vs[2], vs[1]))
bmesh.ops.recalc_face_normals(head, faces=head.faces)
# and the same serpent on the back, so whichever face it falls on, the serpent shows (the user's look in the game:
# lying on its back it was a bare disc)
def mirrored(bm):
    copy = bm.copy()
    for v in copy.verts:
        v.co.y = -v.co.y
    bmesh.ops.reverse_faces(copy, faces=copy.faces[:])
    return copy
link("Serpent", merge([body, head, mirrored(body), mirrored(head)]), serpent, smooth=False)
# the ring at the top, to hang it by
ring = [(0.008 * math.cos(math.tau * i / 8), 0.0, MIDDLE + R + 0.008 + 0.008 * math.sin(math.tau * i / 8)) for i in range(8)]
link("Ring", tube(ring, 0.0018, 4, closed=True), iron, smooth=False)

export(out, "serpentcharm")
pictures(out, "serpentcharm", (0.0, 0.0, MIDDLE + 0.005), 0.11, icon_from=(0.10, -0.62, 0.30), icon_roll=-18.0)
