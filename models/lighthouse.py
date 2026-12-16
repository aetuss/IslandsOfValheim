# The old lighthouse on some islets (IsletLighthouse.cs): a round dry-stone tower on a plinth, a wooden door at its
# foot between heavy jamb stones, corbels carrying a wooden gallery with a rail, and on it a closed lantern room
# (eight posts, a window between each two) under a conical shingle roof with a Norse weather vane. Inside the lantern
# room a brazier; lit, its flames and a warm glow show through the windows (the user's choice, 2026-12-16: option C).
#
# One shape for every land: the game draws its stone, timber, door and roof with the game's own building materials
# (the Meadows' grey stone and wood, the Mistlands' black marble, the Ashlands' grausten...), so a land's lighthouse
# is a palette, not a model (IsletLighthouses.Palette). The game's building pictures are atlases (the Meadows stone
# is only the lower left of its picture, the rest blank or other stone: the first try tiled all of it and the tower
# came out in white blocks, 2026-12-16), so each part's unwrapping is in metres inside a window of a set size, and
# the land's palette maps that window onto the part of its picture it uses (the material's texture scale and offset):
#   Stone: windows of STONE_WIN metres; each face a patch at a random place in it (the tower's in cells of three
#     courses), so the seams fall between stones and no two patches are alike;
#   Roof: windows of ROOF_WIN metres, the grain running down the window (v, down the slope), each face its own patch;
#   Timber, Door: plain metres, the grain along u, along each face's longer side (the game's own pole's and door's scale make them its planks);
#   Iron, Bronze, Soot, Slit: our own plain colour (their looks);
#   Glow: the lit lantern room's inside, alight only while it burns (its v runs up the room, 0 to 1);
#   Far*: the same, much simpler, for the far level of detail.
# Made standing: z up, metres, its foot's middle at 0, the ground at z 0, the door facing -y.
#   blender --background --factory-startup --python models/lighthouse.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(1627)

# ---- the measures (metres) ----
PLINTH_R, PLINTH_TOP, FOUND = 2.36, 0.55, -0.60   # the plinth: its radius, its top; its foot under the ground
SHAFT_R0, SHAFT_R1 = 1.92, 1.56                   # the tower's radius at its foot and at its top
SHAFT_TOP = 7.10
DECK_Z0, DECK_Z1, DECK_R = 7.70, 7.88, 2.24       # the gallery's floor
RAIL_R, RAIL_H = 2.13, 0.92
LANT_R, LANT_IN = 1.38, 1.13                      # the lantern room's wall, outside and in
SILL_Z, HEAD_Z0, HEAD_Z1 = 8.42, 9.87, 10.13      # the windows between the sill and the head beam (taller: Fable's review)
POSTS = 8
EAVE_R, EAVE_Z, APEX_Z = 1.84, 10.09, 12.05       # the roof (some 47 degrees)
SEG = 24                                          # the tower's sides
COURSE = 0.46                                     # a course of the tower's stone

# the windows the palettes map onto their pictures (metres; IsletLighthouses.Palette, keep in step)
STONE_WIN = (3.75, 2.00)
ROOF_WIN = (1.90, 5.00)

def shaft_r(z):
    t = max(0.0, min(1.0, (z - PLINTH_TOP) / (SHAFT_TOP - PLINTH_TOP)))
    return SHAFT_R0 + (SHAFT_R1 - SHAFT_R0) * (t ** 0.85)

# ---- the unwrapping ----
def _uv_layer(bm):
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")

def _box_uv(f, co):
    # a point of a face seen square on from its main direction: (across, up) in metres
    n = f.normal
    ax = max(range(3), key=lambda i: abs(n[i]))
    x, y, z = co
    if ax == 2:
        return (x, y if n.z > 0 else -y)
    if ax == 0:
        return ((y if n.x > 0 else -y), z)
    return ((-x if n.y > 0 else x), z)

def _angles(f):
    # each corner's angle round the up axis, unbroken across the seam at the back; a corner on the axis itself (a
    # cone's tip, a disc's middle) takes the others' mean
    a = [math.atan2(l.vert.co.y, l.vert.co.x) if math.hypot(l.vert.co.x, l.vert.co.y) > 1e-4 else None for l in f.loops]
    known = [x for x in a if x is not None]
    if known and max(known) - min(known) > math.pi:  # (a face across the seam)
        a = [x + math.tau if x is not None and x < 0 else x for x in a]
        known = [x for x in a if x is not None]
    mean = sum(known) / len(known) if known else 0.0
    return [mean if x is None else x for x in a]

def _patch(seed, i, j, need_u, need_v, win, margin=0.0):
    # where a patch of need_u x need_v metres goes in a window: anywhere it fits, the same for the same cell
    r = random.Random(hash((seed, i, j)) & 0xffffffff)
    du = max(0.0, win[0] - need_u - 2 * margin)
    dv = max(0.0, win[1] - need_v - 2 * margin)
    return (margin + r.uniform(0, du), margin + r.uniform(0, dv))

def win_box(bm, win, seed):
    # each face its own patch in the window (a block's faces; a step's top; a plank)
    lay = _uv_layer(bm)
    for k, f in enumerate(bm.faces):
        pts = [_box_uv(f, l.vert.co) for l in f.loops]
        u0, v0 = min(p[0] for p in pts), min(p[1] for p in pts)
        u1, v1 = max(p[0] for p in pts), max(p[1] for p in pts)
        su = min(1.0, win[0] / max(u1 - u0, 1e-4))  # (a face bigger than the window squeezed into it: none are, nearly)
        sv = min(1.0, win[1] / max(v1 - v0, 1e-4))
        ou, ov = _patch(seed, k, 0, (u1 - u0) * su, (v1 - v0) * sv, win)
        for l, p in zip(f.loops, pts):
            l[lay].uv = (ou + (p[0] - u0) * su, ov + (p[1] - v0) * sv)
    return bm

def win_cyl(bm, radius, win, seed, cell=(1.9, 3 * COURSE), z0=PLINTH_TOP):
    # round the up axis, in cells (cell metres round and up), each cell a patch of the window; flat tops and bottoms
    # each face its own patch
    lay = _uv_layer(bm)
    side = []
    for k, f in enumerate(bm.faces):
        if abs(f.normal.z) > 0.7:
            pts = [(l.vert.co.x, l.vert.co.y) for l in f.loops]
            u0, v0 = min(p[0] for p in pts), min(p[1] for p in pts)
            eu, ev = max(p[0] for p in pts) - u0, max(p[1] for p in pts) - v0
            s = min(1.0, win[0] / max(eu, 1e-4), win[1] / max(ev, 1e-4))  # (a disc wider than the window squeezed in: the plinth's foot, unseen)
            ou, ov = _patch(seed + 7, k, 1, eu * s, ev * s, win)
            for l, p in zip(f.loops, pts):
                l[lay].uv = (ou + (p[0] - u0) * s, ov + (p[1] - v0) * s)
            continue
        us = [a * radius for a in _angles(f)]
        zs = [l.vert.co.z for l in f.loops]
        cu, cz = sum(us) / len(us), sum(zs) / len(zs)
        j = math.floor((cz - z0) / cell[1])
        shift = cell[0] / 2 if j % 2 else 0.0  # (every other row of cells half a cell along: no straight seams up the tower)
        i = math.floor((cu - shift) / cell[0])
        side.append((f, i, j, [(u - shift - i * cell[0], z - (z0 + j * cell[1])) for u, z in zip(us, zs)]))
    # each cell's patch as big as its faces reach (a face is in the cell its middle is in), wherever it fits
    reach = {}
    for f, i, j, pts in side:
        lo_u, lo_v, hi_u, hi_v = reach.get((i, j), (0.0, 0.0, 0.0, 0.0))
        reach[(i, j)] = (min(lo_u, min(p[0] for p in pts)), min(lo_v, min(p[1] for p in pts)), max(hi_u, max(p[0] for p in pts)), max(hi_v, max(p[1] for p in pts)))
    for f, i, j, pts in side:
        lo_u, lo_v, hi_u, hi_v = reach[(i, j)]
        ou, ov = _patch(seed, i, j, hi_u - lo_u, hi_v - lo_v, win)
        for l, p in zip(f.loops, pts):
            l[lay].uv = (ou + p[0] - lo_u, ov + p[1] - lo_v)
    return bm

def win_cone(bm, apex_z, win, seed):
    # a roof: each face its own patch, laid flat on it: v straight down its slope (the grain) at its middle, u across
    # (the way round sheared the grain on the tapering faces into a harlequin, Fable's review)
    lay = _uv_layer(bm)
    down = Vector((0.0, 0.0, -1.0))
    for k, f in enumerate(bm.faces):
        n = f.normal
        c = f.calc_center_median()
        g = down - n * down.dot(n)
        if g.length < 0.2:  # (a flat face, the soffit: down the slope is out from the middle)
            g = Vector((c.x, c.y, 0.0))
        g = g.normalized() if g.length > 1e-6 else Vector((1.0, 0.0, 0.0))
        across = n.cross(g).normalized()
        pts = [((l.vert.co - c).dot(across), -(l.vert.co - c).dot(g)) for l in f.loops]
        u0, v0 = min(p[0] for p in pts), min(p[1] for p in pts)
        eu, ev = max(p[0] for p in pts) - u0, max(p[1] for p in pts) - v0
        s = min(1.0, win[0] / max(eu, 1e-4), win[1] / max(ev, 1e-4))
        ou, ov = _patch(seed, k, 2, eu * s, ev * s, win)
        for l, p in zip(f.loops, pts):
            l[lay].uv = (ou + (p[0] - u0) * s, ov + (p[1] - v0) * s)
    return bm

def grain(bm):
    # timber: metres, the grain (u) along each face's longer side
    lay = _uv_layer(bm)
    for f in bm.faces:
        pts = [_box_uv(f, l.vert.co) for l in f.loops]
        eu = max(p[0] for p in pts) - min(p[0] for p in pts)
        ev = max(p[1] for p in pts) - min(p[1] for p in pts)
        for l, p in zip(f.loops, pts):
            l[lay].uv = (p[1], p[0]) if ev > eu else p
    return bm

def grain_round(bm, radius):
    # a ring or a rail of timber: the grain round it
    lay = _uv_layer(bm)
    for f in bm.faces:
        for l, a in zip(f.loops, _angles(f)):
            l[lay].uv = (a * radius, l.vert.co.z + 0.3 * math.hypot(l.vert.co.x, l.vert.co.y))
    return bm

def uv_up(bm, z0, z1):
    # the glow: v from the bottom of the room (0) to its top (1), so the mod can make it brighter low down, by the fire
    lay = _uv_layer(bm)
    for f in bm.faces:
        for l, a in zip(f.loops, _angles(f)):
            l[lay].uv = (a / math.tau, (l.vert.co.z - z0) / (z1 - z0))
    return bm

def plain(bm):
    # a part in our own plain colour: its unwrapping doesn't matter
    lay = _uv_layer(bm)
    for f in bm.faces:
        for l in f.loops:
            l[lay].uv = _box_uv(f, l.vert.co)
    return bm

def inward(bm):
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm

def ring(r_in, r_out, z0, z1, sides, wob=None):
    # a thick ring (a wall or a beam round the room): a closed profile turned round
    prof = [(r_in, z0), (r_out, z0), (r_out, z1), (r_in, z1), (r_in, z0)]
    return lathe(prof, sides, caps=False, wobble=wob)

def block(c, size, turn=0.0, jitter=0.0):
    # a stone or a timber, a little uneven (made by hand)
    bm = box(c, size, turn)
    if jitter:
        for v in bm.verts:
            v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * jitter
    return bm

def radial(r, z, size, a, jitter=0.0):
    # a block whose depth runs out from the middle, at angle a
    return block((r * math.cos(a), r * math.sin(a), z), size, a, jitter)

# the stone a little uneven, course by course (dry stone: no two courses quite the same)
def by_hand(a, z):
    c = int(z / COURSE)
    return 1.0 + 0.007 * math.sin(3 * a + c * 1.7) + 0.005 * math.sin(7 * a + c * 2.9)  # (more and it looked like clay, Fable's review)

seeds = iter(range(100, 10000, 37))
def S():
    return next(seeds)

# ================= the near look =================
stone, timber, door, roof, iron, bronze, soot, slit, glow = ([] for _ in range(9))

# the plinth, a step in to the tower, the tower
plinth = lathe([(PLINTH_R + 0.05, FOUND), (PLINTH_R, PLINTH_TOP - 0.12), (PLINTH_R - 0.10, PLINTH_TOP), (shaft_r(PLINTH_TOP) + 0.02, PLINTH_TOP)], SEG, wobble=by_hand)
stone.append(win_cyl(plinth, PLINTH_R, STONE_WIN, S(), cell=(3 * math.tau * PLINTH_R / SEG, 1.3), z0=FOUND))
zs = [PLINTH_TOP] + [PLINTH_TOP + COURSE * i for i in range(1, 40) if PLINTH_TOP + COURSE * i < SHAFT_TOP - 0.05] + [SHAFT_TOP]
shaft = lathe([(shaft_r(z), z) for z in zs], SEG, wobble=by_hand, caps=False)
stone.append(win_cyl(shaft, (SHAFT_R0 + SHAFT_R1) / 2, STONE_WIN, S(), cell=(4 * math.tau * (SHAFT_R0 + SHAFT_R1) / 2 / SEG, 3 * COURSE)))
# a course standing out where the tower ends, under the corbels
stone.append(win_cyl(lathe([(SHAFT_R1 - 0.02, SHAFT_TOP - 0.22), (SHAFT_R1 + 0.12, SHAFT_TOP - 0.18), (SHAFT_R1 + 0.14, SHAFT_TOP), (SHAFT_R1 - 0.1, SHAFT_TOP)], SEG, wobble=by_hand), SHAFT_R1, STONE_WIN, S(), cell=(4 * math.tau * SHAFT_R1 / SEG, 1.0), z0=SHAFT_TOP - 0.5))
# the corbels: stepped stones carrying the gallery, twelve round
for i in range(12):
    a = math.tau * (i + 0.5) / 12
    stone.append(win_box(radial(SHAFT_R1 + 0.10, SHAFT_TOP + 0.13, (0.55, 0.34, 0.26), a, 0.012), STONE_WIN, S()))
    stone.append(win_box(radial(SHAFT_R1 + 0.26, SHAFT_TOP + 0.40, (0.80, 0.38, 0.30), a, 0.012), STONE_WIN, S()))
# a stone core from the tower's top up to the gallery floor, under it
stone.append(win_cyl(lathe([(0.0, SHAFT_TOP), (SHAFT_R1 + 0.02, SHAFT_TOP), (SHAFT_R1 + 0.02, DECK_Z0), (0.0, DECK_Z0)], SEG, caps=False), SHAFT_R1, STONE_WIN, S(), cell=(4 * math.tau * SHAFT_R1 / SEG, 1.0), z0=SHAFT_TOP))

# the door at its foot: heavy jamb stones and a lintel standing out of the round wall, steps up to it
DOOR_W = 1.10
front = -shaft_r(1.4)
for side in (-1, 1):
    x = side * (DOOR_W / 2 + 0.19)
    z = PLINTH_TOP
    for h in (0.78, 0.62, 0.74):
        stone.append(win_box(block((x, front + 0.08, z + h / 2), (0.40 + rnd.uniform(0, 0.04), 0.62, h - 0.02), 0.0, 0.008), STONE_WIN, S()))  # (sunk into the wall, square: Fable's review)
        z += h
lintel_z = PLINTH_TOP + 0.78 + 0.62 + 0.74
stone.append(win_box(block((0.0, front + 0.06, lintel_z + 0.25), (DOOR_W + 0.75, 0.66, 0.50), 0.0, 0.008), STONE_WIN, S()))
# a relieving stone over the lintel
stone.append(win_box(block((0.0, front + 0.10, lintel_z + 0.66), (0.70, 0.50, 0.34), 0.0, 0.008), STONE_WIN, S()))
for (zt, y0, y1) in ((0.40, -PLINTH_R + 0.05, -PLINTH_R - 0.40), (0.18, -PLINTH_R - 0.40, -PLINTH_R - 0.78)):
    stone.append(win_box(block((0.0, (y0 + y1) / 2, (zt + FOUND) / 2), (DOOR_W + 0.55, abs(y1 - y0), zt - FOUND), 0.0, 0.012), STONE_WIN, S()))
# the door: upright planks (the grain up them), two iron straps, a ring
door_y = front - 0.10
planks = 5
for i in range(planks):
    w = DOOR_W / planks
    x = -DOOR_W / 2 + w * (i + 0.5)
    top = lintel_z + rnd.uniform(-0.03, 0.0)
    door.append(grain(block((x, door_y + rnd.uniform(-0.01, 0.01), (PLINTH_TOP + top) / 2), (w - 0.012, 0.09, top - PLINTH_TOP), 0.0, 0.004)))
for z in (PLINTH_TOP + 0.45, lintel_z - 0.45):
    iron.append(block((0.0, door_y - 0.065, z), (DOOR_W - 0.04, 0.04, 0.10)))
    for x in (-0.42, -0.14, 0.14, 0.42):
        iron.append(block((x, door_y - 0.09, z), (0.05, 0.02, 0.05)))
handle = [(0.30 + 0.085 * math.sin(math.tau * i / 8), door_y - 0.11, 1.35 - 0.085 * math.cos(math.tau * i / 8)) for i in range(8)]
iron.append(tube(handle, 0.022, 5, closed=True))

# two slit windows up the tower, dark, each in a frame of stones
for (a_deg, z0, z1) in ((-35.0, 3.30, 4.15), (125.0, 5.05, 5.85)):
    a = math.radians(a_deg) - math.pi / 2
    r = shaft_r((z0 + z1) / 2)
    slit.append(radial(r - 0.055, (z0 + z1) / 2, (0.12, 0.30, z1 - z0), a))  # (dark, set back between its frame stones)
    for side in (-1, 1):
        c = Vector(((r - 0.03) * math.cos(a), (r - 0.03) * math.sin(a), (z0 + z1) / 2))
        tang = Vector((-math.sin(a), math.cos(a), 0.0))
        stone.append(win_box(block(tuple(c + tang * side * 0.24), (0.22, 0.22, z1 - z0 + 0.1), a + math.pi / 2, 0.008), STONE_WIN, S()))
    stone.append(win_box(radial(r + 0.0, z1 + 0.10, (0.22, 0.74, 0.18), a, 0.008), STONE_WIN, S()))
    stone.append(win_box(radial(r + 0.0, z0 - 0.08, (0.20, 0.70, 0.14), a, 0.008), STONE_WIN, S()))

# the gallery: a timber floor round the lantern room, posts and a rail
deck = lathe([(0.0, DECK_Z0), (DECK_R, DECK_Z0), (DECK_R + 0.02, DECK_Z1), (0.0, DECK_Z1)], 16)
timber.append(grain(deck))
for i in range(16):
    a = math.tau * i / 16
    timber.append(grain(radial(RAIL_R, DECK_Z1 + RAIL_H / 2, (0.12, 0.12, RAIL_H), a, 0.008)))
for z, rr in ((DECK_Z1 + RAIL_H, 0.055), (DECK_Z1 + RAIL_H * 0.5, 0.040)):
    pts = [(RAIL_R * math.cos(math.tau * i / 16), RAIL_R * math.sin(math.tau * i / 16), z) for i in range(16)]
    timber.append(grain_round(tube(pts, rr, 5, closed=True), RAIL_R))

# the lantern room: a stone wall up to the sill, eight posts with the windows between, a head beam
stone.append(win_cyl(ring(LANT_IN, LANT_R, DECK_Z1, SILL_Z - 0.06, 16, by_hand), LANT_R, STONE_WIN, S(), cell=(4 * math.tau * LANT_R / 16, 1.0), z0=DECK_Z1))
timber.append(grain_round(ring(LANT_IN - 0.02, LANT_R + 0.07, SILL_Z - 0.06, SILL_Z, 16), LANT_R))  # the sill
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    timber.append(grain(radial((LANT_R + LANT_IN) / 2, (SILL_Z + HEAD_Z0) / 2, (0.22, 0.17, HEAD_Z0 - SILL_Z), a, 0.006)))
timber.append(grain_round(ring(LANT_IN - 0.04, LANT_R + 0.06, HEAD_Z0, HEAD_Z1, 16), LANT_R))
# its inside: soot-dark walls, floor and ceiling (seen through the windows); the glow just inside them, lit
soot.append(inward(plain(lathe([(LANT_IN - 0.01, DECK_Z1), (LANT_IN - 0.01, HEAD_Z1)], 16, caps=False))))
floor = bmesh.new()
floor.faces.new([floor.verts.new(((LANT_IN - 0.01) * math.cos(math.tau * i / 16), (LANT_IN - 0.01) * math.sin(math.tau * i / 16), DECK_Z1 + 0.01)) for i in range(16)])
soot.append(plain(floor))
ceil = bmesh.new()
ceil.faces.new([ceil.verts.new(((LANT_IN - 0.01) * math.cos(math.tau * i / 16), (LANT_IN - 0.01) * math.sin(math.tau * i / 16), HEAD_Z1 - 0.005)) for i in reversed(range(16))])
soot.append(plain(ceil))
glow.append(inward(uv_up(lathe([(LANT_IN - 0.04, DECK_Z1 + 0.02), (LANT_IN - 0.04, SILL_Z), (LANT_IN - 0.04, HEAD_Z0), (LANT_IN - 0.04, HEAD_Z1 - 0.02)], 16, caps=False), DECK_Z1, HEAD_Z1)))
# the brazier: an iron bowl on three legs
BOWL_Z = DECK_Z1 + 0.42
iron.append(lathe([(0.0, BOWL_Z - 0.02), (0.20, BOWL_Z - 0.02), (0.36, BOWL_Z + 0.12), (0.42, BOWL_Z + 0.20), (0.37, BOWL_Z + 0.20), (0.30, BOWL_Z + 0.13), (0.0, BOWL_Z + 0.10)], 10, caps=False))
for k in range(3):
    a = math.tau * k / 3 + 0.4
    iron.append(tube([(0.18 * math.cos(a), 0.18 * math.sin(a), BOWL_Z), (0.34 * math.cos(a), 0.34 * math.sin(a), DECK_Z1 + 0.01)], 0.035, 4))

# the roof: a cone of shingles in courses (each course's lower edge standing out over the one below), a little flare
# at the eave; under it a soffit, and rafter ends
def roof_line(t):
    # the roof's surface from the eave (t 0) to the apex (t 1), a little concave
    r = EAVE_R * (1.0 - t) * (1.0 - 0.10 * math.sin(math.pi * t))
    z = EAVE_Z + (APEX_Z - EAVE_Z) * (t ** 1.08)
    return r, z
COURSES = 6
prof = [(0.0, EAVE_Z - 0.05), (EAVE_R - 0.15, EAVE_Z - 0.07), (EAVE_R + 0.02, EAVE_Z - 0.10)]
for k in range(COURSES):
    t0, t1 = k / COURSES * 0.92, (k + 1) / COURSES * 0.92
    r0, z0 = roof_line(t0)
    r1, z1 = roof_line(t1)
    lip = 0.07 * (1.0 - 0.5 * k / COURSES)
    prof.append((r0 + lip, z0 - lip * 0.6))      # the course's lower edge, standing out
    prof.append((r1 + 0.01, z1 - 0.02))         # its top, under the next course's edge
rt, zt = roof_line(0.92)
prof += [(rt * 0.6, zt + 0.08), (0.05, APEX_Z - 0.02), (0.0, APEX_Z)]
roof.append(win_cone(lathe(prof, 16, caps=False), APEX_Z, ROOF_WIN, S()))
for i in range(16):
    a = math.tau * (i + 0.25) / 16
    timber.append(grain(radial(EAVE_R - 0.25, EAVE_Z - 0.16, (0.55, 0.10, 0.12), a, 0.005)))
# the finial: an iron rod and knob, and a Norse weather vane (a quadrant flag) on it
iron.append(lathe([(0.0, APEX_Z - 0.10), (0.05, APEX_Z - 0.10), (0.05, APEX_Z + 0.12), (0.10, APEX_Z + 0.20), (0.06, APEX_Z + 0.28), (0.045, APEX_Z + 0.30), (0.045, APEX_Z + 0.95), (0.0, APEX_Z + 0.97)], 8, caps=False))
vane = bmesh.new()
V0 = APEX_Z + 0.42
pts = [(0.04, 0.0, V0), (0.04, 0.0, V0 + 0.42)] + [(0.04 + 0.48 * k * math.sin(t * math.pi / 2), 0.0, V0 + 0.42 * k * math.cos(t * math.pi / 2)) for t, k in ((0.15, 1.0), (0.25, 0.86), (0.35, 1.0), (0.5, 1.0), (0.6, 0.86), (0.7, 1.0), (0.85, 1.0), (0.92, 0.86), (1.0, 1.0))]  # (its curved edge notched, as the old vanes' were)
front_v = [vane.verts.new((x, -0.018, z)) for (x, _, z) in pts]
back_v = [vane.verts.new((x, 0.018, z)) for (x, _, z) in pts]
vane.faces.new(front_v)
vane.faces.new(list(reversed(back_v)))
for i in range(len(pts)):
    j = (i + 1) % len(pts)
    vane.faces.new((front_v[j], front_v[i], back_v[i], back_v[j]))
bmesh.ops.recalc_face_normals(vane, faces=vane.faces)
bronze.append(vane)
for i in range(3):  # the vane's little tassels hanging off its curved edge
    t = 0.3 + 0.3 * i
    x = 0.04 + 0.48 * math.sin(t * math.pi / 2)
    z = V0 + 0.42 * math.cos(t * math.pi / 2)
    bronze.append(tube([(x, 0.0, z), (x + 0.03, 0.0, z - 0.10)], 0.012, 4))

# ================= the far look (a few hundred triangles) =================
far_prof = [(PLINTH_R, FOUND), (PLINTH_R, PLINTH_TOP), (SHAFT_R0, PLINTH_TOP)]
far_prof += [(shaft_r(z), z) for z in (PLINTH_TOP + 1.38, PLINTH_TOP + 2.76, PLINTH_TOP + 4.14, PLINTH_TOP + 5.52)]  # (in courses of the window's height)
far_prof += [(SHAFT_R1, SHAFT_TOP), (SHAFT_R1 + 0.5, DECK_Z0 - 0.05), (0.0, DECK_Z0 - 0.05)]
far_stone = [win_cyl(lathe(far_prof, 10, caps=False), SHAFT_R0, STONE_WIN, S(), cell=(math.tau * SHAFT_R0 / 10, 1.38), z0=PLINTH_TOP),
             win_cyl(ring(LANT_IN, LANT_R, DECK_Z1, SILL_Z, 10), LANT_R, STONE_WIN, S(), cell=(2 * math.tau * LANT_R / 10, 1.0), z0=DECK_Z1)]
far_timber = [grain(lathe([(0.0, DECK_Z0 - 0.05), (DECK_R, DECK_Z0 - 0.05), (DECK_R, DECK_Z1), (0.0, DECK_Z1)], 10)),
              grain_round(ring(LANT_IN, LANT_R + 0.05, HEAD_Z0, HEAD_Z1, 10), LANT_R)]
far_soot = [plain(lathe([(0.0, SILL_Z), (LANT_R - 0.06, SILL_Z), (LANT_R - 0.06, HEAD_Z0), (0.0, HEAD_Z0)], 10))]
far_glow = [uv_up(lathe([(LANT_R - 0.04, SILL_Z + 0.02), (LANT_R - 0.04, HEAD_Z0 - 0.02)], 10, caps=False), SILL_Z, HEAD_Z0)]
far_roof = [win_cone(lathe([(0.0, EAVE_Z - 0.05), (EAVE_R + 0.03, EAVE_Z - 0.08), roof_line(0.33), roof_line(0.66), (0.0, APEX_Z)], 10, caps=False), APEX_Z, ROOF_WIN, S())]

# ---- the parts and their looks (the look is the game's colour for a part of ours; for a part on a building
# material of the game's only the icon's, and a fallback) ----
STONE_LOOK = ((0.52, 0.51, 0.48), 0.92, 0.0)
SOOT_LOOK = ((0.10, 0.09, 0.08), 0.95, 0.0)
SLIT_LOOK = ((0.07, 0.07, 0.07), 0.98, 0.0)
DARK_IRON = ((0.17, 0.16, 0.15), 0.45, 0.45)   # (the shared iron, metallic, showed the sky: pale grey tape, Fable's review)
DARK_BRONZE = ((0.40, 0.28, 0.12), 0.45, 0.55) # (the vane: not a cream flag)
ROOF_LOOK = ((0.30, 0.24, 0.18), 0.90, 0.0)
GLOW_COL = (1.0, 0.55, 0.22)
parts = [("Stone", stone, STONE_LOOK, None), ("Timber", timber, WOOD, None), ("Door", door, DARK_WOOD, None), ("Roof", roof, ROOF_LOOK, None),
         ("Iron", iron, DARK_IRON, None), ("Bronze", bronze, DARK_BRONZE, None), ("Soot", soot, SOOT_LOOK, None), ("Slit", slit, SLIT_LOOK, None),
         ("Glow", glow, ((0.95, 0.62, 0.30), 0.9, 0.0), GLOW_COL),
         ("FarStone", far_stone, STONE_LOOK, None), ("FarTimber", far_timber, WOOD, None), ("FarRoof", far_roof, ROOF_LOOK, None),
         ("FarSoot", far_soot, SOOT_LOOK, None), ("FarGlow", far_glow, ((0.95, 0.62, 0.30), 0.9, 0.0), GLOW_COL)]
for name, bms, look, glow_col in parts:
    for b in bms:
        if not b.loops.layers.uv.get("UVMap"):
            plain(b)
    ob = link(name, merge(bms), from_library("IoV_Lighthouse" + name, look, glow=glow_col or (0.0, 0.0, 0.0)))
    # white vertex colours (a shader of the game's that reads them finds them plain)
    col = ob.data.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for d in col.data:
        d.color = (1.0, 1.0, 1.0, 1.0)
    print("IoV part", name, "triangles", sum(len(p.vertices) - 2 for p in ob.data.polygons))

near = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in scene().objects if o.type == "MESH" and not o.name.startswith("Far"))
print("IoV lighthouse near triangles:", near)
export(out, "lighthouse", icon_from=(0.55, -0.80, 0.25), icon_roll=0.0, painted=True)
pictures(out, "lighthouse", (0.0, 0.0, 5.5), 12.0)
