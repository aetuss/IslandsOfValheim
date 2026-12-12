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

TIP, BUTT = 1.24, -1.08      # along y: the head's point and the shaft's end (the hand at 0; 2.32 long, as the game's chitin spear)
SOCKET = 0.64                # where the head's socket begins (a big head: at a distance the first read as a pencil line, Fable's second review;
                             # further from the hand: held, the hand sat right behind the head, Fable's third review)

def along(points, r, sides=8):
    # a round thing along y: points (y, radius) turned round the y axis
    bm = lathe([(rr, y) for y, rr in points], sides)
    for v in bm.verts:
        x, yy, z = v.co
        v.co = Vector((x, z, yy))  # (lathe turns round z: here round y)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

# the shaft: ash, a little thicker towards the head, its butt capped
link("Shaft", along([(BUTT, 0.0), (BUTT, 0.024), (BUTT + 0.03, 0.028), (-0.2, 0.028), (0.3, 0.030), (SOCKET + 0.02, 0.029), (SOCKET + 0.03, 0.0)], 0.0, 8),
     from_library("IoV_HarpoonShaftWood", WOOD))

# the head: a socket over the shaft's end, a neck, and a flat leaf blade with two barbs swept back
head = [along([(SOCKET, 0.0), (SOCKET, 0.036), (SOCKET + 0.16, 0.031), (SOCKET + 0.19, 0.019), (SOCKET + 0.24, 0.015), (SOCKET + 0.25, 0.0)], 0.0, 8)]
blade = bmesh.new()
y0 = SOCKET + 0.24
# (its barbs wider and thicker: on the ground they vanished, Fable's third review)
outline = [(0.0, y0 - 0.008), (0.056, y0 + 0.030), (0.135, y0 - 0.105), (0.084, y0 + 0.085), (0.044, y0 + 0.200), (0.0, TIP),
           (-0.044, y0 + 0.200), (-0.084, y0 + 0.085), (-0.135, y0 - 0.105), (-0.056, y0 + 0.030)]
up = [blade.verts.new((x, y, 0.013 * (1 - abs(x) / 0.15))) for x, y in outline]
down = [blade.verts.new((x, y, -0.013 * (1 - abs(x) / 0.15))) for x, y in outline]
ridge_t = blade.verts.new((0.0, y0 + 0.10, 0.018))
ridge_b = blade.verts.new((0.0, y0 + 0.10, -0.018))
n = len(outline)
for i in range(n):
    j = (i + 1) % n
    blade.faces.new((up[i], up[j], ridge_t))
    blade.faces.new((down[j], down[i], ridge_b))
    blade.faces.new((up[j], up[i], down[i], down[j]))
bmesh.ops.recalc_face_normals(blade, faces=blade.faces)
head.append(blade)
# the line's ring under the head
ring = [(0.0, SOCKET + 0.08 + 0.030 * math.cos(TAU * k / 10), -0.046 + 0.030 * math.sin(TAU * k / 10)) for k in range(10)]
head.append(tube(ring, 0.0070, 5, closed=True))
link("Head", merge(head), from_library("IoV_HarpoonHeadIron", IRON))

# the socket bound with tarred cord, the grip wrapped in leather, and the coil of line tied near the butt
cord = []
for k in range(5):
    y = SOCKET - 0.012 - 0.016 * k
    cord.append(tube([(0.032 * math.cos(TAU * i / 10), y, 0.032 * math.sin(TAU * i / 10)) for i in range(10)], 0.0060, 5, closed=True))
link("Cord", merge(cord), material("IoV_HarpoonCordRope", (0.20, 0.17, 0.13), 1.0))
link("Grip", along([(-0.16, 0.0), (-0.16, 0.0325), (0.16, 0.0325), (0.16, 0.0)], 0.0, 8), from_library("IoV_HarpoonGripLeather", DARK_LEATHER))
coil = []
# the line: a fat coil of it lashed on below the head (it read at a distance), and its end tied round the shaft
# (bigger: it read as a small tag, Fable's third review; and ahead of the hand, not at it)
for k in range(5):
    r = 0.085 + 0.012 * k
    cy = 0.40 + 0.018 * k
    coil.append(tube([(0.030 + r * math.cos(TAU * i / 16) * 0.30, cy + r * math.sin(TAU * i / 16) * 0.18, -0.030 - r * 0.85 * (0.5 + 0.5 * math.cos(TAU * i / 16))) for i in range(16)], 0.0110, 6, closed=True))
coil.append(tube([(0.034 * math.cos(TAU * i / 10), 0.46 + 0.006 * math.sin(TAU * i / 5), 0.034 * math.sin(TAU * i / 10)) for i in range(10)], 0.0090, 5, closed=True))
link("Line", merge(coil), from_library("IoV_HarpoonLineRope", ROPE))

# painted: the knotwork struck down the blade, faintly alight (the Brim Folk's, as on their heart); the shaft's
# grain darker with tar towards the head; the iron's edges bright
marks = []
for side in (1, -1):
    pts = [(0.018 * math.sin(k * 0.9) * side, y0 + 0.008 + 0.030 * k, 0.016 * side) for k in range(7)]
    marks.append(stroke(pts, 0.0035, (0.46, 0.62, 0.60), glow=(0.05, 0.16, 0.14), part="Head", facing=(0, 0, side)))
marks.append(patch((0.0, 0.58, 0.0), 0.20, (0.14, 0.10, 0.07), 0.6, part="Shaft"))

export(out, "brimharpoon", icon_from=(0.12, -0.10, 1.0), icon_roll=-10.0, held=True, marks=marks, texture=256)  # (from above, lying across the slot corner to corner, its head up and right, as the game's spears: at -45 it stood near upright, Fable's third review; measured, the picture's lean is the roll + 55)
pictures(out, "brimharpoon", (0.0, 0.0, 0.0), 1.2)
