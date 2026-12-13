# Grímr's great axe: a long ash haft bound in leather at the grip, a broad bearded head of frosted iron, a short
# back spike, ice rimed on the blade. Held as the Jotun holds its two-handed axe (a clone of the game's, his alone:
# src/Story.cs, the keepers), made in that axe's "attach" space as the rig dump has it (JotunWarrior2HAxe: its haft
# along +z through the hand at the origin, from -0.52 to 1.84; its head at the top, 0.48 either way along x, thin
# along y); the mod puts it where the game's was (@held).
# Blender's axes here: Unity's (x, y, z) is Blender's (x, -z, y).
#   blender --background --factory-startup --python models/grimraxe.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(6)

AXE_K = 1.5  # (half as big again, about the hand: at the host's size it was a hatchet on a 5 m giant, Fable's sixth review)
def U(x, y, z):
    return Vector((x, -z, y)) * AXE_K

def rings_mesh(rings):
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(rings[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(list(reversed(vs[0])))
    bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def round_along(z0, z1, profile, sides=8):
    rings = []
    for t, r in profile:
        z = z0 + (z1 - z0) * t
        rings.append([U(math.cos(math.tau * i / sides) * r, math.sin(math.tau * i / sides) * r, z) for i in range(sides)])
    return rings_mesh(rings)

link("Haft", round_along(-0.52, 1.78, [(0.0, 0.05), (0.05, 0.045), (0.5, 0.042), (0.95, 0.045), (1.0, 0.04)], 8), material("IoV_GrimrAxeHaftWood", (0.40, 0.31, 0.22), 0.9))
link("Grip", round_along(-0.35, 0.35, [(0.0, 0.052), (0.5, 0.05), (1.0, 0.052)], 8), material("IoV_GrimrAxeGripLeather", (0.30, 0.23, 0.17), 0.85))
link("Pommel", round_along(-0.6, -0.5, [(0.0, 0.02), (0.4, 0.07), (1.0, 0.055)], 8), material("IoV_GrimrAxeCapIron", (0.36, 0.38, 0.41), 0.6, 0.45))

# the head: a broad bearded blade on +x (its edge a long curve, its beard hanging down the haft), a socket round the
# haft, a short spike behind; a wedge, thick at the socket, thin at the edge
def blade_section(t):
    # its outline at height t (0: the beard's tip, 1: the top): how far out the edge is, how thick
    return 0.48 * (0.55 + 0.45 * math.sin(math.pi * min(1.0, t * 1.05))), 0.05 * (1 - 0.6 * t)
Z0, Z1 = 1.18, 1.72
rings = []
for k in range(9):
    t = k / 8.0
    z = Z0 + (Z1 - Z0) * t
    edge, th = blade_section(t)
    nick = rnd.uniform(0.0, 0.03) if 0 < k < 8 and rnd.random() < 0.4 else 0.0
    rings.append([U(0.04, th, z), U(edge * 0.55, th * 0.6, z), U(edge - nick, 0.004, z), U(edge * 0.55, -th * 0.6, z), U(0.04, -th, z)])
link("Head", rings_mesh(rings), material("IoV_GrimrAxeHeadFrosted", (0.40, 0.42, 0.45), 0.5, 0.55))
link("Socket", round_along(1.34, 1.70, [(0.0, 0.07), (0.5, 0.075), (1.0, 0.07)], 8), material("IoV_GrimrAxeCapIron", (0.36, 0.38, 0.41), 0.6, 0.45))
spike = bmesh.new()
base = [spike.verts.new(U(-0.06, y, z)) for y, z in ((0.04, 1.46), (-0.04, 1.46), (-0.04, 1.6), (0.04, 1.6))]
tip = spike.verts.new(U(-0.28, 0.0, 1.5))
for i in range(4):
    spike.faces.new((base[i], base[(i + 1) % 4], tip))
spike.faces.new(list(reversed(base)))
bmesh.ops.recalc_face_normals(spike, faces=spike.faces)
link("Spike", spike, material("IoV_GrimrAxeCapIron", (0.36, 0.38, 0.41), 0.6, 0.45))

smooth_shading()
from _paint import paint
marks = [
    # rime on the blade's flats, its edge ground bright, a frost-blue sheen near the edge; the grip's wrapping
    patch(tuple(U(0.25, 0.04, 1.45)), 0.14, (0.70, 0.74, 0.78), 0.7, part="Head"),
    patch(tuple(U(0.25, -0.04, 1.45)), 0.14, (0.70, 0.74, 0.78), 0.7, part="Head"),
    stroke([tuple(U(0.27, 0.0, 1.18)), tuple(U(0.44, 0.0, 1.32)), tuple(U(0.48, 0.0, 1.5)), tuple(U(0.42, 0.0, 1.7))], 0.02, (0.62, 0.66, 0.70), part="Head", depth=0.06, outline=False),
    dots(tuple(U(0.0, 0.0, 1.5)), 0.12, 5, 0.015, (0.55, 0.57, 0.60), part="Socket"),
]
for k in range(7):
    z = -0.3 + 0.1 * k
    marks.append(band((0, 1, 0), -z - 0.012, -z + 0.012, (0.20, 0.15, 0.11), part="Grip"))
paint(out, "grimraxe", 256, up=(0.0, 0.0, 1.0), marks=marks, grain=1.6, density=70.0 / 300.0)
export(out, "grimraxe", icon_from=(0.6, 0.1, 0.5), icon_roll=-30.0, painted=True, held=True)
pictures(out, "grimraxe", tuple(U(0.0, 0.0, 0.6)), 2.4)
