# Hardtack: three square ship's biscuits, baked hard and pricked with holes, stacked a little askew and tied
# with twine across.
#   blender --background --factory-startup --python models/hardtack.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

biscuit = material("IoV_TackBiscuit", (0.80, 0.68, 0.48), 0.95)  # (0.84 0.78 0.64 read as white beside the game's ground)
crust = material("IoV_TackCrust", (0.60, 0.46, 0.31), 0.95)  # (less orange: Fable's review)
holes = material("IoV_TackHoles", (0.40, 0.28, 0.17), 1.0)
twine = material("IoV_TackTwine", (0.55, 0.42, 0.26), 1.0)

S, T = 0.070, 0.015  # a biscuit's side and thickness
stack = [(0.0, 0.0, 0.00), (0.004, -0.003, 0.16), (-0.003, 0.002, -0.10)]  # each one's shift and turn

def slab(cx, cy, z0, turn, side, thick, bevel):
    # a square with its edges cut off, so it reads as baked, not sawn: an octagon in section seen from the side
    bm = bmesh.new()
    def ring(h, inset):
        # a square, its corners cut a little (a baked biscuit's, not a sawn board's)
        q = side / 2 - inset
        cut = side * 0.12
        pts = []
        for x, y in ((q, -q + cut), (q, q - cut), (q - cut, q), (-q + cut, q), (-q, q - cut), (-q, -q + cut), (-q + cut, -q), (q - cut, -q)):
            c, s = math.cos(turn), math.sin(turn)
            pts.append(bm.verts.new((cx + x * c - y * s, cy + x * s + y * c, h)))
        return pts
    rs = [ring(z0, bevel), ring(z0 + bevel, 0.0), ring(z0 + thick - bevel, 0.0), ring(z0 + thick, bevel)]
    for a, b in zip(rs, rs[1:]):
        for i in range(8):
            j = (i + 1) % 8
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(list(reversed(rs[0])))
    bm.faces.new(rs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

tops, sides, pricks = [], [], []
for k, (dx, dy, turn) in enumerate(stack):
    z0 = k * (T + 0.001)
    # the body (the crust, browner) and a paler top set into it, as a biscuit's top is paler than its edges
    sides.append(slab(dx, dy, z0, turn, S, T, 0.004))
    tops.append(slab(dx, dy, z0 + T - 0.0012, turn, S - 0.012, 0.0016, 0.0005))
    if k == len(stack) - 1:
        # the holes on the top one: four by four small dark squares, as a ship's biscuit is pricked
        for i in (-1.5, -0.5, 0.5, 1.5):
            for j in (-1.5, -0.5, 0.5, 1.5):
                x, y = i * 0.0125, j * 0.0125
                c, s = math.cos(turn), math.sin(turn)
                pricks.append(dots((dx + x * c - y * s, dy + x * s + y * c, z0 + T), 0.004, 1, 0.0026, (0.40, 0.28, 0.17), part="Biscuit", facing=(0, 0, 1)))
link("Crust", merge(sides), crust, smooth=False)
link("Biscuit", merge(tops), biscuit, smooth=False)
# (the holes painted: marks)

# the twine: two bands crossing over the top and under the stack
height = len(stack) * (T + 0.001)
bands = []
for turn in (0.0, TAU / 4):
    c, s = math.cos(turn), math.sin(turn)
    half = S / 2 + 0.0015
    path = [(-half, -0.0015), (-half, height + 0.0015), (half, height + 0.0015), (half, -0.0015)]
    pts = [(u * c, u * s, z) for u, z in path]
    bands.append(tube(pts, 0.0040, 5, closed=True))
link("Twine", merge(bands), twine, smooth=False)

marks = pricks + [patch((0.02, -0.02, 0.0), 0.04, (0.42, 0.30, 0.18), 0.5, part="Crust")]
export(out, "hardtack", icon_from=(0.40, -0.55, 0.55), icon_roll=-12.0, size=0.15, marks=marks)  # (a loaf of the game's bread is taller than a stack of biscuits)
pictures(out, "hardtack", (0.0, 0.0, height / 2), 0.09)
