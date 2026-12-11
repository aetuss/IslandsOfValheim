# The Nine Nights Flask ("Hermóðr rode nine nights to Hel without rest"): a rider's flat round flask, its body
# sewn in dark leather with a pale stitched edge, nine brass studs round its rim (a night each), a short wooden
# neck and stopper, a leather loop to hang it from a saddle, and Sleipnir's eight-legged sign burnt in blue on its
# face. It stands on its edge.
#   blender --background --factory-startup --python models/ninenightsflask.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()

R, T, MID = 0.105, 0.052, 0.110  # the flask's radius, its thickness, its middle's height (standing on its edge)

# the body: a fat disc, rounded at its rim, turned to stand on its edge (faces to -y and +y), flattened a little at
# the bottom so it stands
prof = [(0.0, -T / 2), (R * 0.80, -T / 2), (R * 0.97, -T * 0.32), (R, 0.0), (R * 0.97, T * 0.32), (R * 0.80, T / 2), (0.0, T / 2)]
body = lathe(prof, 16)
for v in body.verts:
    x, y, z = v.co
    p = Vector((x, -z, y + MID))
    p.z = max(p.z, MID - R * 0.93)  # (its foot)
    v.co = p
link("Leather", body, material("IoV_FlaskLeather", (0.30, 0.19, 0.11), 0.75), smooth=False)

# the stitched seam round its rim, and nine brass studs on it
seam = [(R * 1.005 * math.cos(math.tau * i / 24), 0.0, MID + R * 1.005 * math.sin(math.tau * i / 24)) for i in range(24)]
# (its stitches painted on it: marks)
studs = []
for k in range(9):
    a = math.pi / 2 + math.radians(40) + math.radians(280) * k / 8  # (round the rim, leaving the neck's place at the top free)
    c = Vector((R * 1.02 * math.cos(a), 0.0, MID + R * 1.02 * math.sin(a)))
    s = lathe([(0.0, 0.0), (0.009, 0.0), (0.008, 0.005), (0.0, 0.007)], 6)
    d = Vector((math.cos(a), 0.0, math.sin(a)))
    turn = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()
    for v in s.verts:
        v.co = c + (turn @ v.co)
    studs.append(s)
link("Studs", merge(studs), material("IoV_FlaskBrass", (0.80, 0.62, 0.30), 0.45, 0.8), smooth=False)

# the neck and stopper at the top, wood, and the leather loop over them
top = MID + R * 0.97
link("Wood", lathe([(0.0, top - 0.010), (0.020, top - 0.010), (0.018, top + 0.022), (0.023, top + 0.026), (0.018, top + 0.030),
                    (0.014, top + 0.030), (0.016, top + 0.050), (0.012, top + 0.056), (0.0, top + 0.057)], 8), material("IoV_FlaskWood", (0.46, 0.32, 0.18), 0.85), smooth=False)
loop = [(R * 0.55 * math.cos(math.radians(a)), 0.0, MID + R * 0.95 * math.sin(math.radians(a)) + 0.02) for a in range(30, 151, 15)]
link("Strap", tube(loop, 0.0085, 5), material("IoV_FlaskStrapLeather", (0.22, 0.14, 0.08), 0.8), smooth=False)

# Sleipnir's sign on its faces, burnt in blue, a little alight, and the pale stitches round its rim: painted
# (Fable's review: as thin sticks the sign was illegible)
marks = []
for side in (-1, 1):
    y = side * T / 2
    face = (0, side, 0)
    ring = [(0.026 * math.cos(math.tau * i / 12), y, MID + 0.026 * math.sin(math.tau * i / 12)) for i in range(13)]
    marks.append(stroke(ring, 0.0075, (0.36, 0.42, 0.70), glow=(0.06, 0.08, 0.18), part="Leather", facing=face))
    for k in range(8):
        a = math.tau * k / 8 + math.pi / 8
        marks.append(stroke([(0.030 * math.cos(a), y, MID + 0.030 * math.sin(a)), (0.054 * math.cos(a + 0.28), y, MID + 0.054 * math.sin(a + 0.28))],
                            0.0065, (0.36, 0.42, 0.70), glow=(0.06, 0.08, 0.18), part="Leather", facing=face))
    for k in range(28):
        a = math.tau * (k + 0.5) / 28
        r = R * 0.74
        marks.append(stroke([(r * math.cos(a), y, MID + r * math.sin(a)), (r * math.cos(a + 0.10), y, MID + r * math.sin(a + 0.10))],
                            0.0045, (0.68, 0.60, 0.44), part="Leather", facing=face))
marks.append(patch((0.04, -T / 2, MID + 0.05), 0.05, (0.42, 0.30, 0.18), 0.5, part="Leather"))

export(out, "ninenightsflask", icon_from=(0.25, -0.70, 0.22), icon_roll=-12.0, length=0.30, marks=marks, texture=256)  # (as tall as the game's mead)
pictures(out, "ninenightsflask", (0.0, 0.0, MID), 0.28)