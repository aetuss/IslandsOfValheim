# A rack for drying fish (3.0.0's islets: the Meadows fishing camp, "from the sea: net poles and a fish drying rack";
# the game has none, and its posts and beam with the game's raw fish hung on them read as a gate, the first tour's
# pictures). Two A-frames of rough poles lashed where they cross, a ridge pole laid in their forks, a pole along each
# side lower down; the catch hung over them in pairs, tied tail to tail, heads down, as stockfish are.
# Made standing: z up, metres, x along the rack, its middle at 0, the ground at z = 0.
#   blender --background --factory-startup --python models/fishrack.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(1231)

HALF = 1.45                 # the A-frames at x = -HALF and +HALF
FOOT, CROSS = 1.05, 2.05    # the legs' feet at y = +-FOOT; they cross at z = CROSS
RIDGE = CROSS - 0.06        # the ridge pole lies in the fork
SIDE_Z = 1.05               # the side poles

def leg_y(z):               # a leg's y at height z (the +y foot's leg, running to -y past the crossing)
    return FOOT * (1.0 - z / CROSS)

poles = []
for x in (-HALF, HALF):
    for s in (-1, 1):
        lean = rnd.uniform(-0.03, 0.03)
        top = CROSS + 0.32
        poles.append(tube([(x + lean, s * FOOT, -0.15), (x - lean * 0.5, s * leg_y(top), top)], 0.055, 6))
    # the lashing where they cross
    poles.append(tube([(x + 0.07 * math.cos(TAU * j / 10), 0.07 * math.sin(TAU * j / 10), CROSS - 0.02) for j in range(10)], 0.018, 4, closed=True))
poles.append(tube([(-HALF - 0.35, 0.0, RIDGE + 0.03), (0.0, 0.0, RIDGE - 0.01), (HALF + 0.35, 0.0, RIDGE + 0.04)], 0.045, 6))
for s in (-1, 1):
    y = s * (leg_y(SIDE_Z) + 0.06)
    poles.append(tube([(-HALF - 0.25, y, SIDE_Z), (0.0, y, SIDE_Z - 0.02), (HALF + 0.25, y, SIDE_Z + 0.01)], 0.04, 6))
link("Poles", merge(poles), from_library("IoV_FishRackPole_wood", ((0.46, 0.36, 0.25), 0.9, 0.0)))

def fish(length):
    # a dried fish along z, its tail at 0, its head at -length: thin side to side (y), the tail a fan
    prof = [(0.004, -length), (0.03, -length + 0.03), (0.055, -length + 0.12), (0.062, -length * 0.55), (0.045, -length * 0.28), (0.02, -0.06), (0.012, 0.0)]
    bm = lathe([(r, z) for (r, z) in prof], 8)
    for v in bm.verts:
        v.co.y *= 0.38
    tail = bmesh.new()
    bmesh.ops.create_cone(tail, cap_ends=True, cap_tris=False, segments=6, radius1=0.055, radius2=0.004, depth=0.09)
    for v in tail.verts:
        vx, vy, vz = v.co
        v.co = Vector((vx, vy * 0.15, 0.045 - vz))
    bmesh.ops.recalc_face_normals(tail, faces=tail.faces)
    return merge([bm, tail])

def hang(bm, x, y, z, side, swing):
    # the tail tied over the pole at (x, y, z), the fish hanging on one side of it (+-1 in y), its flat face out,
    # its head swung a little out from the pole
    a = side * (0.10 + swing)
    c, s_ = math.cos(a), math.sin(a)
    for v in bm.verts:
        fx, fy, fz = v.co
        ry, rz = fy * c - fz * s_, fy * s_ + fz * c
        v.co = Vector((x + fx, y + side * 0.05 + ry, z + 0.03 + rz))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
catch = []
def pairs(y, z, count, span):
    for i in range(count):
        x = -span + 2 * span * i / (count - 1) + rnd.uniform(-0.04, 0.04)
        for side in (-1, 1):
            catch.append(hang(fish(rnd.uniform(0.42, 0.55)), x, y, z, side, rnd.uniform(-0.15, 0.15)))
pairs(0.0, RIDGE + 0.045, 8, HALF - 0.2)
for s in (-1, 1):
    pairs(s * (leg_y(SIDE_Z) + 0.06), SIDE_Z + 0.04, 6, HALF - 0.25)
link("Catch", merge(catch), from_library("IoV_FishRackDriedFish_leather", ((0.60, 0.53, 0.40), 0.8, 0.0)))

# what stops you: the rack's body
link("Col", box((0.0, 0.0, 1.1), (2 * HALF + 0.2, 2 * leg_y(0.6) , 2.2)), from_library("IoV_FishRackCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))

export(out, "fishrack", icon_from=(0.6, -0.9, 0.45), icon_roll=0.0, texture=256)
bpy.data.objects["Col"].hide_render = True
pictures(out, "fishrack", (0.0, 0.0, 1.2), 3.6)
