# The Captain's Hat: a navy felt bicorne worn athwart (its two horns to the sides), gold braid along its edges,
# a gold cockade on its front. Made in metres as worn: the mod seats it on the head where the game's hat sat
# (@fit), and it lies on the ground as that hat lay.
#   blender --background --factory-startup --python models/captainhat.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

W, H = 0.37, 0.16   # its span (side to side) and its height in the middle
STEPS = 14

def top(x):
    # the top edge: high in the middle, down to the horns
    u = 2 * x / W
    return 0.070 + (H - 0.070) * max(0.0, 1 - u * u) ** 0.85

def bottom(x):
    # the bottom edge: the horns turn up
    u = 2 * x / W
    return 0.040 * u * u

def depth(x, y):
    # half its thickness front to back: wide at the bottom where the head goes, thin at the top
    u = 2 * x / W
    span = max(0.0, 1 - u * u) ** 0.5
    k = (y - bottom(x)) / max(0.001, top(x) - bottom(x))
    return (0.014 + 0.090 * span) * (1 - k) + 0.010 * k  # (its base as deep as the head's crown, so it caps it)

bm = bmesh.new()
LEVELS = 4
front, back = [], []
for side, rows in ((-1, front), (1, back)):
    for s in range(STEPS + 1):
        x = -W / 2 + W * s / STEPS
        col = []
        for l in range(LEVELS + 1):
            y = bottom(x) + (top(x) - bottom(x)) * l / LEVELS
            col.append(bm.verts.new((x, side * depth(x, y), y)))
        rows.append(col)
for rows in (front, back):
    for s in range(STEPS):
        for l in range(LEVELS):
            bm.faces.new((rows[s][l], rows[s + 1][l], rows[s + 1][l + 1], rows[s][l + 1]))
for s in range(STEPS):
    bm.faces.new((front[s][LEVELS], front[s + 1][LEVELS], back[s + 1][LEVELS], back[s][LEVELS]))  # the top edge
    bm.faces.new((front[s][0], back[s][0], back[s + 1][0], front[s + 1][0]))                      # the underside
for rows_end in (0, STEPS):
    for l in range(LEVELS):
        bm.faces.new((front[rows_end][l], front[rows_end][l + 1], back[rows_end][l + 1], back[rows_end][l]))
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
link("Felt", bm, material("IoV_HatFelt", (0.19, 0.22, 0.34), 0.9), smooth=False)

# its crown inside the folded-up brim, a little lower than the brim's edges: from above and in its icon the brim
# reads round a crown (Fable's second review: from above it was a seed pod)
crown = lathe([(0.0, 0.0), (0.088, 0.0), (0.092, 0.030), (0.078, 0.065), (0.045, 0.088), (0.0, 0.096)], 12)
for v in crown.verts:
    v.co = Vector((v.co.x * 1.05, v.co.y * 0.60, v.co.z))  # (thinner front to back: it came through the felt's front as a dark diamond, Fable's third review)
link("Crown", crown, material("IoV_HatCrownFelt", (0.20, 0.22, 0.31), 0.9))

# gold braid along the top edge, on both faces
braid = []
for side in (-1, 1):
    pts = []
    for s in range(1, STEPS):
        x = -W / 2 + W * s / STEPS
        y = top(x) - 0.006
        pts.append((x, side * (depth(x, y) + 0.003), y))
    braid.append(tube(pts, 0.0045, 4))
link("Braid", merge(braid), material("IoV_HatGold", (0.86, 0.66, 0.26), 0.45, 0.7), smooth=False)

# the cockade: a gold rosette on the front, a little to the left, with a navy middle
cx, cy = -0.06, 0.085
cz = -(depth(cx, cy) + 0.004)
ros = lathe([(0.0, 0.0), (0.028, 0.0), (0.026, 0.006), (0.0, 0.009)], 12, wobble=lambda a, z: 1.0 + 0.14 * math.cos(6 * a))
for v in ros.verts:
    v.co = Vector((cx + v.co.x, cz - v.co.z, cy + v.co.y))
link("Cockade", ros, material("IoV_HatCockade", (0.86, 0.66, 0.26), 0.45, 0.7), smooth=False)
button = lathe([(0.0, 0.0), (0.010, 0.0), (0.009, 0.004), (0.0, 0.005)], 8)
for v in button.verts:
    v.co = Vector((cx + v.co.x, cz - 0.007 - v.co.z, cy + v.co.y))
link("Button", button, material("IoV_HatButton", (0.12, 0.14, 0.26), 0.6), smooth=False)

# seated at the hairline: the head in the hat's space runs -0.13..0.14 up, -0.12..0.12 front to back (from the game's
# skeleton, models/../RigDump; 2026-12-11: at the old hat's bottom it sat at the nose)
# painted: the felt worn paler along its bottom edge and at its horns' tips, a salt stain dried on one side, its
# nap (Fable's review: on the ground and as an icon it was a smooth navy pod)
# (its worn edge only on its two faces, its open underside dark as a hat's inside, and no stain on its front: a grey
# panel under it and a dark blot on it, Fable's third review)
marks = [band((0, 0, 1), -0.01, 0.014, (0.28, 0.30, 0.36), 0.7, part="Felt", facing=(0, -1, 0)),
         band((0, 0, 1), -0.01, 0.014, (0.28, 0.30, 0.36), 0.7, part="Felt", facing=(0, 1, 0)),
         band((0, 0, 1), -0.02, 0.003, (0.09, 0.10, 0.15), 1.0, part="Felt", facing=(0, 0, -1)),
         band((0, 0, 1), -0.02, 0.003, (0.09, 0.10, 0.15), 1.0, part="Crown", facing=(0, 0, -1)),
         patch((W / 2 - 0.02, 0.0, 0.06), 0.035, (0.30, 0.32, 0.38), 0.6, part="Felt"),
         patch((-W / 2 + 0.02, 0.0, 0.06), 0.035, (0.30, 0.32, 0.38), 0.6, part="Felt")]
# its icon from in front, three-quarters, a little above: the bicorne's shape, its brim up off the crown, its braid
# and cockade (Fable's third review); on the ground it stands as worn (stand)
export(out, "captainhat", icon_from=(0.42, -0.90, 0.30), icon_roll=-4.0, fit=True, seat=(0.0, 0.065, 0.0), marks=marks, grain=0.45, stand=True, shine=True)
pictures(out, "captainhat", (0.0, 0.0, H / 2), 0.4)
