# The lighthouse's own fire ("fener ateşi", the user's 2026-12-17: our own fire basket, warm orange flame, sparks, a
# column of smoke seen from afar; Fable's plan of 2026-12-20, its closed list of our own models): a Norse iron cresset
# on the lighthouse's pillar head, in place of the game's floor brazier. A round iron foot on three scrolled feet, a
# short thick stem, and the basket: a small bottom ring, ten flat bars bowing out to a wide top ring, a ring halfway,
# each bar's top curled outwards; inside it charred split logs stacked crosswise on a bed of coals. The game's own
# flames, light and sound burn on it when lit (src/IsletLighthouse.cs); unlit it stands black and cold.
# Made standing: z up, metres, its foot's middle at 0.
#   blender --background --factory-startup --python models/firebasket.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(4411)

FOOT_R, FOOT_T = 0.40, 0.04           # the round foot plate
STEM_R, STEM_TOP = 0.075, 0.34        # the stem
B0_Z, B0_R = 0.36, 0.17               # the basket's bottom ring
B1_Z, B1_R = 0.66, 0.46               # its middle ring
B2_Z, B2_R = 0.96, 0.56               # its top ring
BARS = 10

iron = []
# the foot: a plate on three scrolled feet
iron.append(lathe([(0.0, 0.035), (FOOT_R, 0.035), (FOOT_R, 0.035 + FOOT_T), (FOOT_R * 0.8, 0.035 + FOOT_T + 0.015), (0.0, 0.035 + FOOT_T + 0.015)], 20))
for k in range(3):
    a = TAU * k / 3 + 0.3
    pts = []
    for i in range(9):
        t = i / 8
        r = FOOT_R * (0.55 + 0.55 * t)
        z = 0.035 + 0.02 * math.sin(math.pi * t) - 0.03 * t
        pts.append((r * math.cos(a), r * math.sin(a), max(0.015, z)))
    # the foot's curl at its end
    c = Vector(pts[-1])
    out_ = Vector((math.cos(a), math.sin(a), 0.0))
    for i in range(1, 7):
        u = math.pi * i / 6
        pts.append(tuple(c + out_ * (0.045 * math.sin(u)) + Vector((0, 0, 0.045 * (1 - math.cos(u))))))
    iron.append(flat_tube(pts, [0.022] * len(pts), normal=(-math.sin(a), math.cos(a), 0.0), sides=6))
# the stem, with a collar under the basket
iron.append(lathe([(STEM_R * 1.25, 0.09), (STEM_R, 0.12), (STEM_R, STEM_TOP - 0.04), (STEM_R * 1.5, STEM_TOP), (STEM_R * 1.5, STEM_TOP + 0.03), (0.0, STEM_TOP + 0.03)], 12, caps=True))
# the basket's rings (flat iron bands, set on edge)
for (z, r, w) in ((B0_Z, B0_R, 0.05), (B1_Z, B1_R, 0.045), (B2_Z, B2_R, 0.06)):
    iron.append(lathe([(r - 0.012, z - w / 2), (r + 0.012, z - w / 2), (r + 0.012, z + w / 2), (r - 0.012, z + w / 2), (r - 0.012, z - w / 2)], 32, caps=False))
# the bars: from the bottom ring, bowing out through the middle ring, up past the top ring, then curled out
for k in range(BARS):
    a = TAU * k / BARS
    d = Vector((math.cos(a), math.sin(a), 0.0))
    pts = []
    for i in range(10):
        t = i / 9
        z = B0_Z - 0.03 + (B2_Z + 0.05 - B0_Z + 0.03) * t
        r = B0_R + (B2_R + 0.01 - B0_R) * math.sin(t * math.pi / 2) ** 0.8
        pts.append(tuple(d * (r + 0.014) + Vector((0, 0, z))))
    top = Vector(pts[-1])
    for i in range(1, 8):
        u = math.pi * 1.2 * i / 7
        pts.append(tuple(top + d * (0.07 * math.sin(u)) + Vector((0, 0, 0.07 * (1 - math.cos(u))))))
    iron.append(flat_tube(pts, [0.016] * len(pts), normal=(-d.y, d.x, 0.0), sides=6))
# a floor grate inside the bottom ring (the coals lie on it)
iron.append(lathe([(0.0, B0_Z - 0.02), (B0_R, B0_Z - 0.02), (B0_R, B0_Z), (0.0, B0_Z)], 16))
link("Iron", merge(iron), material("IoV_FireBasketIron", (0.20, 0.19, 0.18), 0.6, 0.6))

# the fill: coals heaped in the bowl, charred split logs crosswise on them
coals = []
for i in range(22):
    a = rnd.uniform(0, TAU)
    rr = rnd.uniform(0.0, 0.34)
    z = B0_Z + 0.02 + 0.22 * (1 - rr / 0.42) + rnd.uniform(-0.02, 0.03)
    s = rnd.uniform(0.05, 0.09)
    c = (rr * math.cos(a), rr * math.sin(a), z)
    bm = slab(c, s * 1.4, s * 1.1, s * 0.8, sides=7, square=1.6)
    for v in bm.verts:
        v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * s * 0.15
    coals.append(bm)
link("Coals", merge(coals), material("IoV_FireBasketCoal", (0.10, 0.09, 0.08), 0.95))
logs = []
for layer in range(3):
    z = B0_Z + 0.22 + layer * 0.11
    a0 = rnd.uniform(0, math.pi) + layer * math.pi / 2
    for j in (-1, 0, 1):
        if layer == 2 and j == 0:
            continue
        d = Vector((math.cos(a0), math.sin(a0), 0.0))
        side = Vector((-d.y, d.x, 0.0)) * (j * 0.13)
        half = 0.28 + 0.06 * layer
        p0 = side - d * half + Vector((0, 0, z))
        p1 = side + d * half + Vector((0, 0, z + rnd.uniform(-0.03, 0.04)))
        logs.append(roll(tuple((p0 + p1) / 2), (p1 - p0).length, rnd.uniform(0.045, 0.06), sides=7, flat=0.75, taper=0.92))
        # turned along its way (roll makes it along x)
        bm = logs[-1]
        ang = math.atan2(d.y, d.x)
        c = (p0 + p1) / 2
        for v in bm.verts:
            x, y = v.co.x - c.x, v.co.y - c.y
            v.co.x = c.x + x * math.cos(ang) - y * math.sin(ang)
            v.co.y = c.y + x * math.sin(ang) + y * math.cos(ang)
link("Logs", merge(logs), material("IoV_FireBasketCharredWood", (0.16, 0.12, 0.09), 0.95))

# where the game's flames burn (on top of the logs), never drawn
link("FlameMark", box((0.0, 0.0, B0_Z + 0.50), (0.04, 0.04, 0.04)), material("IoV_FireBasketMark", (0.1, 0.1, 0.1), 1.0))

marks = [
    patch((0.0, 0.0, B2_Z), 0.6, (0.12, 0.10, 0.09), 0.6, part="Iron"),          # soot on the upper bars
    patch((0.0, 0.0, B1_Z), 0.5, (0.30, 0.18, 0.10), 0.35, part="Iron"),         # rust at the middle
    patch((0.2, -0.1, 0.06), 0.35, (0.30, 0.17, 0.09), 0.4, part="Iron"),        # rust on the foot
    dots((0.0, 0.0, B0_Z + 0.3), 0.4, 40, 0.012, (0.30, 0.26, 0.22), part="Charred"),  # grey ash on the charred wood
]
export(out, "firebasket", icon_from=(0.5, -0.8, 0.55), icon_roll=0.0, texture=256, marks=marks)
bpy.data.objects["FlameMark"].hide_render = True
pictures(out, "firebasket", (0.0, 0.0, 0.55), 1.6)
