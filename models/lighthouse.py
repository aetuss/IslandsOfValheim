# The lighthouse on some islets (IsletLighthouse.cs), made again simple (2026-12-19; the user: no showpiece, only
# that it reads as a lighthouse, the player goes in and out easily and can light it). A round stone tower on a plinth
# with an open arched doorway; inside, a stone stair winding up round a middle pillar; on top, an open lantern: the
# deck within a stone parapet, eight timber posts, a timber ceiling and a conical shingle roof. The fire (the game's
# brazier, IsletLighthouse.cs) stands on the pillar's head in the middle, seen between the posts from afar.
#
# Made so it can't show a seam (the first lighthouse's trouble: many open sheets meeting, hand-cut window reveals):
#   - every stone part (plinth, tower, its bands, the corbel, the deck, the parapet, the pillar, every step) is a
#     closed solid, all joined into ONE by Blender's exact boolean, and the doorway cut out of that;
#   - the posts and the ceiling joined into one timber solid, set into the parapet and the roof;
#   - no windows;
#   - checked here before the game (audit, below): each solid closed, whatever is set in really inside what holds
#     it, no two surfaces lying on each other, the stair clear over the doorway and over your head.
# Parts: Stone (outside), Inner (inside walls, the pillar, risers), Flag (floors): all on our own masonry picture
# (the user's choice, 2026-12-19), plain metres, Flag (floors, treads, the deck), Timber, Roof;
# Col (what you walk on and bump into: closed solids, the stair a smooth slope); Far* (the far look); BrazierMark
# (where the fire goes), DoorMark (the doorway's middle; the mod turns it to face +z).
# Made standing: z up, metres, the middle of its foot at 0, the ground at z 0, the doorway facing -y.
#   blender --background --factory-startup --python models/lighthouse.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bpy, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

out = begin()

# ---- the measures (metres; IsletLighthouse.cs keeps Foundation, TopY and the brazier's place in step) ----
FOUND = -1.50                     # the foundation's foot, under the ground (on a slight slope it never floats)
FLOOR = 0.25                      # the floor inside, the doorway's sill and the plinth's top
R0, R1 = 2.60, 2.15               # the tower's radius at its foot and where the corbel starts
PLINTH_R = R0 + 0.30
R_IN = 1.65                       # the hollow inside, the same all the way up
CORBEL_Z = 8.00
TOP = 9.00                        # the deck: the lantern's floor
DECK_R = 3.15                     # the corbel's and the parapet's outside
PARA_IN, PARA_Z = 2.85, TOP + 1.00
CEIL_Z = TOP + 2.95               # the ceiling's underside
CEIL_R = 3.25
EAVE_Z, EAVE_R = CEIL_Z + 0.10, 3.60
APEX_Z = EAVE_Z + 3.15
POSTS, POST_W, POST_R = 8, 0.22, (PARA_IN + DECK_R) / 2
PILLAR_R = 0.40
CAP_R, CAP_Z = 0.55, TOP + 0.40   # the pillar's head, the brazier on it
DOOR_W, DOOR_SIDE = 1.30, 1.60    # the doorway: its width, its sides' height (a round arch over them)
STEPS, TURNS = 34, 2.75
START = math.radians(-60.0)       # the first step, just right of the doorway (seen from inside), clear of it; round anticlockwise
SA = TURNS * math.tau / STEPS     # a step's angle
RISE = (TOP - FLOOR) / STEPS
END = START + TURNS * math.tau
THICK = 0.42                      # a step's depth under its tread
ST_IN, ST_OUT = PILLAR_R - 0.05, R_IN + 0.07  # the steps set 5 cm into the pillar and 7 cm into the wall
SEG = 48
BANDS = (3.20, 6.10)

STONE_WIN = (3.75, 2.00)          # the window the palette maps onto the game's stone (IsletLighthouse.cs)
ROOF_WIN = (1.90, 5.00)
OUT_ROUND = 16.0                  # the outside round, in metres of our 2 m masonry picture (its circumference at 2.55 m; whole pictures, no seam)
STEP_OUT = (1.70, 0.45, 0.125)    # the step before the doorway: its width, how far it stands out from the plinth, its top

def shaft_r(z):
    t = max(0.0, min(1.0, (z - FLOOR) / (CORBEL_Z - FLOOR)))
    return R0 + (R1 - R0) * (t ** 0.85)

# ---- solids ----
def sector_solid(r0, r1, a0, a1, z_lo, z_hi, n):
    # a closed piece of a ring: radii r0..r1, angles a0..a1, its bottom and top each a height or a function of the angle
    bm = bmesh.new()
    rows = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        lo = z_lo(a) if callable(z_lo) else z_lo
        hi = z_hi(a) if callable(z_hi) else z_hi
        c, s = math.cos(a), math.sin(a)
        rows.append([bm.verts.new((r * c, r * s, z)) for (r, z) in ((r0, lo), (r1, lo), (r1, hi), (r0, hi))])
    for p, q in zip(rows, rows[1:]):
        for k in range(4):
            j = (k + 1) % 4
            bm.faces.new((p[k], p[j], q[j], q[k]))
    bm.faces.new(rows[0])
    bm.faces.new(list(reversed(rows[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def solid_ob(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene().collection.objects.link(ob)
    return ob

def boolean(target, operands, op):
    # Blender's exact boolean, applied; the operands taken away
    coll = bpy.data.collections.new("ops_" + target.name)
    scene().collection.children.link(coll)
    for o in operands:
        for c in o.users_collection:
            c.objects.unlink(o)
        coll.objects.link(o)
    m = target.modifiers.new("b", "BOOLEAN")
    m.operation = op
    m.solver = "EXACT"
    m.operand_type = "COLLECTION"
    m.collection = coll
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(target.evaluated_get(dg))
    target.modifiers.clear()
    old = target.data
    target.data = me
    bpy.data.meshes.remove(old)
    for o in list(coll.objects):
        d = o.data
        bpy.data.objects.remove(o)
        bpy.data.meshes.remove(d)
    bpy.data.collections.remove(coll)
    return target

def to_bm(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    return bm

def drop(ob):
    d = ob.data
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(d)

def tower_profile():
    p = [(0.0, FOUND), (PLINTH_R, FOUND), (PLINTH_R, FLOOR), (R0, FLOOR)]
    # up the shaft every metre (its slight curve), and two bands of stone standing 8 cm out
    marks = [FLOOR + 0.5 * k for k in range(1, 16) if all(abs(FLOOR + 0.5 * k - b) > 0.3 for b in BANDS)]
    for z in sorted(marks + list(BANDS)):
        if z >= CORBEL_Z - 0.3:
            break
        if z in BANDS:
            p += [(shaft_r(z - 0.13), z - 0.13), (shaft_r(z) + 0.08, z - 0.08), (shaft_r(z) + 0.08, z + 0.08), (shaft_r(z + 0.13), z + 0.13)]
        else:
            p.append((shaft_r(z), z))
    p.append((R1, CORBEL_Z))
    for t in (0.25, 0.5, 0.75):  # the corbel: a flare out to the deck
        a = t * math.pi / 2
        p.append((R1 + (DECK_R - R1) * (1 - math.cos(a)), CORBEL_Z + (TOP - 0.22 - CORBEL_Z) * math.sin(a)))
    p += [(DECK_R, TOP - 0.22), (DECK_R, PARA_Z), (PARA_IN, PARA_Z), (PARA_IN, TOP), (R_IN, TOP)]
    # the inside wall in rings every half metre (one face from the floor to the deck was a sliver 9 m long: the game lit
    # and drew such slivers in broken strips, the in-game checks of 2026-12-19)
    p += [(R_IN, TOP - 0.5 * k) for k in range(1, int((TOP - FLOOR) / 0.5))] + [(R_IN, FLOOR), (0.0, FLOOR)]
    return p

_PROF = tower_profile()
_PROF_S = [0.0]
for (r0_, z0_), (r1_, z1_) in zip(_PROF, _PROF[1:]):
    _PROF_S.append(_PROF_S[-1] + math.hypot(r1_ - r0_, z1_ - z0_))

def prof_s(r, z):
    # how far along the tower's outline (from its foot's middle, out and up) the point nearest (r, z) is: the
    # outside's pictures run up this, unbroken over the bands and the corbel
    best, best_d = 0.0, 1e9
    for k, ((r0, z0), (r1, z1)) in enumerate(zip(_PROF, _PROF[1:])):
        dr, dz = r1 - r0, z1 - z0
        L2 = dr * dr + dz * dz
        t = 0.0 if L2 < 1e-12 else max(0.0, min(1.0, ((r - r0) * dr + (z - z0) * dz) / L2))
        d = math.hypot(r0 + t * dr - r, z0 + t * dz - z)
        if d < best_d:
            best, best_d = _PROF_S[k] + t * math.sqrt(L2), d
    return best

def step_top(k):
    return FLOOR + k * RISE

def ramp_z(a):
    # the stair's slope for walking: through the middle of each tread's rise, out of the floor at its foot, level
    # with the deck at its head
    return max(FLOOR - 0.03, min(TOP, FLOOR + RISE * ((a - START) / SA + 0.5)))

def door_cutters():
    # (in past the inside wall across the doorway's whole width: to R_IN only, a 3 cm skin of wall stayed at its
    # sides inside, the audit's rays, 2026-12-19)
    y0, y1 = -(R_IN - 0.25), -(PLINTH_R + 0.30)
    b = box((0.0, (y0 + y1) / 2, FLOOR + DOOR_SIDE / 2), (DOOR_W, abs(y1 - y0), DOOR_SIDE))
    c = bmesh.new()
    bmesh.ops.create_cone(c, cap_ends=True, cap_tris=False, segments=24, radius1=DOOR_W / 2, radius2=DOOR_W / 2, depth=abs(y1 - y0))
    for v in c.verts:
        x, y, z = v.co
        v.co = Vector((x, (y0 + y1) / 2 + z, FLOOR + DOOR_SIDE + y))
    bmesh.ops.recalc_face_normals(c, faces=c.faces)  # (the swap of two axes turned it inside out: it cut nothing, the first try)
    return [solid_ob("cutA", b), solid_ob("cutB", c)]

def stone_core():
    return [solid_ob("tower", lathe(tower_profile(), SEG, caps=False)),
            solid_ob("pillar", lathe([(0.0, FLOOR - 0.10), (PILLAR_R, FLOOR - 0.10)] + [(PILLAR_R, FLOOR + 0.5 * k) for k in range(1, int((TOP - FLOOR) / 0.5) + 1)] + [(PILLAR_R, TOP + 0.10), (CAP_R, TOP + 0.28), (CAP_R, CAP_Z), (0.0, CAP_Z)], SEG, caps=False))]

# ================= the stone: one solid =================
tower, pillar = stone_core()
steps = []
for k in range(1, STEPS + 1):
    a0, a1 = START + (k - 1) * SA, START + k * SA
    steps.append(solid_ob("step%d" % k, sector_solid(ST_IN, ST_OUT, a0 - math.radians(1.5), a1, step_top(k) - THICK, step_top(k), 3)))
doorstep = solid_ob("doorstep", box((0.0, -(PLINTH_R + STEP_OUT[1] / 2 - 0.125), (STEP_OUT[2] - 0.60) / 2), (STEP_OUT[0], STEP_OUT[1] + 0.25, STEP_OUT[2] + 0.60)))  # (the user's wish, 2026-12-19: a step up to the plinth)
boolean(tower, [pillar, doorstep] + steps, "UNION")
boolean(tower, door_cutters(), "DIFFERENCE")
stone = tower

# ---- the timber: the posts and the ceiling, one solid ----
ceiling = solid_ob("Timber", lathe([(0.0, CEIL_Z), (CEIL_R, CEIL_Z), (CEIL_R, EAVE_Z + 0.06), (0.0, EAVE_Z + 0.06)], SEG, caps=False))
posts = []
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    posts.append(solid_ob("post%d" % i, box((POST_R * math.cos(a), POST_R * math.sin(a), (PARA_Z - 0.12 + CEIL_Z + 0.05) / 2), (POST_W, POST_W, CEIL_Z + 0.05 - (PARA_Z - 0.12)), turn=a)))
boolean(ceiling, posts, "UNION")
timber = ceiling

roof = solid_ob("RoofSolid", lathe([(0.0, EAVE_Z), (EAVE_R, EAVE_Z), (EAVE_R, EAVE_Z + 0.16), (EAVE_R * 0.55, EAVE_Z + 0.16 + (APEX_Z - EAVE_Z) * 0.45), (0.10, APEX_Z), (0.0, APEX_Z)], SEG, caps=False))

# ================= the audit =================
problems = []
def closed(ob, label):
    bm = to_bm(ob)
    bad = sum(1 for e in bm.edges if len(e.link_faces) != 2)
    bm.free()
    print("IoV audit:", label, "open edges", bad)
    if bad:
        problems.append("%s: %d open edges" % (label, bad))

def bvh(ob):
    bm = to_bm(ob)
    bm.normal_update()
    t = BVHTree.FromBMesh(bm)
    bm.free()
    return t

def inside(tree, p):
    hit = tree.find_nearest(p)
    return hit[0] is not None and (hit[0] - p).dot(hit[1]) > 0.0

for ob, label in ((stone, "stone"), (timber, "timber"), (roof, "roof")):
    closed(ob, label)
t_stone, t_timber, t_roof = bvh(stone), bvh(timber), bvh(roof)
# whatever of the timber is set in, really inside what holds it (a post's foot in the parapet, the ceiling's top in the roof)
for v in timber.data.vertices:
    p = v.co
    if p.z < PARA_Z - 1e-4 and not inside(t_stone, p):
        problems.append("timber pokes out of the parapet at %s" % tuple(round(c, 3) for c in p))
    if p.z > EAVE_Z + 1e-4 and not inside(t_roof, p):
        problems.append("timber pokes out of the roof at %s" % tuple(round(c, 3) for c in p))
# no two surfaces on each other (a flicker): every face's middle of one solid against the others
def lying_on(a_ob, a_label, tree_b, b_label):
    n = 0
    for f in a_ob.data.polygons:
        c = f.center
        hit = tree_b.find_nearest(c)
        if hit[0] is not None and hit[3] < 0.004 and abs(Vector(hit[1]).dot(f.normal)) > 0.98:
            n += 1
    print("IoV audit:", a_label, "on", b_label, n)
    if n:
        problems.append("%d faces of the %s lie on the %s" % (n, a_label, b_label))
lying_on(timber, "timber", t_stone, "stone")
lying_on(timber, "timber", t_roof, "roof")
lying_on(roof, "roof", t_stone, "stone")
# the stair over the doorway: its underside clear of the arch's top, wherever they are over each other
clear = 99.0
for k in range(1, STEPS + 1):
    a0, a1 = START + (k - 1) * SA, START + k * SA
    for i in range(21):
        a = a0 + (a1 - a0) * i / 20
        for r in (R_IN - 0.25, R_IN - 0.02, ST_OUT):
            x, y = r * math.cos(a), r * math.sin(a)
            if abs(x) < DOOR_W / 2 and y < 0:
                arch = FLOOR + DOOR_SIDE + math.sqrt(max(0.0, (DOOR_W / 2) ** 2 - x * x))
                bottom = step_top(k) - THICK
                if bottom > FLOOR + 0.01:
                    clear = min(clear, bottom - arch)
print("IoV audit: the stair over the doorway's arch, clear by %.2f m" % clear)
if clear < 0.05:
    problems.append("the stair cuts the doorway's arch (%.2f m)" % clear)
# no thin skins anywhere (a sliver of wall left by a cut, a crack between two parts): from every face's middle in
# through the solid, the next surface at least 6 cm on
for ob, tree, label in ((stone, t_stone, "stone"), (timber, t_timber, "timber"), (roof, t_roof, "roof")):
    thin = []
    for f in ob.data.polygons:
        if f.area < 1e-4:
            continue
        n = Vector(f.normal)
        hit = tree.ray_cast(Vector(f.center) - n * 0.002, -n, 0.06)
        if hit[0] is not None and Vector(hit[1]).dot(n) < -0.9:  # (a skin: two faces back to back; not a sharp corner)
            thin.append(tuple(round(c, 2) for c in f.center))
    print("IoV audit: thin places in the", label, len(thin), thin[:6])
    if thin:
        problems.append("%d thin places in the %s" % (len(thin), label))
# the doorway really open, a player's width and height (rays straight in from outside must reach the inside)
shut = 0
for x in (-0.40, 0.0, 0.40):
    for i in range(9):
        z = FLOOR + 0.10 + 2.00 * i / 8
        hit = t_stone.ray_cast(Vector((x, -6.0, z)), Vector((0.0, 1.0, 0.0)))
        if hit[0] is None or hit[0].y < -(R_IN - 0.05):
            shut += 1
            print("IoV audit: doorway ray at x %.2f z %.2f stopped at %s" % (x, z, None if hit[0] is None else tuple(round(c, 2) for c in hit[0])))
print("IoV audit: doorway rays stopped", shut, "of 27")
if shut:
    problems.append("the doorway is shut for %d of 27 rays" % shut)
# headroom on the stair: from a tread to the underside of the turn above
per_turn = STEPS / TURNS
head = min(step_top(k + int(math.floor(per_turn))) - THICK - step_top(k) for k in range(1, STEPS - int(per_turn) + 1))
print("IoV audit: headroom on the stair %.2f m" % head)
if head < 2.1:
    problems.append("headroom on the stair only %.2f m" % head)
print("IoV audit: steps %d, a rise %.3f m, a step %.1f degrees (%.2f m at the middle), %.2f turns" % (STEPS, RISE, math.degrees(SA), SA * (ST_IN + R_IN) / 2, TURNS))
print("IoV audit problems:", len(problems))
for p in problems:
    print("IoV audit PROBLEM:", p)

# ================= the unwrapping and the parts =================
def lay(bm):
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")

def _box_uv(n, co):
    ax = max(range(3), key=lambda i: abs(n[i]))
    x, y, z = co
    if ax == 2:
        return (x, y if n.z > 0 else -y)
    if ax == 0:
        return ((y if n.x > 0 else -y), z)
    return ((-x if n.y > 0 else x), z)

def _angles(f):
    a = [math.atan2(l.vert.co.y, l.vert.co.x) if math.hypot(l.vert.co.x, l.vert.co.y) > 1e-4 else None for l in f.loops]
    known = [x for x in a if x is not None]
    if known and max(known) - min(known) > math.pi:
        a = [x + math.tau if x is not None and x < 0 else x for x in a]
        known = [x for x in a if x is not None]
    mean = sum(known) / len(known) if known else 0.0
    return [mean if x is None else x for x in a]

def _patch(seed, i, j, need_u, need_v, win):
    r = random.Random(hash((seed, i, j)) & 0xffffffff)
    return (r.uniform(0, max(0.0, win[0] - need_u)), r.uniform(0, max(0.0, win[1] - need_v)))

def patch_face(f, uv, seed, k, win, pts):
    u0, v0 = min(p[0] for p in pts), min(p[1] for p in pts)
    eu, ev = max(p[0] for p in pts) - u0, max(p[1] for p in pts) - v0
    s = min(1.0, win[0] / max(eu, 1e-4), win[1] / max(ev, 1e-4))
    ou, ov = _patch(seed, k, 9, eu * s, ev * s, win)
    for l, p in zip(f.loops, pts):
        l[uv].uv = (ou + (p[0] - u0) * s, ov + (p[1] - v0) * s)

def radial(f):
    c = f.calc_center_median()
    r = math.hypot(c.x, c.y)
    return (f.normal.x * c.x + f.normal.y * c.y) / r if r > 1e-4 else 0.0

def stone_parts(ob):
    # the one stone solid split by what you see: outside (Stone), floors and treads (Flag), the rest inside (Inner)
    bm = to_bm(ob)
    bm.normal_update()
    uv = lay(bm)
    kind = {}
    for f in bm.faces:
        c = f.calc_center_median()
        rc = math.hypot(c.x, c.y)
        up = f.normal.z > 0.7
        in_door = abs(c.x) < DOOR_W / 2 + 0.01 and c.y < -(R_IN - 0.05) and c.z < FLOOR + DOOR_SIDE + DOOR_W / 2 + 0.01
        # (the game's stone only where it's seen from outside: close by, on the parapet and in the doorway, its coarse
        # picture was blocks of pixels, and the stone floor's picture is cut into holes where its alpha is low: the
        # first in-game check, 2026-12-19; those are on our own masonry)
        if rc <= R_IN + 0.08:
            kind[f] = "Flag" if up else "Inner"
        elif up and ((c.z > TOP - 0.01 and rc < PARA_IN + 0.01) or (abs(c.z - FLOOR) < 0.01 and in_door) or (abs(c.z - STEP_OUT[2]) < 0.01 and abs(c.x) < STEP_OUT[0] / 2 + 0.01)):
            kind[f] = "Flag"
        elif c.z > TOP - 0.01 and (up or radial(f) < 0.3):
            kind[f] = "Inner"  # the parapet's top and inside
        elif in_door and not up and radial(f) < 0.5:
            kind[f] = "Inner"  # the doorway's sides and arch
        else:
            kind[f] = "Stone"
    for k, f in enumerate(bm.faces):
        kd = kind[f]
        if kd == "Flag" or (kd == "Inner" and abs(f.normal.z) > 0.7):
            for l in f.loops:
                l[uv].uv = (l.vert.co.x, l.vert.co.y)  # (our own pictures tile: plain metres)
        elif kd == "Inner":
            c = f.calc_center_median()
            if abs(radial(f)) > 0.5:  # round: a whole number of 2 m pictures round, no seam
                rr = min((PILLAR_R, CAP_R, R_IN, PARA_IN), key=lambda r: abs(r - math.hypot(c.x, c.y)))
                round_m = 2.0 * max(1, round(math.tau * rr / 2.0))
                for l, a in zip(f.loops, _angles(f)):
                    l[uv].uv = (a / math.tau * round_m, l.vert.co.z)
            else:
                for l in f.loops:
                    l[uv].uv = _box_uv(f.normal, l.vert.co)
        else:  # Stone: the outside, on our masonry as the inside (the user's choice, 2026-12-19)
            if abs(f.normal.z) > 0.7 or abs(radial(f)) > 0.3:
                # round the outside, one count of 2 m pictures for all of it; up along the tower's outline (over the
                # corbel and the bands too: by height, the corbel met its own flat underside in a seam, the audit)
                for l, a in zip(f.loops, _angles(f)):
                    l[uv].uv = (a / math.tau * OUT_ROUND, prof_s(math.hypot(l.vert.co.x, l.vert.co.y), l.vert.co.z))
            else:
                for l in f.loops:
                    l[uv].uv = _box_uv(f.normal, l.vert.co)
    # the doorway's sides and arch: one strip from the sill up the right side, over the arch and down the left side
    spring = FLOOR + DOOR_SIDE
    for f in bm.faces:
        if kind[f] != "Inner":
            continue
        c = f.calc_center_median()
        if not (abs(c.x) < DOOR_W / 2 + 0.01 and c.y < -(R_IN - 0.05) and c.z < spring + DOOR_W / 2 + 0.01) or f.normal.z > 0.7 or abs(radial(f)) > 0.5:  # (not the round inside wall by it)
            continue
        for l in f.loops:
            x, y, z = l.vert.co
            if z <= spring + 1e-4:
                p = (z - FLOOR) if (x > 0 if abs(x) > 1e-3 else c.x > 0) else DOOR_SIDE + math.pi * DOOR_W / 2 + (spring - z)
            else:
                p = DOOR_SIDE + math.atan2(z - spring, x) * DOOR_W / 2
            l[uv].uv = (y, p)
    names = ("Stone", "Inner", "Flag")
    print("IoV stone faces:", {n: sum(1 for f in bm.faces if kind[f] == n) for n in names})
    order = [names.index(kind[f]) for f in bm.faces]
    tag = bm.faces.layers.int.new("kind")
    for f, i in zip(bm.faces, order):
        f[tag] = i
    parts = {}
    for i, name in enumerate(names):
        part = bm.copy()
        t = part.faces.layers.int.get("kind")
        bmesh.ops.delete(part, geom=[f for f in part.faces if f[t] != i], context="FACES")
        part.faces.layers.int.remove(t)
        parts[name] = part
    bm.free()
    return parts

def timber_uv(ob):
    bm = to_bm(ob)
    bm.normal_update()
    uv = lay(bm)
    for f in bm.faces:
        pts = [_box_uv(f.normal, l.vert.co) for l in f.loops]
        eu = max(p[0] for p in pts) - min(p[0] for p in pts)
        ev = max(p[1] for p in pts) - min(p[1] for p in pts)
        for l, p in zip(f.loops, pts):
            l[uv].uv = (p[1], p[0]) if ev > eu else p
    return bm

def roof_uv(ob):
    bm = to_bm(ob)
    bm.normal_update()
    uv = lay(bm)
    down = Vector((0.0, 0.0, -1.0))
    for k, f in enumerate(bm.faces):
        n = f.normal
        c = f.calc_center_median()
        g = down - n * down.dot(n)
        if g.length < 0.2:
            g = Vector((c.x, c.y, 0.0))
        g = g.normalized() if g.length > 1e-6 else Vector((1.0, 0.0, 0.0))
        across = n.cross(g).normalized()
        patch_face(f, uv, 53, k, ROOF_WIN, [((l.vert.co - c).dot(across), -(l.vert.co - c).dot(g)) for l in f.loops])
    return bm

near = stone_parts(stone)
# no seams in the pictures: across an edge where a surface runs on smoothly (its two faces within 30 degrees), its
# two faces must meet with the same place on the picture (or a whole 2 m picture apart: it tiles)
for name in ("Stone", "Inner", "Flag"):
    bm = near[name]
    bm.normal_update()
    uvl = bm.loops.layers.uv.get("UVMap")
    seams = []
    for e in bm.edges:
        if len(e.link_faces) != 2:
            continue
        f, g = e.link_faces
        if f.normal.dot(g.normal) < math.cos(math.radians(30.0)) or min(v.co.z for v in e.verts) < -0.05:
            continue  # (a crease; or under the ground, never seen)
        for v in e.verts:
            a = next(l[uvl].uv for l in f.loops if l.vert == v)
            b = next(l[uvl].uv for l in g.loops if l.vert == v)
            d = [abs(a[i] - b[i]) % 2.0 for i in (0, 1)]
            if any(min(x, 2.0 - x) > 0.01 for x in d):
                seams.append(tuple(round(c, 2) for c in v.co))
                break
    print("IoV audit: picture seams in the", name, len(seams), seams[:8])
    if seams:
        problems.append("%d picture seams in the %s" % (len(seams), name))
print("IoV audit problems:", len(problems))
near["Timber"] = timber_uv(timber)
near["Roof"] = roof_uv(roof)
drop(stone); drop(timber); drop(roof)

# ================= what you walk on and bump into (Col: closed solids, never drawn) =================
tower, pillar = stone_core()
boolean(tower, [pillar], "UNION")
boolean(tower, door_cutters(), "DIFFERENCE")
col = [to_bm(tower), box((0.0, -(PLINTH_R + STEP_OUT[1] / 2 - 0.125), (STEP_OUT[2] - 0.60) / 2), (STEP_OUT[0], STEP_OUT[1] + 0.25, STEP_OUT[2] + 0.60))]
drop(tower)
a_s, a_e = START - 0.5 * SA - 0.06, END - 0.5 * SA
ramp = sector_solid(PILLAR_R - 0.03, R_IN + 0.03, a_s, a_e, lambda a: ramp_z(a) - 0.35, ramp_z, 160)  # (its underside too: the camera stops under it)
col.append(ramp)
col.append(sector_solid(PILLAR_R - 0.03, R_IN + 0.03, a_e - 0.01, END + 0.03, TOP - 0.35, TOP, 4))
col.append(lathe([(0.0, CEIL_Z), (CEIL_R, CEIL_Z), (CEIL_R, EAVE_Z + 0.06), (0.0, EAVE_Z + 0.06)], 16, caps=False))
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    col.append(box((POST_R * math.cos(a), POST_R * math.sin(a), (PARA_Z + CEIL_Z) / 2), (POST_W, POST_W, CEIL_Z - PARA_Z + 0.1), turn=a))
col.append(lathe([(0.0, EAVE_Z), (EAVE_R, EAVE_Z), (EAVE_R, EAVE_Z + 0.16), (0.10, APEX_Z), (0.0, APEX_Z)], 16, caps=False))

# ================= the far look (some hundreds of triangles) =================
FS = 12
far_prof = [(0.0, FOUND), (PLINTH_R, FOUND), (PLINTH_R, FLOOR), (R0, FLOOR), (R1, CORBEL_Z), (DECK_R, TOP - 0.22), (DECK_R, PARA_Z), (PARA_IN, PARA_Z), (PARA_IN, TOP), (0.0, TOP)]
far_stone = lathe(far_prof, FS, caps=False)
u = lay(far_stone)
for f in far_stone.faces:
    f.normal_update()
    for l, a in zip(f.loops, _angles(f)):
        l[u].uv = (a / math.tau * OUT_ROUND, l.vert.co.z) if abs(f.normal.z) < 0.7 else (l.vert.co.x, l.vert.co.y)
far_timber = [lathe([(0.0, CEIL_Z), (CEIL_R, CEIL_Z), (CEIL_R, EAVE_Z + 0.06), (0.0, EAVE_Z + 0.06)], FS, caps=False)]
for i in range(POSTS):
    a = math.tau * (i + 0.5) / POSTS
    far_timber.append(box((POST_R * math.cos(a), POST_R * math.sin(a), (PARA_Z - 0.1 + CEIL_Z + 0.05) / 2), (POST_W, POST_W, CEIL_Z + 0.05 - PARA_Z + 0.1), turn=a))
far_timber = merge(far_timber)
far_timber.normal_update()
u = lay(far_timber)
for f in far_timber.faces:
    for l in f.loops:
        l[u].uv = _box_uv(f.normal, l.vert.co)
far_roof = lathe([(0.0, EAVE_Z), (EAVE_R, EAVE_Z), (EAVE_R, EAVE_Z + 0.16), (0.10, APEX_Z), (0.0, APEX_Z)], FS, caps=False)
far_roof.normal_update()
u = lay(far_roof)
for f in far_roof.faces:
    for l, a in zip(f.loops, _angles(f)):
        l[u].uv = (a * 2.0, l.vert.co.z)

# ---- markers ----
brazier_mark = box((0.0, 0.0, CAP_Z + 0.01), (0.04, 0.04, 0.02))
door_mark = box((0.0, -(R0 + 0.02), FLOOR + 1.0), (0.04, 0.04, 0.04))
def mark_at(a, r, z):
    return box((r * math.cos(a), r * math.sin(a), z + 0.02), (0.04, 0.04, 0.04))
# two points on the stair (its first tread, its fourth) by which the mod finds the stair's way round
stair_a = mark_at(START + 0.5 * SA, 1.0, step_top(1))
stair_b = mark_at(START + 3.5 * SA, 1.0, step_top(4))

STONE_LOOK = ((0.52, 0.51, 0.48), 0.92, 0.0)
INNER_LOOK = ((0.47, 0.45, 0.42), 0.92, 0.0)
FLAG_LOOK = ((0.42, 0.41, 0.39), 0.92, 0.0)
ROOF_LOOK = ((0.30, 0.24, 0.18), 0.90, 0.0)
MARK = ((0.17, 0.16, 0.15), 0.70, 0.0)
parts = [("Stone", near["Stone"], STONE_LOOK), ("Inner", near["Inner"], INNER_LOOK), ("Flag", near["Flag"], FLAG_LOOK),
         ("Timber", near["Timber"], WOOD), ("Roof", near["Roof"], ROOF_LOOK), ("Col", merge(col), MARK),
         ("FarStone", far_stone, STONE_LOOK), ("FarTimber", far_timber, WOOD), ("FarRoof", far_roof, ROOF_LOOK),
         ("BrazierMark", brazier_mark, MARK), ("DoorMark", door_mark, MARK),
         ("StairMarkA", stair_a, MARK), ("StairMarkB", stair_b, MARK)]
for name, bm, look in parts:
    if not bm.loops.layers.uv.get("UVMap"):
        uvl = lay(bm)
        bm.normal_update()
        for f in bm.faces:
            for l in f.loops:
                l[uvl].uv = _box_uv(f.normal, l.vert.co)
    ob = link(name, bm, from_library("IoV_Lighthouse" + name, look))
    colours = ob.data.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for d in colours.data:
        d.color = (1.0, 1.0, 1.0, 1.0)
    print("IoV part", name, "triangles", sum(len(p.vertices) - 2 for p in ob.data.polygons))

nearN = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in scene().objects if o.type == "MESH" and not o.name.startswith("Far") and o.name != "Col" and "Mark" not in o.name)
print("IoV lighthouse near triangles:", nearN)
from _masonry import masonry
masonry(os.path.join(out, "lighthouse_tex.png"))
from _woodpics import wood, shingles
wood(os.path.join(out, "lighthouse_wood_tex.png"))
shingles(os.path.join(out, "lighthouse_shingle_tex.png"))

# ---- check pictures from all round, inside and on the deck (only faces' fronts drawn, as the game does) ----
def shots():
    sc = scene()
    hidden = [o for o in sc.objects if o.type == "MESH" and (o.name.startswith("Far") or o.name in ("Col",))]
    for o in hidden:
        o.hide_render = True
    cam_data = bpy.data.cameras.new("CheckCam")
    cam = bpy.data.objects.new("CheckCam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x = 720
    sc.render.resolution_y = 720
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.show_backface_culling = True
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    sc.display.shading.show_cavity = True
    sc.display.shading.show_shadows = False
    views = [("front", (9.0, -17.0, 5.0), (0.0, 0.0, 6.5), 30),
             ("back", (-12.0, 15.0, 9.0), (0.0, 0.0, 6.5), 30),
             ("door", (1.2, -6.5, 1.4), (0.0, 0.0, 1.4), 30),
             ("inside_up", (0.9, -0.9, FLOOR + 1.5), (0.0, 0.3, 7.0), 16),
             ("inside_door", (0.6, 1.3, FLOOR + 1.6), (0.0, -2.0, 1.3), 18),
             ("stair_mid", (-1.0, 0.6, 4.6), (0.9, -0.6, 6.0), 16),
             ("deck", (2.2, -1.2, TOP + 1.65), (-1.0, 0.8, TOP + 0.6), 18),
             ("deck_out", (-1.9, 1.6, TOP + 1.7), (3.0, -2.0, TOP + 1.0), 18),
             ("lantern_close", (5.0, -5.5, TOP + 1.5), (0.0, 0.0, TOP + 1.3), 30)]
    for name, at, target, lens in views:
        cam_data.lens = lens
        cam.location = at
        cam.rotation_euler = (Vector(target) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(out, "lighthouse_view_%s.png" % name)
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
    for o in hidden:
        o.hide_render = False

# The round surfaces shaded truly round: each corner's normal straight out from (or in to) the tower's axis, the rest
# flat. (The boolean leaves the pillar and the walls in long slivers; their averaged normals lit the pillar in vertical
# bands in the game, the check of 2026-12-19.) Done after export's own smoothing, before it writes the file.
import _iov
_smooth = _iov.smooth_shading
def _smooth_then_round(objects=None, angle=45.0):
    # every face made triangles here, as Blender draws them: Unity's own cutting of the boolean's long many-cornered
    # faces left the pillar's masonry in slanting broken strips in the game (Blender's picture of the same file was
    # whole), the checks of 2026-12-19
    for ob in scene().objects:
        if ob.type != "MESH":
            continue
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method="BEAUTY", ngon_method="BEAUTY")
        bm.to_mesh(ob.data)
        bm.free()
        ob.data.update()
    _smooth(objects, angle)
    for ob in scene().objects:
        if ob.type != "MESH" or ob.name not in ("Stone", "Inner", "FarStone"):
            continue
        me = ob.data
        normals = []
        for p in me.polygons:
            n, c = p.normal, p.center
            rc = math.hypot(c.x, c.y)
            r = (n.x * c.x + n.y * c.y) / rc if rc > 1e-4 else 0.0
            for li in p.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                rv = math.hypot(v.x, v.y)
                if abs(n.z) < 0.7 and abs(r) > 0.5 and rv > 1e-4:
                    h = math.copysign(math.sqrt(max(0.0, 1.0 - n.z * n.z)), r)
                    normals.append((v.x / rv * h, v.y / rv * h, n.z))
                else:
                    normals.append(tuple(n))
        me.normals_split_custom_set(normals)
_iov.smooth_shading = _smooth_then_round
export(out, "lighthouse", icon_from=(0.55, -0.80, 0.25), icon_roll=0.0, painted=True)
shots()
print("IoV model done:", out)
