# A fishing net hung out to dry between two posts (3.0.0's islets: the Meadows fishing camp, "the nets still hang";
# the game has none). The posts are the game's own (wood_pole_log, 0.55 thick, set 3.1 m apart in the draft); this is
# the net: a top rope tied round each post, cork floats threaded on it, and the mesh hanging from it, sagging in the
# middle and bellied a little by the wind. Every strand a closed tube (no open sheets: the lighthouse's lesson), plain
# colours (rope, cork). Col: a thin box the player and the camera stop at (it looks closed, so it is).
# Made standing: z up, metres, the middle between the posts' feet at 0, the posts at x = -1.55 and +1.55.
#   blender --background --factory-startup --python models/fishnet.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(611)

POST_X, POST_R = 1.55, 0.28
TIE = POST_X - POST_R - 0.02      # where the rope leaves the post's face
TOP, TOP_SAG = 2.05, 0.10         # the top rope's height at the posts, its sag at the middle
DROP = 1.30                       # how far the net hangs below the top rope at the middle (less at the ends)
CELL = 0.20                       # the mesh
R_NET, R_TOP = 0.012, 0.022

def top_z(x):
    t = x / TIE
    return TOP - TOP_SAG * (1.0 - t * t)

def net_point(x, d):
    # x across, d (0..1) down from the top rope: the net sags most in the middle, bellies out (y) in the wind
    t = max(-1.0, min(1.0, x / TIE))
    drop = DROP * (0.72 + 0.28 * (1.0 - t * t))
    z = top_z(x) - d * drop
    y = 0.10 * math.sin(math.pi * d) * (1.0 - t * t) + 0.02 * math.sin(7.0 * x + 3.0 * d)
    return (x, y, z)

net = []
n_across = int(round(2 * TIE / CELL))
for i in range(n_across + 1):                    # the strands down
    x = -TIE + 2 * TIE * i / n_across
    pts = [net_point(x, k / 10) for k in range(11)]
    net.append(tube(pts, R_NET, 4))
n_down = 7
for k in range(1, n_down + 1):                   # the strands across
    d = k / n_down
    pts = [net_point(-TIE + 2 * TIE * i / 16, d) for i in range(17)]
    net.append(tube(pts, R_NET, 4))
link("Net", merge(net), from_library("IoV_FishNetRope", ((0.36, 0.30, 0.22), 0.95, 0.0)))

# the top rope, and its turns round each post
rope = [tube([(-TIE + 2 * TIE * i / 20, 0.0, top_z(-TIE + 2 * TIE * i / 20) + 0.01) for i in range(21)], R_TOP, 6)]
for side in (-1, 1):
    for turn in range(2):
        z = TOP + 0.01 - turn * 0.06
        loop = [(side * POST_X + (POST_R + R_TOP) * math.cos(math.tau * j / 12), (POST_R + R_TOP) * math.sin(math.tau * j / 12), z) for j in range(12)]
        rope.append(tube(loop, R_TOP, 5, closed=True))
link("Rope", merge(rope), from_library("IoV_FishNetTopRope", ROPE))

# cork floats threaded on the top rope
corks = []
for i in range(6):
    x = -TIE + 0.25 + (2 * TIE - 0.5) * i / 5 + rnd.uniform(-0.05, 0.05)
    z = top_z(x) + 0.01
    c = bmesh.new()
    bmesh.ops.create_cone(c, cap_ends=True, cap_tris=False, segments=8, radius1=0.045, radius2=0.045, depth=0.11)
    for v in c.verts:
        vx, vy, vz = v.co
        v.co = Vector((x + vz, vy, z + vx))
    bmesh.ops.recalc_face_normals(c, faces=c.faces)
    corks.append(c)
link("Floats", merge(corks), from_library("IoV_FishNetCork", ((0.55, 0.40, 0.22), 0.9, 0.0)))

# what stops you: the net's sheet, a little thick
link("Col", box((0.0, 0.05, TOP - DROP / 2 - 0.05), (2 * TIE, 0.12, DROP + 0.1)), from_library("IoV_FishNetCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))

export(out, "fishnet", icon_from=(0.3, -1.0, 0.3), icon_roll=0.0, painted=True)
bpy.data.objects["Col"].hide_render = True  # (never drawn in the game)
pictures(out, "fishnet", (0.0, 0.0, 1.4), 3.6)
