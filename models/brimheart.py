# The Heart of the Sea: the Brim Folk's heart made whole again from its six fragments, as the light left it: the
# round shell of dark sea-stone with its knotwork band, the cracks where the pieces met glowing sea-green, held
# together by the dvergr's iron band and a lashing of rope, a cord loop at its top to hang it by. (Fable's review,
# 2026-12-12: the first, a mint gem in a silver ring, was a mobile game's; six fragments paid off as a plain
# crystal.)
#   blender --background --factory-startup --python models/brimheart.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _fragment import *
import bmesh
from mathutils import Vector, Matrix, noise

out = begin()
LIFT = R * 1.05  # its middle's height: resting on its bottom

# the shell: a round stone, a little lumpy, a little heavier below (a heart's, not a ball's)
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=3, radius=R)
for v in bm.verts:
    d = v.co.normalized()
    k = 1.0 + 0.05 * noise.noise(d * 2.6 + Vector((1.3, 0.2, 2.1)))
    p = d * R * k
    if p.z < 0:
        p.x *= 1.0 - 0.18 * (-p.z / R)
        p.y *= 1.0 - 0.18 * (-p.z / R)
        p.z *= 1.12
    v.co = p + Vector((0, 0, LIFT))
link("Shell", bm, material("IoV_HeartShell", (0.33, 0.35, 0.32), 0.7))
place = lambda p: Vector(p) + Vector((0, 0, LIFT))

# the dvergr's iron band round it, a little below its knotwork, three rivets in it; a lashing of rope over it the
# other way, and the cord loop at its top
band_z = -0.42
ring = [place(Vector((math.cos(TAU * i / 20), math.sin(TAU * i / 20), band_z)).normalized() * (R + 0.002)) for i in range(20)]
iron = [flat_tube([tuple(p) for p in ring], 0.0060, normal=(0.0, 0.0, 1.0), sides=4, closed=True)]
for a in (0.4, 2.5, 4.6):
    p = place(Vector((math.cos(a), math.sin(a), band_z)).normalized() * (R + 0.006))
    r = lathe([(0.0, 0.0), (0.0055, 0.0), (0.0045, 0.0028), (0.0, 0.0040)], 8)
    r.transform(Matrix.Translation(p) @ Vector((0, 0, 1)).rotation_difference(Vector((math.cos(a), math.sin(a), 0.0))).to_matrix().to_4x4())
    iron.append(r)
link("Iron", merge(iron), from_library("IoV_HeartIron", IRON))
lash = [place(Vector((0.0, math.cos(TAU * i / 20), math.sin(TAU * i / 20))).normalized() * (R * 1.06 + 0.002)) for i in range(20)]
loop = [place(Vector((0.012 * math.sin(TAU * i / 10), 0.0, R * 1.10 + 0.014 + 0.014 * math.cos(TAU * i / 10)))) for i in range(10)]
link("Rope", merge([tube([tuple(p) for p in lash], 0.0045, 5, closed=True), tube([tuple(p) for p in loop], 0.0040, 5, closed=True)]),
     from_library("IoV_HeartRope", ROPE))

# painted: its knotwork band; the cracks where the six pieces met, alight sea-green; the amber showing in a few
# of them (the fragments' warmth); its bottom darker
marks = knotwork(place)
for n in range(1, 7):
    d = direction(n)
    pts = [tuple(place(way(d, reach, turn) * R)) for reach, turn in outline(n)]
    pts.append(pts[0])
    marks.append(stroke(pts, 0.0050 + 0.0015 * (n % 3), (0.34, 0.54, 0.50), glow=(0.07, 0.26, 0.22), part="Shell", depth=0.01))  # (less mint, of varied width: Fable's second review)
for n in (1, 3, 5):
    d = direction(n)
    reach, turn = outline(n)[4]
    marks.append(dots(tuple(place(way(d, reach, turn) * R)), 0.012, 4, 0.0040, (0.86, 0.60, 0.26), glow=(0.30, 0.16, 0.04), part="Shell"))
marks.append(patch(tuple(place(Vector((0, 0, -R)))), 0.05, (0.16, 0.17, 0.15), 0.6, part="Shell"))

export(out, "brimheart", icon_from=(0.30, -0.70, 0.35), icon_roll=-12.0, length=0.16, marks=marks, texture=256)
pictures(out, "brimheart", (0.0, 0.0, LIFT), 0.14)
