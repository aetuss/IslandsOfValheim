# A coil of the egg-gatherers' rope (3.0.0's islets: the Meadows eagle pillar's camp): heavy rope laid down in flat
# turns, a few loose turns thrown on top, its end trailing off. Made lying: z up, metres, its middle at 0.
#   blender --background --factory-startup --python models/ropecoil.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *

out = begin()
rnd = random.Random(31)
R = 0.032
pts = []
# the flat turns, from the inside out, each on the last a little
turns = 5
for i in range(turns * 24 + 1):
    t = i / 24.0
    r = 0.16 + 0.065 * t
    a = TAU * t
    pts.append((r * math.cos(a), r * math.sin(a), R + 0.004 * math.sin(a * 3)))
# then up and over: two loose turns thrown on top
last = pts[-1]
for i in range(1, 2 * 24 + 1):
    t = i / 24.0
    r = 0.42 - 0.06 * t + 0.03 * math.sin(t * 5)
    a = TAU * (turns + t) + 0.3
    pts.append((r * math.cos(a) + 0.03, r * math.sin(a) - 0.02, 2 * R + 0.012 + 0.03 * math.sin(math.pi * t / 2)))
# and its end trailing away over the ground
ex, ey, _ = pts[-1]
for i in range(1, 9):
    pts.append((ex + 0.11 * i, ey - 0.05 * i + 0.03 * math.sin(i), R))
link("Rope", tube(pts, R, 6), from_library("IoV_RopeCoil_rope", ROPE))
link("Col", box((0.0, 0.0, 0.06), (0.9, 0.9, 0.12)), from_library("IoV_RopeCoilCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
export(out, "ropecoil", icon_from=(0.5, -0.8, 0.7), icon_roll=0.0, texture=256)
bpy.data.objects["Col"].hide_render = True
pictures(out, "ropecoil", (0.0, 0.0, 0.05), 1.2)
