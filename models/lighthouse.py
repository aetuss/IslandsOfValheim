# The old lighthouse on some islets (IsletLighthouse.cs): a round dry-stone tower on a plinth, a wooden door at its
# foot between heavy jamb stones, corbels carrying a wooden gallery with a rail, and on it a lantern room (eight
# posts, a window between each two) under a conical shingle roof with a Norse weather vane.
# You go in by its door (it opens inward) and up a stone stair winding round the wall about an open well, up through
# an opening in the lantern room's floor; in the room's middle, on a stone stand, stands the brazier; one bay of the
# lantern room is a doorway out onto the gallery (the user's wish, 2026-12-17: "go in by the door, climb up and light
# it"). Lit, its flames and a warm glow show through the windows (option C, 2026-12-16).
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
#   Timber, Door: plain metres, the grain along u, along each face's longer side (the game's own pole's and door's
#     scale make them its planks);
#   Iron, DoorIron, Bronze, Soot, Slit: our own plain colour (their looks); DoorIron and Door swing with the door;
#   Glow: the lit lantern room's inside, alight only while it burns (its v runs up the room, 0 to 1);
#   Hinge: a marker where the door turns (the mod takes it away);
#   Col: what you walk on and bump into (never drawn: the mod makes it the collider; Unity keeps it readable);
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

# ---- the measures (metres; the mod's IsletLighthouses keeps the lantern room's in step) ----
# (2026-12-18: the whole tower 1.45 times the size the user saw, the same shape outside, the door, steps and rails
# a person's size still: inside, the first was "so cramped walking is torture", the gallery's way 0.8 m for a player
# 0.98 across, and a closed ceiling over the stair you went through. Now the stair runs up round the wall about an
# open well, 1.15 m wide, 4.3 m clear over it, and comes up through a real opening in the lantern room's floor)
PLINTH_R, PLINTH_TOP, FOUND = 3.40, 0.55, -1.80   # the plinth: its radius, its top (the floor inside); its foot 1.8 m underground (on a slight slope it never floats: the user's wish, 2026-12-17)
SHAFT_R0, SHAFT_R1 = 2.80, 2.35                   # the tower's radius at its foot and at its top
R_IN = 2.00                                       # the hollow inside, the same all the way up
SHAFT_TOP = 10.00
DECK_Z0, DECK_Z1, DECK_R = 10.85, 11.03, 3.75     # the gallery's floor (and the lantern room's)
RAIL_R, RAIL_H = 3.65, 0.95                       # (the gallery's way, the lantern room's wall to the rail, 1.3 m)
LANT_R, LANT_IN = 2.28, R_IN                      # the lantern room's wall, outside and in
SILL_Z, HEAD_Z0, HEAD_Z1 = DECK_Z1 + 0.62, DECK_Z1 + 2.72, DECK_Z1 + 3.02  # the windows between the sill and the head beam
POSTS = 8
EAVE_R, EAVE_Z = 2.88, HEAD_Z1 - 0.04             # the roof, some 47 degrees
APEX_Z = EAVE_Z + EAVE_R * 1.07
SEG = 32                                          # the tower's sides
COURSE = 0.50                                     # a course of the tower's stone
DOOR_W = 1.25
DOOR_TOP = PLINTH_TOP + 2.30                      # the door's lintel's foot
WELL_R = 0.85                                     # the open well in the middle; the stair from it to the wall, 1.15 m
STEPS, TURNS = 48, 2.25                           # the stair: its steps, how many times round (27 degrees where you walk, 1.45 m out)
STAIR_START = math.radians(-60.0)                 # where it starts: just past the door (it passes over the door 4.3 m up)
STEP_ANGLE = TURNS * math.tau / STEPS
STEP_RISE = (DECK_Z1 - PLINTH_TOP) / STEPS
STAIR_TOP = STAIR_START + TURNS * math.tau        # where it comes up level with the lantern room's floor
OPENING = math.radians(200.0)                     # the floor's opening over the stair, back from there: 2.6 m over the stair at its far end
GALLERY_BAY = math.radians(90.0)                  # the lantern room's bay that is a doorway onto the gallery (on the floor's side)
FLOOR_T = 0.22                                    # the lantern room's floor, planks on joists
BOWL_Z = DECK_Z1 + 0.60                           # the brazier's bowl, on a stone stand in the room's middle

# the windows the palettes map onto their pictures (metres; IsletLighthouses.Palette, keep in step)
STONE_WIN = (3.75, 2.00)
STONE_IN_WIN = (1.875, 1.00)  # the inside wall: half the window, the palette maps it at twice the density (sharper close by; Inner)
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

def cyl_metres(bm, radius):
    # (2026-12-18: every surface on our own pictures, which tile: round the up axis in plain metres, a whole number of
    # 2 m pictures round so it meets itself without a seam, up in metres; flat tops and bottoms in metres too. The
    # windowed patches below were for the game's atlases)
    lay = _uv_layer(bm)
    round_m = 2.0 * max(1, round(math.tau * radius / 2.0))
    for f in bm.faces:
        if abs(f.normal.z) > 0.7:
            for l in f.loops:
                l[lay].uv = (l.vert.co.x, l.vert.co.y)
        else:
            for l, a in zip(f.loops, _angles(f)):
                l[lay].uv = (a / math.tau * round_m, l.vert.co.z)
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

def round_metres(bm, tiles=6):
    # the inside wall on our own masonry picture (2 m to it, seamless): round in metres, but a whole number of
    # pictures round the wall so it meets itself without a seam; up in metres
    lay = _uv_layer(bm)
    for f in bm.faces:
        for l, a in zip(f.loops, _angles(f)):
            l[lay].uv = (a / math.tau * tiles * 2.0, l.vert.co.z)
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


def cut(bm, drop):
    # the faces whose middles drop() picks taken away (a door's hole, a doorway's)
    gone = [f for f in bm.faces if drop(f.calc_center_median())]
    if gone:
        bmesh.ops.delete(bm, geom=gone, context="FACES")
    return bm

def facing(bm, want):
    # an open surface's faces all turned the way want(face) says is out (recalc can't know for a sheet)
    bm.normal_update()  # (a new face's normal is nothing until then: every face was turned, the ramp faced down, 2026-12-17)
    for f in bm.faces:
        if not want(f):
            f.normal_flip()
    bm.normal_update()
    return bm

def sector(r0, r1, a0, a1, z0, z1, n=3):
    # a block that is part of a ring: from radius r0 to r1, angle a0 to a1, height z0 to z1, closed
    bm = bmesh.new()
    sl = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        c, s = math.cos(a), math.sin(a)
        sl.append([bm.verts.new((r0 * c, r0 * s, z0)), bm.verts.new((r1 * c, r1 * s, z0)), bm.verts.new((r1 * c, r1 * s, z1)), bm.verts.new((r0 * c, r0 * s, z1))])
    for p, q in zip(sl, sl[1:]):
        for k in range(4):
            m = (k + 1) % 4
            bm.faces.new((p[k], p[m], q[m], q[k]))
    bm.faces.new(list(reversed(sl[0])))
    bm.faces.new(sl[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def in_door(c, half):
    return c.y < 0 and abs(c.x) < half and c.z < DOOR_TOP

def in_bay(c, below):
    # in the lantern room's doorway bay (its two faces of sixteen), below that height
    a = math.atan2(c.y, c.x) % math.tau
    return abs(((a - GALLERY_BAY + math.pi) % math.tau) - math.pi) < math.radians(22.5) and c.z < below

seeds = iter(range(100, 10000, 37))
def S():
    return next(seeds)

# ================= the near look =================
stone, timber, door, door_iron, roof, iron, bronze, soot, slit, glow, hinge, inner, flag = ([] for _ in range(13))

# the plinth, a step in to the tower, the tower: hollow, a door's hole through its foot
plinth = lathe([(PLINTH_R + 0.05, FOUND), (PLINTH_R + 0.03, (FOUND + PLINTH_TOP) / 2), (PLINTH_R, PLINTH_TOP - 0.12), (PLINTH_R - 0.10, PLINTH_TOP), (shaft_r(PLINTH_TOP) + 0.02, PLINTH_TOP)], SEG, wobble=by_hand)
stone.append(win_cyl(plinth, PLINTH_R, STONE_WIN, S(), cell=(3 * math.tau * PLINTH_R / SEG, 1.3), z0=FOUND))
# two real windows through the wall (2026-12-18, the user: black slits that showed nothing): each one of the wall's 32
# faces wide, over the stair where it looks out at eye height; deep stone reveals from the outside face to the inside
# one; too narrow to climb through, and the collider closed across them (Col is uncut)
WINDOWS = ((math.radians(219.375), 6.55), (math.radians(39.375), 4.05))   # (its middle's angle, its foot)
WIN_HALF, WIN_H = math.radians(11.25 / 2), 1.00
# (both walls get rings exactly at each window's foot and head, so the hole cut out of them is exactly the window and
# the reveals meet its edges: cut on the courses' rows, the holes were a course taller than the reveals and their
# edges stood off them, crooked, light through the gaps, the check of 2026-12-18)
WIN_ZS = [z for _, z0 in WINDOWS for z in (z0, z0 + WIN_H)]
zs = sorted(set([PLINTH_TOP, DOOR_TOP, SHAFT_TOP] + WIN_ZS + [PLINTH_TOP + COURSE * i for i in range(1, 40) if PLINTH_TOP + COURSE * i < SHAFT_TOP - 0.05]))
zs = [z for k, z in enumerate(zs) if k == 0 or z in WIN_ZS or (z - zs[k - 1] > 0.12 and not any(0 < w - z < 0.12 for w in WIN_ZS))]
def in_window(c):
    a = math.atan2(c.y, c.x)
    return any(abs(((a - wa + math.pi) % math.tau) - math.pi) < WIN_HALF * 0.9 and z0 < c.z < z0 + WIN_H for wa, z0 in WINDOWS)
shaft = cut(lathe([(shaft_r(z), z) for z in zs], SEG, wobble=by_hand, caps=False), lambda c: in_door(c, 0.85) or in_window(c))
stone.append(win_cyl(shaft, (SHAFT_R0 + SHAFT_R1) / 2, STONE_WIN, S(), cell=(4 * math.tau * (SHAFT_R0 + SHAFT_R1) / 2 / SEG, 3 * COURSE)))
# the inside: its wall, its floor of flags
# (2026-12-18, the user's try: up past the gallery's floor to the lantern room's sill in one piece, open only at the
# gallery's doorway: a lining of its own over the sill left a slit of sky at its foot, and the gallery's timber ring
# behind it showed through in broken pieces)
SILL_IN_TOP = SILL_Z - 0.10
zi = sorted(set([PLINTH_TOP, DOOR_TOP, DECK_Z0, DECK_Z1, SILL_IN_TOP] + WIN_ZS + [PLINTH_TOP + COURSE * i for i in range(1, 40) if PLINTH_TOP + COURSE * i < DECK_Z0 - 0.05]))
zi = [z for k, z in enumerate(zi) if k == 0 or z in (DECK_Z1, SILL_IN_TOP) or z in WIN_ZS or (z - zi[k - 1] > 0.12 and not any(0 < w - z < 0.12 for w in WIN_ZS))]
inside = cut(lathe([(R_IN, z) for z in zi], SEG, caps=False), lambda c: in_door(c, DOOR_W / 2 + 0.12) or in_window(c) or (c.z > DECK_Z1 and in_bay(c, 99.0)))
# (the inside its own part at twice the stone's density: close by on the stair the game's low pictures were blocks,
# 2026-12-18)
inner.append(round_metres(inward(inside)))
# the windows' reveals: their sides, sill and head, from the inside wall's cut edge to the outside's, each corner where
# the two walls' own corners are (by_hand's unevenness too), facing into the opening; a sill stone standing out
for wa, z0 in WINDOWS:
    z1 = z0 + WIN_H
    def pin(a, z):
        return Vector((R_IN * math.cos(a), R_IN * math.sin(a), z))
    def pout(a, z):
        r = shaft_r(z) * by_hand(a % math.tau, z)
        return Vector((r * math.cos(a), r * math.sin(a), z))
    a0, a1 = wa - WIN_HALF, wa + WIN_HALF
    rev = bmesh.new()
    def quad(p):
        rev.faces.new([rev.verts.new(v) for v in p])
    quad((pin(a0, z0), pout(a0, z0), pout(a0, z1), pin(a0, z1)))     # a side
    quad((pin(a1, z1), pout(a1, z1), pout(a1, z0), pin(a1, z0)))     # the other
    quad((pin(a1, z0), pout(a1, z0), pout(a0, z0), pin(a0, z0)))     # the sill's top
    quad((pin(a0, z1), pout(a0, z1), pout(a1, z1), pin(a1, z1)))     # the head's underside
    mid = (pin(wa, (z0 + z1) / 2) + pout(wa, (z0 + z1) / 2)) / 2
    inner.append(plain(facing(rev, lambda f: f.normal.dot(mid - f.calc_center_median()) > 0)))
    # (no sill stone or lintel stuck on the outside: flat slabs on the tapering round wall, they stood off it, tilted and
    # floating, the check of 2026-12-18; the opening's own reveals are its frame)
flags = facing(lathe([(R_IN + 0.02, PLINTH_TOP + 0.003), (0.0, PLINTH_TOP + 0.003)], SEG, caps=False), lambda f: f.normal.z > 0)
inner.append(plain(flags))
# the door's way through the wall: its sides and head, stones from the outside face to the inside
# (in to the inside wall's face, where its cut edge is, 22.5 degrees either side of the door's way: they stopped short
# of it and you saw out through the gap, the user's try; then 0.25 m past it, a frame standing out of the wall whose
# courses didn't run on, the check of 2026-12-18. Now flush: the jambs end at the wall's cut edge, the head is a piece
# of the round wall's own curve; all on the inside's masonry in metres, its courses level with the wall's)
DOOR_CUT = math.radians(22.5)
WAY_Y0, WAY_Y1 = -(SHAFT_R0 + 0.075), -R_IN * math.cos(DOOR_CUT)
WAY_Y, WAY_D = (WAY_Y0 + WAY_Y1) / 2, WAY_Y1 - WAY_Y0
for side in (-1, 1):
    inner.append(plain(block((side * (DOOR_W / 2 + 0.20), WAY_Y, (PLINTH_TOP + DOOR_TOP) / 2), (0.40, WAY_D, DOOR_TOP - PLINTH_TOP), 0.0, 0.0)))  # (what you bump into, the Col, stops short of the room)
inner.append(plain(sector(R_IN, SHAFT_R0 + 0.075, -math.pi / 2 - DOOR_CUT, -math.pi / 2 + DOOR_CUT, DOOR_TOP, DOOR_TOP + 0.28, 6)))
# a course standing out where the tower ends, under the corbels; the corbels in two steps; the core up to the gallery
# (the course a closed ring, no caps: with caps its ends were two stone discs right across the stair, 9.7 and 10 m up,
# drawn but not solid, the "closed place you go through" the user saw from the first, 2026-12-18)
stone.append(win_cyl(lathe([(SHAFT_R1 - 0.02, SHAFT_TOP - 0.30), (SHAFT_R1 + 0.17, SHAFT_TOP - 0.25), (SHAFT_R1 + 0.20, SHAFT_TOP), (SHAFT_R1 - 0.1, SHAFT_TOP), (SHAFT_R1 - 0.02, SHAFT_TOP - 0.30)], SEG, wobble=by_hand, caps=False), SHAFT_R1, STONE_WIN, S(), cell=(4 * math.tau * SHAFT_R1 / SEG, 1.0), z0=SHAFT_TOP - 0.5))
for i in range(16):
    a = math.tau * (i + 0.5) / 16
    stone.append(win_box(radial(SHAFT_R1 + 0.22, SHAFT_TOP + 0.19, (0.87, 0.49, 0.38), a, 0.01), STONE_WIN, S()))
    stone.append(win_box(radial(SHAFT_R1 + 0.55, SHAFT_TOP + 0.62, (1.38, 0.55, 0.46), a, 0.01), STONE_WIN, S()))
stone.append(win_cyl(ring(R_IN + 0.15, SHAFT_R1 + 0.02, SHAFT_TOP, DECK_Z0, SEG), SHAFT_R1, STONE_WIN, S(), cell=(4 * math.tau * SHAFT_R1 / SEG, 1.0), z0=SHAFT_TOP))  # (its inside face well behind the inside wall's: 2 cm apart they flickered, the game's stone showing through it in points, seen from the stair, the check of 2026-12-18)

# the door at its foot: heavy jamb stones and a lintel standing out of the round wall, steps up to it
front = -shaft_r(1.4)
for side in (-1, 1):
    x = side * (DOOR_W / 2 + 0.24)
    z = PLINTH_TOP
    for h in (0.84, 0.66, 0.80):
        stone.append(win_box(block((x, -shaft_r(z + h / 2) + 0.10, z + h / 2), (0.50 + rnd.uniform(0, 0.03), 0.62, h - 0.02), 0.0, 0.004), STONE_WIN, S()))  # (sunk into the wall as it tapers, square: Fable's reviews; over the hole's edge)
        z += h
lintel_z = DOOR_TOP
stone.append(win_box(block((0.0, front + 0.06, lintel_z + 0.25), (DOOR_W + 0.75, 0.66, 0.50), 0.0, 0.008), STONE_WIN, S()))
stone.append(win_box(block((0.0, front + 0.10, lintel_z + 0.66), (0.70, 0.50, 0.34), 0.0, 0.008), STONE_WIN, S()))
STEPS_OUT = ((0.40, -PLINTH_R + 0.05, -PLINTH_R - 0.40), (0.18, -PLINTH_R - 0.40, -PLINTH_R - 0.78))
for (zt, y0, y1) in STEPS_OUT:
    stone.append(win_box(block((0.0, (y0 + y1) / 2, (zt + FOUND) / 2), (DOOR_W + 0.55, abs(y1 - y0), zt - FOUND), 0.0, 0.012), STONE_WIN, S()))
# the door: upright planks, two iron straps, a ring; it turns on its hinge (inward, the mod swings it)
door_y = front - 0.10
planks = 5
for i in range(planks):
    w = DOOR_W / planks
    x = -DOOR_W / 2 + w * (i + 0.5)
    top = lintel_z + rnd.uniform(-0.03, 0.0)
    door.append(grain(block((x, door_y + rnd.uniform(-0.01, 0.01), (PLINTH_TOP + top) / 2), (w - 0.012, 0.09, top - PLINTH_TOP + 0.04), 0.0, 0.004)))
for z in (PLINTH_TOP + 0.45, lintel_z - 0.45):
    door_iron.append(block((0.0, door_y - 0.065, z), (DOOR_W - 0.04, 0.04, 0.10)))
    for x in (-0.42, -0.14, 0.14, 0.42):
        door_iron.append(block((x, door_y - 0.09, z), (0.05, 0.02, 0.05)))
handle = [(-0.30 + 0.085 * math.sin(math.tau * i / 8), door_y - 0.11, 1.35 - 0.085 * math.cos(math.tau * i / 8)) for i in range(8)]
door_iron.append(tube(handle, 0.022, 5, closed=True))
hinge.append(box((DOOR_W / 2 - 0.02, door_y, PLINTH_TOP + 1.0), (0.03, 0.03, 0.03)))  # (on the side away from the stair's foot: open, the door lies along the wall there, not into the first step)


# the stair: stone steps winding up round the wall, set into it, about an open well; a timber rail on the well's side
def mx(bm):
    # the stair and the floor made the other way round (mirrored across the door's line): going up, the wall is on
    # your left, so the game's camera, over your right shoulder, looks across the open well, not into the wall (the
    # first tour of this stair: the camera pressed to the wall, 2026-12-18)
    for v in bm.verts:
        v.co.x = -v.co.x
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.normal_update()
    return bm
STEP_T = STEP_RISE + 0.20  # (a step's depth under its top: thick, over the one below, the stair a solid band from under)
def stair_z(a):
    # the stair's walking line's height at angle a (from its start): what the collider's slope follows
    return PLINTH_TOP + (DECK_Z1 - PLINTH_TOP) * (a - STAIR_START) / (TURNS * math.tau)
for k in range(1, STEPS + 1):
    a0 = STAIR_START + (k - 1) * STEP_ANGLE
    top = PLINTH_TOP + k * STEP_RISE
    inner.append(mx(plain(sector(WELL_R, R_IN + 0.06, a0 - 0.01, a0 + STEP_ANGLE + 0.03, top - STEP_T, top, 2))))  # (the inside's stone: the game's floor flags, their dark joints, read on the steps as torn black holes, the user's try, 2026-12-18)
RAIL_STAIR = WELL_R + 0.07
rail_pts = []
for k in range(1, STEPS + 1):
    a = STAIR_START + (k - 0.5) * STEP_ANGLE
    top = PLINTH_TOP + k * STEP_RISE
    if k % 2 == 1:  # (all the way up: it runs on into the floor's rail round the well)
        timber.append(mx(grain(radial(RAIL_STAIR, top + 0.47, (0.08, 0.08, 0.94), a, 0.004))))
    rail_pts.append((RAIL_STAIR * math.cos(a), RAIL_STAIR * math.sin(a), top + 0.95))
rail_pts.append((RAIL_STAIR * math.cos(STAIR_TOP), RAIL_STAIR * math.sin(STAIR_TOP), DECK_Z1 + 0.95))  # (on to where the floor's rail starts: it stopped half a step short, a gap at the top, the user's try, 2026-12-18)
timber.append(mx(grain_round(tube(rail_pts, 0.04, 5), RAIL_STAIR)))

# the lantern room's floor: planks from the well's edge to the wall, from where the stair comes up round to past
# the gallery's doorway, on joists; the well open all the way up, the stair coming up through the rest (OPENING back
# from STAIR_TOP); a rail along the floor's edge (2026-12-18: a disc of planks over the well, with the stair's turn
# overhead, made the top a closed ceiling you went up through, the user's try)
FLOOR_A0, FLOOR_A1 = STAIR_TOP, STAIR_TOP + math.tau - OPENING   # the floor's part out to the wall
for i in range(8):
    a0 = FLOOR_A0 + (FLOOR_A1 - FLOOR_A0) * i / 8
    # (out past the wall's face, into the hollow behind it: ending short of it, its straight-edged pieces left
    # triangles of light against the round wall, seen from the stair, the check of 2026-12-18)
    timber.append(mx(grain(sector(WELL_R - 0.01, R_IN + 0.06, a0, a0 + (FLOOR_A1 - FLOOR_A0) / 8, DECK_Z1 - 0.10 + rnd.uniform(-0.004, 0.0), DECK_Z1, 4))))
for i in range(3):  # the joists under it, from the wall to the well's edge
    timber.append(mx(grain(radial((WELL_R + R_IN) / 2 + 0.05, DECK_Z1 - 0.10 - 0.06, (R_IN - WELL_R + 0.1, 0.14, 0.12), FLOOR_A0 + (FLOOR_A1 - FLOOR_A0) * (i + 0.5) / 3, 0.004))))
timber.append(mx(grain(radial((WELL_R + R_IN) / 2 + 0.05, DECK_Z1 - 0.10 - 0.06, (R_IN - WELL_R + 0.1, 0.16, 0.12), FLOOR_A1 - 0.03, 0.004))))   # under the opening's far edge
timber.append(mx(grain(sector(WELL_R, WELL_R + 0.12, FLOOR_A0, FLOOR_A1, DECK_Z1 - FLOOR_T, DECK_Z1 - 0.10, 8))))  # the trimmer along its edge over the well
floor_rail = []
n = 7
for i in range(n + 1):
    a = FLOOR_A0 + (FLOOR_A1 - FLOOR_A0) * i / n
    r = WELL_R + 0.07
    if i < n:
        timber.append(mx(grain(radial(r, DECK_Z1 + 0.47, (0.08, 0.08, 0.94), a, 0.004))))
    floor_rail.append((r * math.cos(a), r * math.sin(a), DECK_Z1 + 0.95))
floor_rail.insert(0, (r * math.cos(FLOOR_A0 - 0.06), r * math.sin(FLOOR_A0 - 0.06), DECK_Z1 + 0.94))  # (a little back over the stair's rail's end: the two meet with no gap)
timber.append(mx(grain_round(tube(floor_rail, 0.045, 5), WELL_R)))
for r in (WELL_R + 0.35, (WELL_R + R_IN) / 2 + 0.2, R_IN - 0.10):  # and across its far edge, where it drops 2.6 m to the stair
    timber.append(mx(grain(radial(r, DECK_Z1 + 0.47, (0.08, 0.08, 0.94), FLOOR_A1 - 0.04, 0.004))))
timber.append(mx(grain(radial((WELL_R + R_IN) / 2, DECK_Z1 + 0.95, (R_IN - WELL_R + 0.06, 0.09, 0.08), FLOOR_A1 - 0.04))))
timber.append(mx(grain(radial((WELL_R + R_IN) / 2, DECK_Z1 + 0.50, (R_IN - WELL_R + 0.06, 0.06, 0.06), FLOOR_A1 - 0.04))))

# the gallery: a timber floor round the lantern room on joists, posts and a rail
timber.append(grain(ring(R_IN + 0.03, DECK_R, DECK_Z0, DECK_Z1, SEG)))  # (its inside face behind the inside wall's: level with it they flickered, broken planks on the wall)
# its joists between the corbels, from the tower's face out to the gallery's edge (2026-12-18, the user's try: twenty
# at their own spacing ran into the sixteen corbels)
for i in range(16):
    a = math.tau * i / 16
    j0, j1 = SHAFT_R1 + 0.04, DECK_R - 0.02
    timber.append(grain(radial((j0 + j1) / 2, DECK_Z0 - 0.07, (j1 - j0, 0.12, 0.14), a, 0.0)))
for i in range(24):
    a = math.tau * i / 24
    timber.append(grain(radial(RAIL_R, DECK_Z1 + RAIL_H / 2, (0.12, 0.12, RAIL_H), a, 0.008)))
for z, rr in ((DECK_Z1 + RAIL_H, 0.055), (DECK_Z1 + RAIL_H * 0.5, 0.040)):
    pts = [(RAIL_R * math.cos(math.tau * i / 24), RAIL_R * math.sin(math.tau * i / 24), z) for i in range(24)]
    timber.append(grain_round(tube(pts, rr, 5, closed=True), RAIL_R))

# the lantern room: a stone wall up to the sill but for its doorway bay, eight posts, the windows between, a head beam
BAY = math.radians(22.5)
# (its inside face is the inside wall's, which runs on up to under the sill's cap: one surface, no seam, no slit; the
# stone's own inside face taken away, a hair behind it, it flickered through)
# (from 5 cm behind the inside wall's face: its sixteen straight sides from the wall's own radius cut 3 cm in front of
# the round wall between their corners, and their underside showed there as a dark slit, seen from the stair, the
# check of 2026-12-18)
_sill = sector(LANT_IN + 0.05, LANT_R, GALLERY_BAY + BAY, GALLERY_BAY + math.tau - BAY, DECK_Z1, SILL_Z - 0.06, 32)
_sill.normal_update()
bmesh.ops.delete(_sill, geom=[f for f in _sill.faces if f.normal.x * f.calc_center_median().x + f.normal.y * f.calc_center_median().y < -0.5 * f.calc_center_median().xy.length], context="FACES")
stone.append(win_cyl(_sill, LANT_R, STONE_WIN, S(), cell=(4 * math.tau * LANT_R / 16, 1.0), z0=DECK_Z1))
timber.append(grain_round(sector(LANT_IN - 0.04, LANT_R + 0.07, GALLERY_BAY + BAY, GALLERY_BAY + math.tau - BAY, SILL_Z - 0.10, SILL_Z, 32), LANT_R))  # (32 sides: an even ledge on the wall, not one in and out by 3 cm)
timber.append(grain(sector(LANT_IN - 0.04, LANT_R + 0.05, GALLERY_BAY - BAY, GALLERY_BAY + BAY, DECK_Z1, DECK_Z1 + 0.04, 4)))  # the doorway's threshold (over where the floor meets the wall there)
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    if abs(((a - GALLERY_BAY + math.pi) % math.tau) - math.pi) < BAY + 0.01:
        # the doorway's two posts stand on the inside wall's cut edge, in front of it: just behind it, the edge showed a
        # dark slit and the post's foot poked out past the stone, seen from the stair (the check of 2026-12-18)
        r0 = LANT_IN - 0.05
        timber.append(grain(radial((LANT_R + r0) / 2, (DECK_Z1 + HEAD_Z0) / 2, (LANT_R - r0, 0.17, HEAD_Z0 - DECK_Z1), a, 0.0)))
    else:
        timber.append(grain(radial((LANT_R + LANT_IN) / 2, (SILL_Z + HEAD_Z0) / 2, (0.22, 0.17, HEAD_Z0 - SILL_Z), a, 0.006)))
timber.append(grain_round(ring(LANT_IN - 0.04, LANT_R + 0.06, HEAD_Z0, HEAD_Z1, 16), LANT_R))
# its inside: soot-dark walls and ceiling (seen through the windows); the glow just inside them, lit (not over the
# doorway)
# (no wall of soot or glow across the windows: from the landing they were a black drum, lit an orange sheet; the bays are open, Fable's second review)
ceil = bmesh.new()
ceil.faces.new([ceil.verts.new(((LANT_IN - 0.01) * math.cos(math.tau * i / SEG), (LANT_IN - 0.01) * math.sin(math.tau * i / SEG), HEAD_Z1 - 0.005)) for i in reversed(range(SEG))])
soot.append(facing(plain(ceil), lambda f: f.normal.z < 0))  # (its face down: from the landing it showed the roof's underside, smeared)
# (the glow is the far look's only, FarGlow)
# the brazier: an iron bowl on a stone stand on the floor, past the gallery's doorway (the well's middle open now);
# a marker where it is, for the mod (its fire, its reach)
BRAZ_A, BRAZ_R = STAIR_TOP + math.radians(130.0), 1.45  # (1.36 put its basket's bars into the well's rail: the geometry audit, 2026-12-18)
BRAZ = Vector((BRAZ_R * math.cos(BRAZ_A), BRAZ_R * math.sin(BRAZ_A), 0.0))
def at_brazier(bm):
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=BRAZ)
    return mx(bm)
STAND = [(0.0, DECK_Z1 - 0.01), (0.40, DECK_Z1 - 0.01), (0.40, DECK_Z1 + 0.10), (0.29, DECK_Z1 + 0.16), (0.27, BOWL_Z - 0.08), (0.33, BOWL_Z - 0.03), (0.33, BOWL_Z), (0.0, BOWL_Z)]
inner.append(at_brazier(cyl_metres(lathe(STAND, 12), 0.33)))  # (round in metres: boxed, it read coarser than the walls, the user's try)
iron.append(at_brazier(lathe([(0.0, BOWL_Z - 0.01), (0.20, BOWL_Z - 0.01), (0.31, BOWL_Z + 0.11), (0.35, BOWL_Z + 0.18), (0.38, BOWL_Z + 0.19), (0.38, BOWL_Z + 0.22), (0.30, BOWL_Z + 0.21), (0.24, BOWL_Z + 0.12), (0.0, BOWL_Z + 0.09)], 10, caps=False)))
# our own fire basket (2026-12-18, the check: the game's brazier flames were a blocky pink and blue blob): iron bars
# rising from the bowl's rim, flaring out and curling in, a ring round them; the coals in it, cold, and their glowing
# twins (Embers: the mod shows them only while it burns)
embers = []
BARS = 10
for k in range(BARS):
    a = math.tau * k / BARS
    pts = [(rr * math.cos(a), rr * math.sin(a), z) for rr, z in ((0.36, BOWL_Z + 0.17), (0.42, BOWL_Z + 0.34), (0.43, BOWL_Z + 0.48), (0.39, BOWL_Z + 0.58), (0.33, BOWL_Z + 0.60))]
    iron.append(at_brazier(tube(pts, 0.016, 4)))
iron.append(at_brazier(tube([(0.43 * math.cos(math.tau * i / 20), 0.43 * math.sin(math.tau * i / 20), BOWL_Z + 0.46) for i in range(20)], 0.014, 4, closed=True)))
for k in range(9):
    a = math.tau * k / 9 + 0.3
    rr = 0.05 + 0.15 * (k % 3) / 2
    c = (rr * math.cos(a), rr * math.sin(a), BOWL_Z + 0.12 + 0.025 * (k % 2))
    soot.append(at_brazier(block(c, (0.11, 0.09, 0.07), a, 0.015)))
    embers.append(at_brazier(block(c, (0.118, 0.098, 0.076), a, 0.015)))
braz_mark = [at_brazier(box((0.0, 0.0, 1.0), (0.03, 0.03, 0.03)))]  # (low: the mod reads only where it is round, and skips a part more than 10 m from the foot)
# the sconces: where the mod hangs the game's wall torch, always burning (the inside was a dim blue climb, 2026-12-18):
# six on the inside wall, 2.4 m over the stair under each (the last kept under the wall's top). A small box at each,
# where it meets the wall; the mod reads its points (all of them: this part's bounds would be skipped, high)
# (2026-12-18, the check: the sixth no longer up on the lantern room's doorway post, where an unlit tower showed its
# flame out at sea; all six inside the shaft, the last just past the floor's edge, under the opening, below the
# shaft's top)
sconce_mark = []
for f in (0.08, 0.22, 0.36, 0.50, 0.63, 0.775):
    a = STAIR_START + f * TURNS * math.tau
    h = min(stair_z(a) + 2.4, DECK_Z0 - 0.30)
    sconce_mark.append(mx(box(((R_IN - 0.01) * math.cos(a), (R_IN - 0.01) * math.sin(a), h), (0.03, 0.03, 0.03))))
    # our own sconce (2026-12-18: nothing of the game's on the lighthouse): an iron wall plate, an arm out and up to a
    # ring, a wooden torch in it, its pitch-wrapped head; the mod lights it 0.40 m over the mark, 0.20 m out
    p = Vector((R_IN * math.cos(a), R_IN * math.sin(a), h))
    d = Vector((-math.cos(a), -math.sin(a), 0.0))
    up = Vector((0.0, 0.0, 1.0))
    iron.append(mx(block(tuple(p + d * 0.015), (0.03, 0.10, 0.26), a, 0.0)))
    iron.append(mx(tube([tuple(p + d * 0.02 - up * 0.07), tuple(p + d * 0.11 - up * 0.03), tuple(p + d * 0.18 + up * 0.06)], 0.012, 5)))
    iron.append(mx(tube([tuple(p + d * 0.20 + up * 0.07 + Vector((math.cos(a + math.pi / 2), math.sin(a + math.pi / 2), 0.0)) * 0.045 * math.cos(math.tau * k / 10) + d * 0.045 * math.sin(math.tau * k / 10)) for k in range(10)], 0.008, 4, closed=True)))
    timber.append(mx(grain(tube([tuple(p + d * 0.19 - up * 0.12), tuple(p + d * 0.205 + up * 0.30)], 0.026, 6))))
    soot.append(mx(block(tuple(p + d * 0.207 + up * 0.33), (0.075, 0.075, 0.10), a, 0.006)))
# the roof: a cone of shingles in courses (each course's lower edge standing out over the one below), a little flare
# at the eave; under it a soffit, and rafter ends
def roof_line(t):
    r = EAVE_R * (1.0 - t) * (1.0 - 0.10 * math.sin(math.pi * t))
    z = EAVE_Z + (APEX_Z - EAVE_Z) * (t ** 1.08)
    return r, z
COURSES = 6
# (the soffit boards under it, our timber: seen from the lantern room it was the shingles' picture, coarse blocks, the
# check of 2026-12-18)
soffit = lathe([(0.0, EAVE_Z - 0.05), (EAVE_R - 0.15, EAVE_Z - 0.07), (EAVE_R + 0.02, EAVE_Z - 0.10)], 20, caps=False)
soffit = facing(soffit, lambda f: f.normal.z < 0)
_lay = _uv_layer(soffit)
for f in soffit.faces:
    for l in f.loops:
        l[_lay].uv = (l.vert.co.x, l.vert.co.y)  # (boards all one way across it)
timber.append(soffit)
prof = [(EAVE_R + 0.02, EAVE_Z - 0.10)]
for k in range(COURSES):
    t0, t1 = k / COURSES * 0.92, (k + 1) / COURSES * 0.92
    r0, z0 = roof_line(t0)
    r1, z1 = roof_line(t1)
    lip = 0.07 * (1.0 - 0.5 * k / COURSES)
    prof.append((r0 + lip, z0 - lip * 0.6))
    prof.append((r1 + 0.01, z1 - 0.02))
rt, zt = roof_line(0.92)
prof += [(rt * 0.6, zt + 0.08), (0.05, APEX_Z - 0.02), (0.0, APEX_Z)]
# our own shingles' picture (lighthouse_shingle_tex: rows of 0.25 m): v up the slope, each course of the roof three rows,
# a course's foot on a row's foot, the rows level all round; u across in metres, each face placed round by its middle
_r0, _z0 = roof_line(0.0)
_r1, _z1 = roof_line(0.92 / COURSES)
_COURSE_L = math.hypot(_r1 - _r0, _z1 - _z0)
_D0 = math.hypot(_r0 + 0.07, APEX_Z - (_z0 - 0.07 * 0.6))   # the first course's foot, from the apex
def roof_rows(bm):
    lay = _uv_layer(bm)
    down = Vector((0.0, 0.0, -1.0))
    bm.normal_update()
    for f in bm.faces:
        n = f.normal
        c = f.calc_center_median()
        g = down - n * down.dot(n)
        g = g.normalized() if g.length > 1e-6 else Vector((1.0, 0.0, 0.0))
        across = n.cross(g).normalized()
        u0 = math.atan2(c.y, c.x) * math.hypot(c.x, c.y)
        for l in f.loops:
            co = l.vert.co
            d = math.hypot(math.hypot(co.x, co.y), APEX_Z - co.z)
            l[lay].uv = (u0 + (co - c).dot(across), (_D0 - d) * 0.75 / _COURSE_L)
    return bm
roof.append(roof_rows(lathe(prof, 20, caps=False)))
for i in range(20):
    a = math.tau * (i + 0.25) / 20
    timber.append(grain(radial(EAVE_R - 0.30, EAVE_Z - 0.17, (0.65, 0.12, 0.14), a, 0.005)))
# the finial: an iron rod and knob, and a Norse weather vane (a quadrant flag, its edge notched) on it
iron.append(lathe([(0.0, APEX_Z - 0.10), (0.05, APEX_Z - 0.10), (0.05, APEX_Z + 0.12), (0.10, APEX_Z + 0.20), (0.06, APEX_Z + 0.28), (0.045, APEX_Z + 0.30), (0.045, APEX_Z + 0.95), (0.0, APEX_Z + 0.97)], 8, caps=False))
vane = bmesh.new()
V0 = APEX_Z + 0.42
pts = [(0.04, 0.0, V0), (0.04, 0.0, V0 + 0.42)] + [(0.04 + 0.48 * k * math.sin(t * math.pi / 2), 0.0, V0 + 0.42 * k * math.cos(t * math.pi / 2)) for t, k in ((0.15, 1.0), (0.25, 0.86), (0.35, 1.0), (0.5, 1.0), (0.6, 0.86), (0.7, 1.0), (0.85, 1.0), (0.92, 0.86), (1.0, 1.0))]
front_v = [vane.verts.new((x, -0.018, z)) for (x, _, z) in pts]
back_v = [vane.verts.new((x, 0.018, z)) for (x, _, z) in pts]
vane.faces.new(front_v)
vane.faces.new(list(reversed(back_v)))
for i in range(len(pts)):
    j = (i + 1) % len(pts)
    vane.faces.new((front_v[j], front_v[i], back_v[i], back_v[j]))
bmesh.ops.recalc_face_normals(vane, faces=vane.faces)
bronze.append(vane)

# ================= the far look (a few hundred triangles) =================
far_prof = [(PLINTH_R, FOUND), (PLINTH_R, (FOUND + PLINTH_TOP) / 2), (PLINTH_R, PLINTH_TOP), (SHAFT_R0, PLINTH_TOP)]
far_prof += [(shaft_r(z), z) for z in (PLINTH_TOP + (SHAFT_TOP - PLINTH_TOP) * k / 5 for k in (1, 2, 3, 4))]
far_prof += [(SHAFT_R1, SHAFT_TOP), (SHAFT_R1 + 1.0, DECK_Z0 - 0.05), (0.0, DECK_Z0 - 0.05)]
far_stone = [win_cyl(lathe(far_prof, 10, caps=False), SHAFT_R0, STONE_WIN, S(), cell=(math.tau * SHAFT_R0 / 10, (SHAFT_TOP - PLINTH_TOP) / 5), z0=PLINTH_TOP),
             win_cyl(ring(LANT_IN, LANT_R, DECK_Z1, SILL_Z, 10), LANT_R, STONE_WIN, S(), cell=(2 * math.tau * LANT_R / 10, 1.0), z0=DECK_Z1)]
far_timber = [grain(lathe([(0.0, DECK_Z0 - 0.05), (DECK_R, DECK_Z0 - 0.05), (DECK_R, DECK_Z1), (0.0, DECK_Z1)], 10)),
              grain_round(ring(LANT_IN, LANT_R + 0.05, HEAD_Z0, HEAD_Z1, 10), LANT_R)]
far_soot = [plain(lathe([(0.0, SILL_Z), (LANT_R - 0.06, SILL_Z), (LANT_R - 0.06, HEAD_Z0), (0.0, HEAD_Z0)], 10))]
far_glow = [uv_up(lathe([(LANT_R - 0.04, SILL_Z + 0.02), (LANT_R - 0.04, HEAD_Z0 - 0.02)], 10, caps=False), SILL_Z, HEAD_Z0)]
far_roof = [roof_rows(lathe([(0.0, EAVE_Z - 0.05), (EAVE_R + 0.03, EAVE_Z - 0.08), roof_line(0.33), roof_line(0.66), (0.0, APEX_Z)], 10, caps=False))]

# ================= what you walk on and bump into (Col: never drawn) =================
col = []
col.append(lathe([(0.0, FOUND), (PLINTH_R, FOUND), (PLINTH_R, PLINTH_TOP), (0.0, PLINTH_TOP)], SEG))  # the plinth, the floor inside
# (a sheet stops you, and the camera, only from its front: every sheet here faces the side you are on. The inside
# wall faced out, and from the stair you walked through it and the camera saw out, the user's try, 2026-12-17)
def out_from_axis(f):
    return f.normal.x * f.calc_center_median().x + f.normal.y * f.calc_center_median().y > 0
col.append(facing(cut(lathe([(SHAFT_R0, PLINTH_TOP), (shaft_r(DOOR_TOP), DOOR_TOP), (SHAFT_R1, SHAFT_TOP), (SHAFT_R1, DECK_Z0)], SEG, caps=False), lambda c: in_door(c, 0.85)), out_from_axis))
col.append(facing(cut(lathe([(R_IN, PLINTH_TOP), (R_IN, DOOR_TOP), (R_IN, DECK_Z0 + 0.05)], SEG, caps=False), lambda c: in_door(c, 0.75)), lambda f: not out_from_axis(f)))
for side in (-1, 1):
    col.append(box((side * (DOOR_W / 2 + 0.28), -(R_IN + 0.40), (PLINTH_TOP + DOOR_TOP) / 2), (0.50, 0.80, DOOR_TOP - PLINTH_TOP)))  # (behind the inside face)
col.append(ring(R_IN, DECK_R, DECK_Z0, DECK_Z1, SEG))                                   # the gallery's floor
col.append(ring(RAIL_R - 0.07, RAIL_R + 0.07, DECK_Z1, DECK_Z1 + 1.0, SEG))            # its rail (solid: as a sheet it faced out, and from the gallery you walked through it)
col.append(sector(LANT_IN, LANT_R, GALLERY_BAY + BAY, GALLERY_BAY + math.tau - BAY, DECK_Z1, SILL_Z, 14))
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    col.append(radial((LANT_R + LANT_IN) / 2, (DECK_Z1 + HEAD_Z0) / 2, (0.22, 0.17, HEAD_Z0 - DECK_Z1), a))
col.append(ring(LANT_IN, LANT_R, HEAD_Z0, EAVE_Z, SEG))
col.append(lathe([(0.0, HEAD_Z1), (LANT_IN, HEAD_Z1), (EAVE_R, EAVE_Z - 0.05), (0.0, APEX_Z)], 20, caps=False))  # the ceiling and the roof
# the lantern room's floor: over the well, and out to the wall from where the stair comes up to the opening's far edge
col.append(mx(sector(WELL_R - 0.02, R_IN + 0.02, FLOOR_A0 + math.radians(1.0), FLOOR_A1, DECK_Z1 - FLOOR_T, DECK_Z1, 10)))  # (the slope runs on under its start)
col.append(at_brazier(lathe([(0.0, DECK_Z1 - 0.01), (0.40, DECK_Z1 - 0.01), (0.40, BOWL_Z), (0.0, BOWL_Z)], 12)))  # the brazier's stand
for i in range(10):  # the rail along the floor's edge over the well, and across its far edge
    a0 = FLOOR_A0 + (FLOOR_A1 - FLOOR_A0) * i / 10
    a1 = FLOOR_A0 + (FLOOR_A1 - FLOOR_A0) * (i + 1) / 10
    col.append(mx(sector(WELL_R + 0.03, WELL_R + 0.11, a0 - 0.01, a1 + 0.01, DECK_Z1 - 0.01, DECK_Z1 + 1.0, 2)))
col.append(mx(radial((WELL_R + R_IN) / 2, DECK_Z1 + 0.5, (R_IN - WELL_R + 0.06, 0.10, 1.0), FLOOR_A1 - 0.04)))
# the stair as a smooth slope (the game walks a slope better than steps): from a little under the floor to the room's
ramp = bmesh.new()
N = 160
rows = []
for i in range(N + 1):
    a = STAIR_START + TURNS * math.tau * i / N
    z = PLINTH_TOP - 0.06 + (DECK_Z1 - PLINTH_TOP + 0.06) * i / N  # (rising out of the floor: an edge level with it, even 5 mm proud, stopped the walker as a wall, 2026-12-17)
    rows.append((ramp.verts.new((WELL_R * math.cos(a), WELL_R * math.sin(a), z)), ramp.verts.new((R_IN * math.cos(a), R_IN * math.sin(a), z))))
for k in (1, 2, 3):  # (and on, level with the floor, under its first few degrees: no edge where they meet)
    a = STAIR_TOP + math.radians(2.0 * k)
    rows.append((ramp.verts.new((WELL_R * math.cos(a), WELL_R * math.sin(a), DECK_Z1)), ramp.verts.new((R_IN * math.cos(a), R_IN * math.sin(a), DECK_Z1))))
for (p0, p1), (q0, q1) in zip(rows, rows[1:]):
    ramp.faces.new((p0, p1, q1, q0))
col.append(mx(facing(ramp, lambda f: f.normal.z > 0)))  # (mirrored now: its underside and edge below are made from it as it is then)
# and its underside, the steps' (from the turn below the camera rose through the stair into the turn above: a closed
# ceiling you went through, the user's try, 2026-12-17); and its edge on the well's side, both ways (the camera looks
# across the well)
under = bmesh.new()
urows = [(under.verts.new(p.co - Vector((0.0, 0.0, 0.30))), under.verts.new(q.co - Vector((0.0, 0.0, 0.30)))) for (p, q) in rows]
for (p0, p1), (q0, q1) in zip(urows, urows[1:]):
    under.faces.new((p0, p1, q1, q0))
col.append(facing(under, lambda f: f.normal.z < 0))
edge = bmesh.new()
erows = [(edge.verts.new(p.co), edge.verts.new(p.co - Vector((0.0, 0.0, 0.30)))) for (p, q) in rows]
for (p0, p1), (q0, q1) in zip(erows, erows[1:]):
    edge.faces.new((p0, p1, q1, q0))
col.append(facing(edge, lambda f: not out_from_axis(f)))
# the stair's rail on the well's side, a block a step
for k in range(1, STEPS + 1):
    a = STAIR_START + (k - 0.5) * STEP_ANGLE
    col.append(mx(radial(RAIL_STAIR, stair_z(a) + 0.5, (0.08, STEP_ANGLE * RAIL_STAIR + 0.03, 1.0), a)))
for (zt, y0, y1) in STEPS_OUT:
    col.append(box((0.0, (y0 + y1) / 2, (zt + FOUND) / 2), (DOOR_W + 0.55, abs(y1 - y0), zt - FOUND)))

# ---- the parts and their looks (the look is the game's colour for a part of ours; for a part on a building
# material of the game's only the icon's, and a fallback) ----
STONE_LOOK = ((0.52, 0.51, 0.48), 0.92, 0.0)
SOOT_LOOK = ((0.10, 0.09, 0.08), 0.95, 0.0)
SLIT_LOOK = ((0.07, 0.07, 0.07), 0.98, 0.0)
DARK_IRON = ((0.17, 0.16, 0.15), 0.70, 0.40)   # (the shared iron, metallic, showed the sky: pale grey tape, Fable's review)
DARK_BRONZE = ((0.40, 0.28, 0.12), 0.75, 0.45) # (the vane: not a cream flag)
ROOF_LOOK = ((0.30, 0.24, 0.18), 0.90, 0.0)
GLOW_COL = (1.0, 0.55, 0.22)
parts = [("Stone", stone, STONE_LOOK, None), ("Inner", inner, STONE_LOOK, None), ("Flag", flag, STONE_LOOK, None), ("Timber", timber, WOOD, None), ("Door", door, DARK_WOOD, None), ("DoorIron", door_iron, DARK_IRON, None),
         ("Roof", roof, ROOF_LOOK, None), ("Iron", iron, DARK_IRON, None), ("Bronze", bronze, DARK_BRONZE, None), ("Soot", soot, SOOT_LOOK, None),
         ("Slit", slit, SLIT_LOOK, None), ("Glow", glow, ((0.95, 0.62, 0.30), 0.9, 0.0), GLOW_COL), ("Hinge", hinge, DARK_IRON, None), ("BrazierMark", braz_mark, DARK_IRON, None), ("SconceMarks", sconce_mark, DARK_IRON, None), ("Embers", embers, ((0.55, 0.16, 0.04), 0.4, 0.0), (1.0, 0.38, 0.08)), ("Col", col, SLIT_LOOK, None),
         ("FarStone", far_stone, STONE_LOOK, None), ("FarTimber", far_timber, WOOD, None), ("FarRoof", far_roof, ROOF_LOOK, None),
         ("FarSoot", far_soot, SOOT_LOOK, None), ("FarGlow", far_glow, ((0.95, 0.62, 0.30), 0.9, 0.0), GLOW_COL)]
for name, bms, look, glow_col in parts:
    if not bms:  # (the near Glow is gone: the far look's only)
        continue
    for b in bms:
        if not b.loops.layers.uv.get("UVMap"):
            plain(b)
    ob = link(name, merge(bms), from_library("IoV_Lighthouse" + name, look, glow=glow_col or (0.0, 0.0, 0.0)))
    # white vertex colours (a shader of the game's that reads them finds them plain)
    colours = ob.data.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for d in colours.data:
        d.color = (1.0, 1.0, 1.0, 1.0)
    print("IoV part", name, "triangles", sum(len(p.vertices) - 2 for p in ob.data.polygons))

near = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in scene().objects if o.type == "MESH" and not o.name.startswith("Far") and o.name != "Col")
print("IoV lighthouse near triangles:", near)
# the inside's own masonry picture (models/_masonry.py; the mod draws the Inner part with it)
from _masonry import masonry, rubble
masonry(os.path.join(out, "lighthouse_tex.png"))
rubble(os.path.join(out, "lighthouse_stone_tex.png"))  # (the outside's dry stone: the mod draws Stone with it)
# and its own wood and shingles (models/_woodpics.py; the mod draws Timber and Door, and Roof, with them)
from _woodpics import wood, shingles
wood(os.path.join(out, "lighthouse_wood_tex.png"))
shingles(os.path.join(out, "lighthouse_shingle_tex.png"))
export(out, "lighthouse", icon_from=(0.55, -0.80, 0.25), icon_roll=0.0, painted=True)
pictures(out, "lighthouse", (0.0, 0.0, 5.5), 12.0)
