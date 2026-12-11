# Sleipnir's Shoe: a great horseshoe of bright steel from the Allfather's eight-legged horse, eight gold nails
# (one for each leg), a toe clip, lying flat.
#   blender --background --factory-startup --python models/sleipnirshoe.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

RC, W, TH = 0.052, 0.018, 0.009  # its bend's radius (to the middle of the bar), the bar's width and thickness
OPEN = 0.55                      # half the opening at the heels, in radians from straight back

def at(a, r, z):
    # a measured from the toe (+y), going round; the heels open towards -y
    return Vector((r * math.sin(a), r * math.cos(a), z))

steps = 18
a0, a1 = -(math.pi - OPEN), (math.pi - OPEN)
bm = bmesh.new()
rings = []
for s in range(steps + 1):
    a = a0 + (a1 - a0) * s / steps
    # the heels a little narrower than the toe, as a worn shoe
    w = W * (0.80 + 0.20 * math.cos(a * 0.5))
    rings.append([bm.verts.new(at(a, RC - w / 2, 0.0)), bm.verts.new(at(a, RC + w / 2, 0.0)),
                  bm.verts.new(at(a, RC + w / 2 - 0.0015, TH)), bm.verts.new(at(a, RC - w / 2 + 0.0015, TH))])
for p, q in zip(rings, rings[1:]):
    for i in range(4):
        j = (i + 1) % 4
        bm.faces.new((p[i], p[j], q[j], q[i]))
bm.faces.new(list(reversed(rings[0])))
bm.faces.new(rings[-1])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
# the toe clip: a small raised lip at the front
clip = box(tuple(at(0.0, RC + W * 0.42, TH + 0.004)), (0.018, 0.003, 0.008))
link("Shoe", merge([bm, clip]), material("IoV_ShoeSteel", (0.60, 0.62, 0.66), 0.50, 0.75), smooth=False)

# eight gold nails, four down each branch, their heads proud of the steel
nails = []
for side in (-1, 1):
    for k in range(4):
        a = side * (0.55 + k * 0.48)
        p = at(a, RC + 0.002, TH + 0.0012)
        nails.append(box(tuple(p), (0.0055, 0.0055, 0.0028), a))
link("Nails", merge(nails), material("IoV_ShoeNails", (0.90, 0.70, 0.28), 0.35, 0.85, glow=(0.10, 0.07, 0.01)), smooth=False)

export(out, "sleipnirshoe", icon_from=(0.25, -0.55, 0.80), icon_roll=-18.0, length=0.17)
pictures(out, "sleipnirshoe", (0.0, 0.0, 0.006), 0.13)
