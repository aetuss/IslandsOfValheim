# The Brim Harpoon (Sævar's, after Ormr: the Brim Folk's whaling harpoon): a long ash shaft, dark with tar and use,
# a forged iron head with two barbs swept back and a socket bound to the shaft with tarred cord, an iron ring under
# the head for the line, a leather grip where the hand goes, a coil of line tied on near the butt, and the Brim
# Folk's knotwork struck in the head, faintly alight.
# Made as it is held: in the game's spear's "attach" space (Unity's: the hand at the middle, the head 0.95 m ahead
# towards -z); Blender's axes here: x right, y = Unity's -z (the head towards +y), z up. The mod puts it where the
# game's spear was (@held).
#   blender --background --factory-startup --python models/brimharpoon.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()

TIP, BUTT = 0.98, -1.06      # along y: the head's point and the shaft's end (the hand at 0)
SOCKET = 0.62                # where the head's socket begins

def along(points, r, sides=8):
    # a round thing along y: points (y, radius) turned round the y axis
    bm = lathe([(rr, y) for y, rr in points], sides)
    for v in bm.verts:
        x, yy, z = v.co
        v.co = Vector((x, z, yy))  # (lathe turns round z: here round y)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

# the shaft: ash, a little thicker towards the head, its butt capped
link("Shaft", along([(BUTT, 0.0), (BUTT, 0.016), (BUTT + 0.02, 0.019), (-0.2, 0.019), (0.3, 0.020), (SOCKET + 0.02, 0.019), (SOCKET + 0.03, 0.0)], 0.0, 8),
     from_library("IoV_HarpoonShaftWood", DARK_WOOD))

# the head: a socket over the shaft's end, a neck, and a flat leaf blade with two barbs swept back
head = [along([(SOCKET, 0.0), (SOCKET, 0.024), (SOCKET + 0.13, 0.021), (SOCKET + 0.16, 0.012), (SOCKET + 0.20, 0.010), (SOCKET + 0.21, 0.0)], 0.0, 8)]
blade = bmesh.new()
y0 = SOCKET + 0.20
outline = [(0.0, y0 - 0.005), (0.028, y0 + 0.020), (0.058, y0 - 0.050), (0.040, y0 + 0.045), (0.022, y0 + 0.110), (0.0, TIP),
           (-0.022, y0 + 0.110), (-0.040, y0 + 0.045), (-0.058, y0 - 0.050), (-0.028, y0 + 0.020)]
up = [blade.verts.new((x, y, 0.0055 * (1 - abs(x) / 0.06))) for x, y in outline]
down = [blade.verts.new((x, y, -0.0055 * (1 - abs(x) / 0.06))) for x, y in outline]
ridge_t = blade.verts.new((0.0, y0 + 0.06, 0.010))
ridge_b = blade.verts.new((0.0, y0 + 0.06, -0.010))
n = len(outline)
for i in range(n):
    j = (i + 1) % n
    blade.faces.new((up[i], up[j], ridge_t))
    blade.faces.new((down[j], down[i], ridge_b))
    blade.faces.new((up[j], up[i], down[i], down[j]))
bmesh.ops.recalc_face_normals(blade, faces=blade.faces)
head.append(blade)
# the line's ring under the head
ring = [(0.0, SOCKET + 0.07 + 0.022 * math.cos(TAU * k / 10), -0.030 + 0.022 * math.sin(TAU * k / 10)) for k in range(10)]
head.append(tube(ring, 0.0045, 5, closed=True))
link("Head", merge(head), from_library("IoV_HarpoonHeadIron", IRON))

# the socket bound with tarred cord, the grip wrapped in leather, and the coil of line tied near the butt
cord = []
for k in range(5):
    y = SOCKET - 0.010 - 0.012 * k
    cord.append(tube([(0.022 * math.cos(TAU * i / 10), y, 0.022 * math.sin(TAU * i / 10)) for i in range(10)], 0.0040, 5, closed=True))
link("Cord", merge(cord), material("IoV_HarpoonCordRope", (0.20, 0.17, 0.13), 1.0))
link("Grip", along([(-0.16, 0.0), (-0.16, 0.0225), (0.16, 0.0225), (0.16, 0.0)], 0.0, 8), from_library("IoV_HarpoonGripLeather", DARK_LEATHER))
coil = []
for k in range(4):
    r = 0.050 + 0.006 * k
    cy = -0.70 + 0.012 * k
    coil.append(tube([(0.020 + r * math.cos(TAU * i / 14) * 0.25, cy + r * math.sin(TAU * i / 14) * 0.15, -0.020 - r * 0.9 * (0.5 + 0.5 * math.cos(TAU * i / 14))) for i in range(14)], 0.0060, 5, closed=True))
coil.append(tube([(0.022 * math.cos(TAU * i / 10), -0.66 + 0.004 * math.sin(TAU * i / 5), 0.022 * math.sin(TAU * i / 10)) for i in range(10)], 0.0055, 5, closed=True))
link("Line", merge(coil), from_library("IoV_HarpoonLineRope", ROPE))

# painted: the knotwork struck down the blade, faintly alight (the Brim Folk's, as on their heart); the shaft's
# grain darker with tar towards the head; the iron's edges bright
marks = []
for side in (1, -1):
    pts = [(0.010 * math.sin(k * 0.9) * side, y0 + 0.004 + 0.018 * k, 0.010 * side) for k in range(7)]
    marks.append(stroke(pts, 0.0035, (0.46, 0.62, 0.60), glow=(0.05, 0.16, 0.14), part="Head", facing=(0, 0, side)))
marks.append(patch((0.0, 0.45, 0.0), 0.20, (0.14, 0.10, 0.07), 0.6, part="Shaft"))

export(out, "brimharpoon", icon_from=(0.55, -0.35, 0.55), icon_roll=-40.0, held=True, marks=marks, texture=256)
pictures(out, "brimharpoon", (0.0, 0.0, 0.0), 1.2)
