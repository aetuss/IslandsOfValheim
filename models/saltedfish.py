# Salted Fish: a cod split down its back, opened flat and dried hard for a voyage (as the north's stockfish and
# klipfish), its pale salted flesh up, the grey skin showing at its edges, its tail kept whole and tied with twine
# to hang it by. (Fable's review, 2026-12-12: the first, a beige torpedo with a black cube eye, had no gills, belly,
# split or drying string.)
#   blender --background --factory-startup --python models/saltedfish.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(52)

L = 0.30          # its length, head cut to tail tip (along +x)
U, V = 26, 8      # the grid along it and across (each side of the spine)

def half_width(u):
    # u 0 at the cut where its head was, 1 at its tail's tip
    if u < 0.66:
        return 0.072 * (1.0 - 0.80 * (u / 0.66) ** 1.5) * (0.92 + 0.08 * math.cos(u * 9.0))
    if u < 0.80:
        return 0.0144 + (0.012 - 0.0144) * (u - 0.66) / 0.14
    return 0.012 + 0.030 * ((u - 0.80) / 0.20) ** 0.8

def thickness(u, v):
    # thickest along the spine, thin at the edges and at the tail
    # (thicker all over, about a centimetre: it was a paper cutout, Fable's third review)
    core = 0.017 * (1.0 - 0.45 * u) if u < 0.80 else 0.0065
    return max(0.0065, core * (1.0 - 0.55 * v * v))

def point(i, j, top):
    u = i / U
    v = j / V  # -1 .. 1 across
    x = u * L
    if u > 0.97:
        x -= 0.020 * (1.0 - abs(v)) * (u - 0.97) / 0.03 * 1.0  # (the tail's fork)
    if u < 0.01:
        x += 0.006 * (1 - v * v)                                  # (the head's cut, a little hollow)
    y = half_width(u) * v * (1.0 + 0.06 * math.sin(u * 13.0 + v))
    sag = 0.010 * (v * v) * (1.0 - u)                             # (the opened sides curl up a little as it dried)
    z = sag + (thickness(u, abs(v)) if top else 0.0)
    return (x - L * 0.45, y, z)

def grid(top):
    bm = bmesh.new()
    vs = [[bm.verts.new(point(i, j, top)) for j in range(-V, V + 1)] for i in range(U + 1)]
    for i in range(U):
        for j in range(2 * V):
            q = (vs[i][j], vs[i + 1][j], vs[i + 1][j + 1], vs[i][j + 1])
            bm.faces.new(q if top else tuple(reversed(q)))
    return bm, vs

flesh, fv = grid(True)
link("Flesh", flesh, material("IoV_FishFleshSalted", (0.80, 0.70, 0.56), 0.9))
# the skin: underneath, and round its edge
skin = bmesh.new()
under = [[skin.verts.new(point(i, j, False)) for j in range(-V, V + 1)] for i in range(U + 1)]
over = [[skin.verts.new(point(i, j, True)) for j in range(-V, V + 1)] for i in range(U + 1)]
for i in range(U):
    for j in range(2 * V):
        skin.faces.new((under[i][j + 1], under[i + 1][j + 1], under[i + 1][j], under[i][j]))
edge = [(i, 0) for i in range(U + 1)] + [(U, j) for j in range(1, 2 * V + 1)] + [(i, 2 * V) for i in range(U - 1, -1, -1)] + [(0, j) for j in range(2 * V - 1, 0, -1)]
for k in range(len(edge)):
    (i0, j0), (i1, j1) = edge[k], edge[(k + 1) % len(edge)]
    skin.faces.new((over[i0][j0], over[i1][j1], under[i1][j1], under[i0][j0]))
bmesh.ops.delete(skin, geom=[v for v in skin.verts if not v.link_faces], context="VERTS")
bmesh.ops.recalc_face_normals(skin, faces=skin.faces)
link("Skin", skin, material("IoV_FishSkinGrey", (0.25, 0.26, 0.26), 0.7))  # (darker, as a cod's back: Fable's third review)

# the twine round the tail's root, and its loop
tx = 0.79 * L - L * 0.45
twine = [tube([(tx, 0.0175 * math.cos(math.tau * k / 8), 0.0050 + 0.0060 * math.sin(math.tau * k / 8)) for k in range(8)], 0.0038, 5, closed=True),
         tube([(tx, 0.0, 0.010), (tx + 0.012, 0.0, 0.030), (tx + 0.030, 0.0, 0.034), (tx + 0.040, 0.0, 0.018), (tx + 0.034, 0.0, 0.006)], 0.0034, 5)]
link("Twine", merge(twine), from_library("IoV_FishTwineRope", ROPE))

# painted: the backbone's dark line where it was split, the flesh's flakes, salt crusted white in grains, a
# darker drying at its edges; on the skin, a darker back and the pale lateral line
marks = [stroke([point(i, 0, True) for i in range(1, 21)], 0.016, (0.42, 0.32, 0.25), part="Flesh"),
         stroke([point(2, j, True) for j in range(-V, V + 1)], 0.008, (0.36, 0.37, 0.36), part="Flesh"),  # (the gill cover's edge: it reads as a fish's head end, Fable's second review)
         stroke([point(3, j, True) for j in range(-V + 2, V - 1)], 0.005, (0.50, 0.40, 0.32), part="Flesh"),
         patch(point(3, 0, True), 0.07, (0.84, 0.62, 0.52), 0.35, part="Flesh")]
for side in (-1, 1):
    for i in range(2, 19, 2):
        marks.append(stroke([point(i, side * 1, True), point(i + 1, side * 5, True)], 0.0020, (0.66, 0.56, 0.44), part="Flesh"))
    marks.append(stroke([point(i, side * V, True) for i in range(0, 22)], 0.010, (0.60, 0.50, 0.38), part="Flesh", depth=0.02))
marks.append(dots(point(8, 0, True), 0.14, 60, 0.0026, (0.86, 0.84, 0.80), part="Flesh"))
marks.append(dots(point(4, 3, True), 0.05, 20, 0.0030, (0.86, 0.84, 0.80), part="Flesh"))
marks.append(stroke([point(i, 0, False) for i in range(0, U + 1)], 0.018, (0.20, 0.21, 0.22), part="Skin"))
for side in (-1, 1):
    marks.append(stroke([point(i, side * 4, False) for i in range(1, 20)], 0.0035, (0.62, 0.62, 0.58), part="Skin"))

export(out, "saltedfish", icon_from=(0.30, -0.50, 0.80), icon_roll=-25.0, length=0.50, marks=marks, texture=256)  # (beside the game's cooked fish: Fable's scale chart)
pictures(out, "saltedfish", (0.0, 0.0, 0.01), 0.30)
