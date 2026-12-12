# Sævar's torn maps (storymap1..7.py, storymapgraveyard.py and storymapbrim.py call make(key)). Each is a piece torn
# from his sea charts, drawn on hide: a thick sheet of pale hide, its corners curled up, torn on one or two sides
# (the rest of the chart's straight edge on the others), the flesh side under it a darker tan. On it, in brown ink:
# a few strokes of sea, a wind-mark in a corner, the islet it shows ringed, its land coloured as its biome (so the
# nine tell apart in the inventory: the meadows' green, the swamp's mud, the plains' gold, the mist's violet, the
# ashes' red, the deep north's ice), his course to it dashed in red, and the islet's own mark beside it. The Brim
# village's is no torn piece but his whole chart, half rolled up and tied. (2026-12-12; they were recoloured leather
# scraps before.)
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix
import _iov

def stroke(*a, **k):
    # (ink: at least two texels wide, not two and a half, at the one density all models share: Fable's third review)
    k.setdefault("min_texels", 2.0)
    return _iov.stroke(*a, **k)

T = 0.0055                       # the hide's thickness (thicker: at a low angle the maps were a paper-thin leaf, Fable's third review)
HIDE = (0.54, 0.47, 0.37)        # its smooth side, drawn on (greyer: the brightest, most orange thing in the inventory, Fable's third review)
BACK = (0.42, 0.35, 0.27)        # its flesh side
EDGE = (0.31, 0.24, 0.18)        # its torn, darkened edge
INK = (0.22, 0.15, 0.10)
RED = (0.58, 0.22, 0.13)
SEA = (0.38, 0.44, 0.47)

# each map: its size (w, d), which sides are torn (left, right, bottom, top), how its two ends curl, its seed, the
# islet's land colour, where the islet is on it (u, v in -1..1) and its size, where the course starts and how it
# winds, and its own mark
MAPS = {
    "1": dict(size=(0.27, 0.21), torn="RT", curl=(0.010, 0.022), seed=11, land=(0.42, 0.52, 0.26), isle=(0.30, 0.05), r=0.040,
              start=(-1.05, -0.55), bends=[(-0.40, -0.70)], mark="harbour"),
    "2": dict(size=(0.29, 0.22), torn="LB", curl=(0.020, 0.012), seed=23, land=(0.38, 0.36, 0.22), isle=(-0.42, -0.22), r=0.036,
              start=(0.48, 0.02), bends=[(0.10, 0.12)], mark="x", shape="corner", label=(-0.75, -0.95)),
    "3": dict(size=(0.29, 0.21), torn="R", curl=(0.016, 0.018), seed=37, land=(0.70, 0.60, 0.30), isle=(-0.40, 0.25), r=0.038,
              start=(0.95, -0.55), bends=[(0.45, 0.05), (0.15, 0.50)], mark="x", shape="bite"),
    "4": dict(size=(0.37, 0.15), torn="LT", curl=(0.024, 0.016), seed=41, land=(0.44, 0.38, 0.50), isle=(0.78, 0.05), r=0.026,
              start=(-1.0, -0.40), bends=[(-0.70, 0.55), (-0.40, -0.45), (-0.10, 0.55), (0.20, -0.40), (0.45, 0.30)], mark="serpent",
              compass=(-0.88, 0.55), label=(-0.35, -1.05), long=True),
    "5": dict(size=(0.27, 0.22), torn="RTB", curl=(0.014, 0.020), seed=53, land=(0.44, 0.38, 0.50), isle=(-0.25, -0.15), r=0.042,
              start=(0.95, 0.70), bends=[(0.50, 0.55)], mark="tower", shape="fold"),
    "6": dict(size=(0.28, 0.22), torn="LRB", curl=(0.018, 0.016), seed=67, land=(0.52, 0.22, 0.14), isle=(0.35, 0.10), r=0.038,
              start=(-0.95, 0.70), bends=[(-0.55, 0.65)], mark="notes"),
    "7": dict(size=(0.28, 0.21), torn="LRT", curl=(0.016, 0.016), seed=79, land=(0.70, 0.75, 0.78), isle=(0.10, 0.0), r=0.030,
              start=None, bends=[], mark="pull"),
    "graveyard": dict(size=(0.29, 0.22), torn="LT", curl=(0.020, 0.014), seed=83, land=(0.68, 0.73, 0.76), isle=(0.30, 0.10), r=0.024,
                      start=(-0.95, -0.70), bends=[(-0.30, -0.60)], mark="wrecks"),
    "brim": dict(size=(0.30, 0.22), torn="", curl=(0.0, 0.014), seed=97, land=(0.46, 0.52, 0.30), isle=(0.25, 0.05), r=0.060,
                 start=None, bends=[], mark="village"),
}

# rune-like strokes in a -1..1 square (no real words: Sævar's hand, too small to read). Only shapes no Latin letter
# has: a stave with a thorn on it, a diamond on legs, an open angle, a diamond, a zigzag, a bow-tie (Fable's third
# review: the old ones read as T, H, E and X, "THTEE")
RUNES = [
    [[(-0.3, -1), (-0.3, 1)], [(-0.3, 0.5), (0.45, 0.05), (-0.3, -0.4)]],
    [[(0, 1), (0.6, 0.2), (0, -0.4), (-0.6, 0.2), (0, 1)], [(-0.3, -0.1), (-0.7, -1)], [(0.3, -0.1), (0.7, -1)]],
    [[(0.5, 1), (-0.4, 0.1), (0.5, -0.8)]],
    [[(0, 0.9), (0.55, 0), (0, -0.9), (-0.55, 0), (0, 0.9)]],
    [[(0.5, 1), (-0.4, 0.35), (0.4, -0.35), (-0.5, -1)]],
    [[(-0.6, 1), (-0.6, -1), (0.6, 1), (0.6, -1), (-0.6, 1)]],
]


def make(key):
    out = begin()
    m = MAPS[key]
    W, D = m["size"]
    rnd = random.Random(m["seed"])
    lift_l, lift_r = m["curl"]
    phase = rnd.uniform(0, TAU)
    rolled = key == "brim"

    def height(x, y):
        # flat in its middle, its ends curled up (hide dried that way), a little wave across it
        ex = max(0.0, (abs(x) / (W / 2) - 0.55) / 0.45)
        ey = max(0.0, (abs(y) / (D / 2) - 0.62) / 0.38)
        # (curled more: Fable's third review; one folded once across its middle, its halves a little up)
        fold = 0.034 * abs(x) / (W / 2) if m.get("shape") == "fold" else 0.0
        return T + 1.5 * (lift_r if x > 0 else lift_l) * ex ** 2 + 0.012 * ey ** 2 * (1.0 if y > 0 else 0.6) + fold \
            + 0.0018 * math.sin(x * 23 + phase) * math.cos(y * 17 - phase)

    # ---- the sheet: a grid, its torn sides bitten in raggedly ----
    NX, NY = 14, 11
    torn = {"L": "L" in m["torn"], "R": "R" in m["torn"], "B": "B" in m["torn"], "T": "T" in m["torn"]}
    def bite(side, t):
        if torn[side]:
            # a torn edge: deep and shallow in turn, wandering slowly
            k = (t * 7.3 + m["seed"]) % 2.0
            return 0.004 + 0.010 * (0.5 + 0.5 * math.sin(t * 3.1 + m["seed"] + (1.7 if side in "LR" else 0.0))) + (0.009 if k < 1.0 else 0.0) * rnd.uniform(0.4, 1.0)
        return rnd.uniform(0.0, 0.0018)
    bites = {s: [bite(s, i / (NY - 1 if s in "LR" else NX - 1)) for i in range(NY if s in "LR" else NX)] for s in "LRBT"}
    def where(i, j):
        x = -W / 2 + W * i / (NX - 1)
        y = -D / 2 + D * j / (NY - 1)
        # the edge's bite, and half of it one row in (so the grid's rows stay in order)
        for side, ii, near_edge, sign in (("L", j, i, 1), ("R", j, NX - 1 - i, -1), ("B", i, j, 1), ("T", i, NY - 1 - j, -1)):
            k = 1.0 if near_edge == 0 else (0.45 if near_edge == 1 else 0.0)
            if k:
                if side in "LR":
                    x += sign * bites[side][ii] * k
                else:
                    y += sign * bites[side][ii] * k
        # its own outline (Fable's third review: nine of one footprint, nine like icons): a corner torn off it, or
        # a bite torn out of its lower edge; everything past the tear brought back onto it, raggedly
        shape = m.get("shape")
        xn, yn = x / (W / 2), y / (D / 2)
        if shape == "corner":
            s, tt = (xn + yn) / math.sqrt(2), (xn - yn) / math.sqrt(2)
            c = 0.36 - 0.06 * (0.5 + 0.5 * math.sin(tt * 9.0 + m["seed"])) - 0.05 * (math.sin(tt * 23.0) > 0.3)
            if s > c:
                s = c
            xn, yn = (s + tt) / math.sqrt(2), (s - tt) / math.sqrt(2)
        elif shape == "bite":
            c = 1.0 - 0.62 * math.exp(-((xn - 0.12) / 0.30) ** 2) - 0.05 * (math.sin(xn * 31.0) > 0.2) * math.exp(-((xn - 0.12) / 0.4) ** 2)
            if -yn > c:
                yn = -c
        return xn * W / 2, yn * D / 2

    bm = bmesh.new()
    kind = bm.faces.layers.int.new("kind")
    top, low = {}, {}
    for i in range(NX):
        for j in range(NY):
            x, y = where(i, j)
            h = height(x, y)
            top[i, j] = bm.verts.new((x, y, h))
            low[i, j] = bm.verts.new((x, y, h - T))
    for i in range(NX - 1):
        for j in range(NY - 1):
            f = bm.faces.new((top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1]))
            f[kind] = 0
            f = bm.faces.new((low[i, j + 1], low[i + 1, j + 1], low[i + 1, j], low[i, j]))
            f[kind] = 1
    ring = [(i, 0) for i in range(NX - 1)] + [(NX - 1, j) for j in range(NY - 1)] + [(i, NY - 1) for i in range(NX - 1, 0, -1)] + [(0, j) for j in range(NY - 1, 0, -1)]
    for a, b in zip(ring, ring[1:] + ring[:1]):
        f = bm.faces.new((top[a], low[a], low[b], top[b]))
        f[kind] = 2
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    lowest = min(v.co.z for v in bm.verts)
    bm.transform(Matrix.Translation((0, 0, -lowest)))
    drop = -lowest

    def part_of(which):
        b = bm.copy()
        k = b.faces.layers.int.get("kind")
        bmesh.ops.delete(b, geom=[f for f in b.faces if f[k] != which], context="FACES")
        return b
    name = "storymap" + key
    link("Top", part_of(0), material("IoV_Map%sTop" % key, HIDE, 0.92), smooth=True)
    link("Back", part_of(1), material("IoV_Map%sBack" % key, BACK, 0.95), smooth=True)
    link("Edge", part_of(2), material("IoV_Map%sEdge" % key, EDGE, 0.95), smooth=True)
    bm.free()

    # ---- what's drawn on it ----
    IW, ID = W / 2 - 0.036, D / 2 - 0.032
    def P(u, v, up=0.0004):
        x, y = u * IW, v * ID
        return (x, y, height(x, y) + drop + up)
    def pts(uvs):
        return [P(u, v) for u, v in uvs]
    def line(uvs, width, colour, **more):
        return stroke(pts(uvs), width, colour, part="Top", facing=(0, 0, 1), **more)
    def sign(origin, strokes, scale, width, colour, glow=None):
        o = Vector(P(*origin))
        return [stroke([tuple(o + Vector((x * scale, y * scale, 0.0))) for (x, y) in s], width, colour, glow, "Top", (0, 0, 1)) for s in strokes]
    def smooth(path, n=6):
        # a curve through the points (Catmull-Rom)
        p = [path[0]] + list(path) + [path[-1]]
        outp = []
        for k in range(1, len(p) - 2):
            for s in range(n):
                t = s / n
                outp.append(tuple(0.5 * ((2 * p[k][c]) + (-p[k - 1][c] + p[k + 1][c]) * t + (2 * p[k - 1][c] - 5 * p[k][c] + 4 * p[k + 1][c] - p[k + 2][c]) * t * t
                                         + (-p[k - 1][c] + 3 * p[k][c] - 3 * p[k + 1][c] + p[k + 2][c]) * t ** 3) for c in (0, 1)))
        outp.append(path[-1])
        return outp

    marks = []
    # its edge darkened and worn all round (and on its back), a stain or two, an old fold across it
    edge_ring = []
    for (i, j) in ring:
        x, y = where(i, j)
        c = Vector((x, y))
        c -= c.normalized() * 0.004
        edge_ring.append((c.x, c.y, height(c.x, c.y) + drop + 0.0004))
    marks.append(stroke(edge_ring + edge_ring[:1], 0.010, (0.39, 0.31, 0.23), part="Top", facing=(0, 0, 1), outline=False))
    for k in range(2):
        u, v = rnd.uniform(-0.9, 0.9), rnd.uniform(-0.9, 0.9)
        marks.append(patch(P(u, v), rnd.uniform(0.018, 0.030), (0.43, 0.36, 0.27), 0.45, part="Top"))
    fold_u = 0.0 if m.get("shape") == "fold" else rnd.uniform(-0.2, 0.2)
    marks.append(stroke([P(fold_u + 0.02, -1.25), P(fold_u, 0), P(fold_u - 0.02, 1.25)], 0.0030, (0.46, 0.40, 0.31), part="Top", facing=(0, 0, 1), outline=False, depth=0.02))
    marks.append(patch((0.0, 0.0, 0.0), 0.09, (0.37, 0.31, 0.24), 0.5, part="Back"))

    # the sea: short waves in faded blue, here and there
    iu, iv = m["isle"]
    placed = 0
    for k in range(60):
        if placed >= 6:
            break
        u, v = rnd.uniform(-0.95, 0.95), rnd.uniform(-0.9, 0.9)
        if math.hypot((u - iu) * IW, (v - iv) * ID) < m["r"] + 0.022 or (u < -0.55 and v > 0.45):
            continue
        s = 0.09  # (bigger and fewer: at the one density, Fable's third review)
        marks.append(line([(u - s, v), (u - s / 2, v + 0.10), (u, v), (u + s / 2, v + 0.10), (u + s, v)], 0.0026, SEA, outline=False))
        placed += 1

    # the wind-mark in a corner (top left): four arms, north the longest, a ring round its middle
    cu, cv = m.get("compass", (-0.78, 0.68))
    marks += sign((cu, cv), [[(0, -0.7), (0, 1.0)], [(-0.7, 0), (0.7, 0)], [(-0.35, -0.35), (0.35, 0.35)], [(-0.35, 0.35), (0.35, -0.35)]], 0.026, 0.0028, INK)
    marks += sign((cu, cv), [[(0.35 * math.cos(a * TAU / 10), 0.35 * math.sin(a * TAU / 10)) for a in range(11)]], 0.026, 0.0026, INK)

    # the islet: its land coloured, trees or rocks dotted on it, its coast inked round
    centre = Vector(P(iu, iv))
    r = m["r"]
    sealess = m["mark"] in ("pull", "wrecks")  # (no islet drawn: no one charted it, or only sea where a fleet went down)
    if not sealess:
        marks.append(patch(tuple(centre), r * 1.05, m["land"], 0.85, part="Top"))
        marks.append(dots(tuple(centre), r * 0.65, 7, 0.0028, tuple(c * 0.6 for c in m["land"]), part="Top", facing=(0, 0, 1)))
    coast = []
    lobes = [rnd.uniform(0, TAU) for _ in range(3)]
    for k in range(25):
        a = TAU * k / 24
        rr = r * (0.90 + 0.10 * math.sin(3 * a + lobes[0]) + 0.07 * math.sin(5 * a + lobes[1]) + 0.05 * math.sin(2 * a + lobes[2]))
        x, y = centre.x + rr * math.cos(a), centre.y + rr * math.sin(a)
        coast.append((x, y, height(x, y) + drop + 0.0004))
    if not sealess:
        marks.append(stroke(coast, 0.0040, INK, part="Top", facing=(0, 0, 1)))
        # the shallows: a second, fainter line outside the coast
        shallow = [(centre.x + (Vector(p[:2]) - centre.xy).x * 1.28, centre.y + (Vector(p[:2]) - centre.xy).y * 1.28) for p in coast]
        marks.append(stroke([(x, y, height(x, y) + drop + 0.0004) for x, y in shallow], 0.0024, SEA, part="Top", facing=(0, 0, 1), outline=False))

    # his course: red dashes from where he set out (off the torn edge: the rest of the chart) to the islet
    if m["start"]:
        path = smooth([m["start"]] + m["bends"] + [(iu - (r + 0.010) / IW * 0.9 * math.copysign(1, iu - (m["bends"] or [m["start"]])[-1][0]), iv)], 8)
        # in metres along it, a dash every 15 mm, 9 long
        flat = [Vector(P(u, v)) for u, v in path]
        run, dash, gap, cur, on = [flat[0]], 0.015, 0.009, 0.0, True
        for a, b in zip(flat, flat[1:]):
            seg = (b - a).length
            t = 0.0
            while t < seg:
                left = (dash if on else gap) - cur
                if t + left <= seg:
                    p = a + (b - a) * ((t + left) / seg)
                    if on:
                        run.append(p)
                        marks.append(stroke([tuple(q) for q in run], 0.0060, RED, part="Top", facing=(0, 0, 1)))
                    run = [p]
                    on, cur, t = not on, 0.0, t + left
                else:
                    if on:
                        run.append(b)
                    cur += seg - t
                    t = seg
    # a few rune-words of his hand beside the islet and along the edge
    def words(u, v, n, size=0.0100, colour=INK, glow=None):  # (bigger: at the one density the small ones were blots)
        res = []
        for k in range(n):
            res += sign((u + k * size * 2.2 / IW, v), RUNES[rnd.randrange(len(RUNES))], size, 0.0028, colour, glow)
        return res
    lu, lv = m.get("label", (iu - 0.20, iv - (r + 0.016) / ID - 0.10))
    marks += words(lu, lv, 3)
    if m["mark"] != "notes":
        if not m.get("long"):
            marks += words(-0.40 if m.get("shape") != "bite" else -0.85, -0.85, 3)

    # the islet's own mark
    kind_ = m["mark"]
    ix, iy = iu, iv
    if kind_ == "x":
        marks += sign((ix, iy), [[(-1, -1), (1, 1)], [(-1, 1), (1, -1)]], 0.012, 0.0055, RED)
    elif kind_ == "harbour":
        # the old harbour: a bay bitten into the islet, a pier in it and a ship lying off it
        # (on its side the course comes from: down and to the left)
        way_in = Vector((-0.75, -0.66)).normalized()
        bay = centre.xy + way_in * r * 0.80
        marks.append(patch((bay.x, bay.y, height(bay.x, bay.y) + drop), r * 0.42, HIDE, 1.0, part="Top"))
        side = Vector((-way_in.y, way_in.x))
        arc = []
        for k in range(9):
            a = math.pi * k / 8
            p = bay + (side * math.cos(a) - way_in * math.sin(a)) * r * 0.40
            arc.append((p.x, p.y, height(p.x, p.y) + drop + 0.0004))
        marks.append(stroke(arc, 0.0040, INK, part="Top", facing=(0, 0, 1)))
        for k in (-1, 1):
            a0 = bay - way_in * r * 0.30 + side * k * r * 0.12
            a1 = a0 + way_in * r * 0.45
            marks.append(stroke([(a0.x, a0.y, height(a0.x, a0.y) + drop + 0.0004), (a1.x, a1.y, height(a1.x, a1.y) + drop + 0.0004)], 0.0030, (0.36, 0.25, 0.15), part="Top", facing=(0, 0, 1)))
        s = bay + way_in * r * 1.1
        marks += sign((s.x / IW, s.y / ID), [[(-1, 0), (-0.5, -0.5), (0.5, -0.5), (1, 0)], [(0, -0.4), (0, 1)], [(0, 1), (0.7, 0.2), (0, 0.2)]], 0.013, 0.0030, INK)
    elif kind_ == "serpent":
        # Ormr's: an X, and a sea-serpent's coils across his long way
        marks += sign((ix, iy), [[(-1, -1), (1, 1)], [(-1, 1), (1, -1)]], 0.012, 0.0055, RED)
        coils = [(-0.25 + 0.05 * t, -0.55 + 0.09 * math.sin(t * 1.6)) for t in range(9)]
        marks.append(line(coils, 0.0040, INK))
        marks.append(dots(P(*coils[-1]), 0.004, 1, 0.0042, INK, part="Top", facing=(0, 0, 1)))
    elif kind_ == "tower":
        # the dvergr's outpost: their square tower drawn on the islet, a little of their blue light in it
        marks += sign((ix, iy), [[(-0.6, -1), (-0.6, 0.6), (0.6, 0.6), (0.6, -1), (-0.6, -1)], [(-0.8, 0.6), (0, 1.2), (0.8, 0.6)]], 0.014, 0.0040, INK)
        marks.append(dots(P(ix, iy - 0.02), 0.004, 1, 0.0045, (0.42, 0.64, 0.80), glow=(0.10, 0.24, 0.36), part="Top", facing=(0, 0, 1)))
    elif kind_ == "notes":
        # where the sea burns: an X in the reddened sea round it, a burnt corner, and the dvergr's notes copied out
        marks += sign((ix, iy), [[(-1, -1), (1, 1)], [(-1, 1), (1, -1)]], 0.012, 0.0055, (0.24, 0.10, 0.06))
        marks.append(patch(tuple(centre), r * 1.9, (0.62, 0.36, 0.24), 0.45, part="Top"))
        marks.append(patch(P(1.15, -1.05), 0.040, (0.16, 0.11, 0.08), 0.85, part="Top"))
        for row in range(3):
            marks += words(-0.85, -0.40 - row * 0.26, 3 - row // 2, 0.0085)
    elif kind_ == "pull":
        # no islet ever charted: six lines drawn in from six ways, meeting where the fragments pull, a faint light
        # there, the deep north's ice round it
        marks.append(patch(tuple(centre), 0.050, m["land"], 0.55, part="Top"))
        for k in range(6):
            a = TAU * k / 6 + 0.3
            far = [(ix + 0.95 * math.cos(a) * (1.0 if abs(math.cos(a)) > 0.3 else 0.6), iv + 0.92 * math.sin(a))]
            marks.append(line([far[0], ((far[0][0] + ix) / 2 + 0.05 * math.sin(a), (far[0][1] + iy) / 2), (ix + 0.08 * math.cos(a), iy + 0.10 * math.sin(a))], 0.0035, RED))
        marks += sign((ix, iy), [[(0.45 * math.cos(a * TAU / 10), 0.45 * math.sin(a * TAU / 10)) for a in range(11)]], 0.016, 0.0035, INK)
        marks.append(dots(P(ix, iy), 0.004, 1, 0.0055, (0.86, 0.62, 0.30), glow=(0.30, 0.17, 0.04), part="Top", facing=(0, 0, 1)))
    elif kind_ == "wrecks":
        # the sunken fleet: ships drawn going down, a cross over each, in the ice-pale sea
        marks.append(patch(tuple(centre), 0.075, m["land"], 0.55, part="Top"))
        for k, (u, v) in enumerate([(ix - 0.22, iy + 0.30), (ix + 0.28, iy + 0.05), (ix - 0.05, iy - 0.45), (ix + 0.50, iy + 0.55), (ix - 0.40, iy - 0.20)]):
            tilt = (-0.35, 0.3, -0.2, 0.4, 0.15)[k]
            c, s = math.cos(tilt), math.sin(tilt)
            ship = [[(-1, 0), (-0.5, -0.5), (0.5, -0.5), (1, 0)], [(0, -0.4), (0, 1)], [(-0.5, 0.55), (0.5, 0.55)]]
            ship = [[(x * c - y * s, x * s + y * c) for x, y in st] for st in ship]
            marks += sign((u, v), ship, 0.016, 0.0034, INK)
            marks += sign((u + 0.13, v + 0.16), [[(-1, -1), (1, 1)], [(-1, 1), (1, -1)]], 0.0065, 0.0034, RED)
    elif kind_ == "village":
        # the whole chart: a double border round it, the Brim village's huts on the big island, his harbour across
        # the water with a ship at it
        for inset in (0.010, 0.016):
            b = [(-W / 2 + inset, -D / 2 + inset), (W / 2 - inset, -D / 2 + inset), (W / 2 - inset, D / 2 - inset), (-W / 2 + inset + 0.03, D / 2 - inset), (-W / 2 + inset + 0.03, -D / 2 + inset)]
            pts3 = []
            for (x0, y0), (x1, y1) in zip(b, b[1:]):
                for s in range(8):
                    x, y = x0 + (x1 - x0) * s / 8, y0 + (y1 - y0) * s / 8
                    pts3.append((x, y, height(x, y) + drop + 0.0004))
            marks.append(stroke(pts3, 0.0026, INK, part="Top", facing=(0, 0, 1), depth=0.02))
        for u, v in [(ix - 0.10, iy + 0.10), (ix + 0.08, iy + 0.18), (ix + 0.02, iy - 0.10), (ix + 0.20, iy - 0.02), (ix - 0.14, iy - 0.16)]:
            marks += sign((u, v), [[(-0.8, -0.6), (-0.8, 0.2), (0, 0.9), (0.8, 0.2), (0.8, -0.6), (-0.8, -0.6)]], 0.008, 0.0030, INK)
        marks += sign((-0.40, -0.35), [[(-1, 0), (-0.5, -0.5), (0.5, -0.5), (1, 0)], [(0, -0.4), (0, 1)], [(0, 1), (0.7, 0.2), (0, 0.2)]], 0.013, 0.0030, INK)
        marks.append(line([(-0.40, -0.25), (-0.15, -0.05), (0.05, 0.02)], 0.0040, RED))

    if rolled:
        # the chart's left end rolled up, a cord round the roll
        x0, y0 = where(0, 0)
        rl = roll((0.0, 0.0, 0.0), D * 0.98, 0.013, sides=12, flat=0.92)
        rl.transform(Matrix.Rotation(math.pi / 2, 4, "Z"))
        rl.transform(Matrix.Translation((-W / 2 - 0.006, 0.0, 0.0)))
        link("Roll", rl, material("IoV_MapbrimRoll", BACK, 0.95), smooth=True)
        cord = tube([(-W / 2 - 0.006 + 0.0145 * math.cos(TAU * k / 10), 0.035, 0.0125 + 0.0135 * math.sin(TAU * k / 10)) for k in range(10)], 0.0024, 5, closed=True)
        ends = tube([(-W / 2 + 0.006, 0.035, 0.002), (-W / 2 + 0.030, 0.050, 0.0015), (-W / 2 + 0.050, 0.040, 0.0015)], 0.0022, 5)
        link("Cord", merge([cord, ends]), from_library("IoV_MapbrimCord", ((0.38, 0.22, 0.14), 1.0, 0.0)), smooth=True)

    export(out, name, icon_from=(0.0, -0.38, 1.0), icon_roll=0.0, length=max(W, D) + (0.02 if rolled else 0.0), marks=marks, texture=512, turn_outwards=False, grain=0.6, density=2.0)
    pictures(out, name, (0.0, 0.0, 0.01), 0.18)
