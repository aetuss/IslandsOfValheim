# A small rowing boat, overturned on the beach and propped up along one side on a log (3.0.0's islets: the Meadows
# fishing camp, "their boat lies overturned on the beach, their sea chest under it"; the game's wrecks are broken
# hulls, and on their backs they read as a pile of planks, the first tour's pictures). Clinker built: five strakes a
# side, each lapping the one below (a step you see along the hull), a keel, a stem and a stern post standing proud of
# the gunwale (the boat rests on their tips), a rail along each gunwale, ribs and two thwarts inside (seen under the
# raised side). An oar lies beside it.
# Made in its place: z up, metres, x along the boat, its middle at 0, the ground at z = 0; the raised side at +y.
# Parts named *_hit are drawn and are what you bump into (their own mesh); the sea chest goes under the raised side.
#   blender --background --factory-startup --python models/rowboat.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()
rnd = random.Random(907)

L, B, D = 5.0, 1.85, 0.72          # length, beam, depth at the middle
SHEER, ROCKER = 0.24, 0.10         # the gunwale's rise at the ends, the keel's
END = 0.985                        # the planking stops here (u), the posts close it
STRAKES, LAP = 5, 0.022            # strakes a side, how far each laps out over the one below
SKIN = 0.03

def hb(u):  # half the beam at the gunwale
    return B / 2 * max(1.0 - u * u, 0.0) ** 0.8

def zg(u):
    return D + SHEER * u * u

def zk(u):
    return ROCKER * u ** 4

def section(u, t, inset=0.0):
    # the hull at station u (-1..1), t from the keel (0) to the gunwale (1), on the +y side
    a = t * math.pi / 2
    y = (hb(u) - inset) * math.sin(a) ** 0.75
    z = zk(u) + (zg(u) - zk(u)) * (1.0 - math.cos(a)) ** 0.85 + inset * 0.6 * (1.0 - t)
    return max(y, 0.0), z

# the planking: rows from one gunwale over the keel to the other, each strake's lower edge stepped out (the lap)
rows = []
for k in range(STRAKES):
    t0, t1 = k / STRAKES, (k + 1) / STRAKES
    for j, t in enumerate((t0 + 0.002, (t0 + t1) / 2, t1)):
        rows.append((t, LAP * j / 2))   # (out by nothing at a strake's top edge, by LAP at its lower, the one below's top)
NS = 30
us = [-END + 2 * END * i / NS for i in range(NS + 1)]
bm = bmesh.new()

def skin(inset):
    grid = []
    for u in us:
        x = u * L / 2
        col = []
        for s in (-1, 1):
            seq = rows if s == 1 else list(reversed(rows))
            for (t, lap) in seq:
                if s == -1 and t < 0.003:
                    continue
                y, z = section(u, t, inset)
                out_by = lap * math.sin(t * math.pi / 2 + 0.3)
                col.append(bm.verts.new((x, s * (y + out_by), z - lap * 0.4 * math.cos(t * math.pi / 2))))
        grid.append(col)
    return grid

# a closed shell (the outer planking, the inner a skin's width in, and their edges joined: the gunwales and the ends;
# bmesh's solidify left it an open sheet, its faces showing from one side only, the first preview)
outer, inner_ = skin(0.0), skin(SKIN)
for a, b in zip(outer, outer[1:]):
    for i in range(len(a) - 1):
        bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
for a, b in zip(inner_, inner_[1:]):
    for i in range(len(a) - 1):
        bm.faces.new((b[i], b[i + 1], a[i + 1], a[i]))
n = len(outer[0])
for k in range(len(us) - 1):        # the two gunwales' tops
    for i in (0, n - 1):
        bm.faces.new((outer[k][i], outer[k + 1][i], inner_[k + 1][i], inner_[k][i]))
for k in (0, len(us) - 1):          # the two ends
    for i in range(n - 1):
        bm.faces.new((outer[k][i], outer[k][i + 1], inner_[k][i + 1], inner_[k][i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
hull = [bm]

# the keel, and the stem and stern posts rising from it past the gunwale
kp = [(u * L / 2, 0.0, zk(u) - 0.035) for u in us]
hull.append(tube(kp, 0.055, 4))
for s in (-1, 1):
    pts = []
    for i in range(9):
        t = i / 8
        u = s * END
        z = zk(u) - 0.02 + (zg(u) + 0.16 - zk(u)) * t
        x = s * (END * L / 2 + 0.02 + 0.16 * t * t)
        pts.append((x, 0.0, z))
    hull.append(tube(pts, 0.065, 4))
planks = from_library("IoV_RowboatPlanks_wood", ((0.46, 0.38, 0.29), 0.9, 0.0))
planks["iov_grain_dir"] = "Y"   # (the planks' grain along them, not across: _paint.py; made before the boat is turned over, x along it still)
link("Hull_hit", merge(hull), planks)

# the gunwale rails, the ribs and the thwarts
inner = []
for s in (-1, 1):
    inner.append(tube([(u * L / 2, s * (hb(u) + 0.01), zg(u) + 0.01) for u in us[1:-1]], 0.035, 4))
for u in (-0.62, -0.31, 0.0, 0.31, 0.62):
    pts = []
    for i in range(13):
        t = -1.0 + 2.0 * i / 12
        y, z = section(u, abs(t), inset=SKIN + 0.035)
        pts.append((u * L / 2, math.copysign(y, t), z))
    inner.append(tube(pts, 0.028, 4))
for u in (-0.55, 0.5):   # (clear of the chest under it: 1.65 long, its middle at x -0.1)
    y, z = section(u, 0.88, inset=SKIN + 0.07)
    inner.append(box((u * L / 2, 0.0, z), (0.24, 2 * y, 0.05)))
link("Frame", merge(inner), from_library("IoV_RowboatFrame_wood", ((0.40, 0.31, 0.22), 0.9, 0.0)))

# over it goes: upside down, resting on the posts' tips; then turned up along the -y gunwale onto a log at +y
over = Matrix.Rotation(math.pi, 4, "X")
lift = zg(1.0) + 0.16 + 0.18      # (the posts' tips at the ground... and a little sunk into the sand below)
TILT = math.radians(36.0)   # (the sea chest, 0.79 high, goes in under the raised side)
low_edge = Vector((0.0, -B / 2, lift - D))  # (where the -y gunwale's middle ends up: the hinge)
turn_up = Matrix.Translation(low_edge) @ Matrix.Rotation(TILT, 4, "X") @ Matrix.Translation(-low_edge)
place = turn_up @ Matrix.Translation((0.0, 0.0, lift)) @ over
for ob in list(bpy.data.objects):
    if ob.type == "MESH":
        ob.data.transform(place)
        ob.data.update()

# how high things are now (for the log under the raised side, and the sink so the low gunwale's ends touch sand)
vs = [v.co for ob in bpy.data.objects if ob.type == "MESH" for v in ob.data.vertices]
low = min(v.z for v in vs)
for ob in list(bpy.data.objects):
    if ob.type == "MESH":
        ob.data.transform(Matrix.Translation((0.0, 0.0, -low - 0.04)))
        ob.data.update()
vs = [v.co for ob in bpy.data.objects if ob.type == "MESH" for v in ob.data.vertices]
raised = [v for v in vs if v.y > B / 2 - 0.6]
rim_z = min(v.z for v in raised if abs(v.x) < 1.2)
rim_y = max(v.y for v in vs if abs(v.x) < 1.2)
hv = [v.co for v in bpy.data.objects["Hull_hit"].data.vertices]
for yy in (-0.6, -0.4, -0.2, 0.0, 0.2, 0.4, 0.6):
    near = [v.z for v in hv if abs(v.x + 0.3) < 0.9 and abs(v.y - yy) < 0.08 and v.z > 0.12]
    print("IoV rowboat: under at y %.1f the hull is %.2f up" % (yy, min(near) if near else -1))
print("IoV rowboat: raised gunwale at z %.2f, y %.2f; top %.2f" % (rim_z, rim_y, max(v.z for v in vs)))

# the log it is propped on, under the raised side near the stern
LOG_R = max(0.12, (rim_z + 0.03) / (2 * 0.95))
log = roll((1.55, rim_y - 0.12, -0.03), 1.0, LOG_R, sides=10, flat=0.95, taper=0.92)
link("Log_hit", log, from_library("IoV_RowboatLog_wood", ((0.42, 0.30, 0.20), 0.9, 0.0)))

# an oar beside it, on the sand, a little across
oar = []
a = math.radians(12.0)
d = Vector((math.cos(a), math.sin(a), 0.0))
o = Vector((-1.2, -B / 2 - 0.55, 0.045))
oar.append(tube([tuple(o + d * (-1.3)), tuple(o + d * 0.55)], 0.032, 6))
blade = box(tuple(o + d * 0.95), (0.85, 0.14, 0.025), turn=a)
oar.append(blade)
link("Oar", merge(oar), from_library("IoV_RowboatOar_wood", ((0.52, 0.40, 0.27), 0.88, 0.0)))

# what closes the way in under the raised side beside the chest (the chest, 1.65 long, closes its middle): a box at
# each end, under the raised gunwale, its top a little under the hull above it (measured), never drawn. Nothing
# crawls in under the boat, a greylings' size or a greydwarf squeezing past the gunwale.
hv = [v.co for v in bpy.data.objects["Hull_hit"].data.vertices]
for s in (-1, 1):
    for (x0, x1) in ((0.88, 1.6), (1.6, 2.3)):
        lo_x, hi_x = (x0, x1) if s > 0 else (-x1, -x0)
        y0, y1 = rim_y - 0.55, rim_y - 0.02
        over = [v.z for v in hv if lo_x - 0.05 < v.x < hi_x + 0.05 and y0 - 0.05 < v.y < y1 + 0.05 and v.z > 0.08]
        top = (min(over) if over else 0.3) - 0.03
        if top < 0.15:
            continue
        print("IoV rowboat: under the end x %.2f..%.2f closed to %.2f" % (lo_x, hi_x, top))
        cb = box(((lo_x + hi_x) / 2, (y0 + y1) / 2, top / 2), (hi_x - lo_x, y1 - y0, top))
        link("Col_%s%d" % ("a" if s > 0 else "b", 1 if x0 < 1.0 else 2), cb, from_library("IoV_RowboatCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))

export(out, "rowboat", icon_from=(0.5, -0.9, 0.5), icon_roll=0.0, texture=512)
for ob in bpy.data.objects:
    if ob.name.startswith("Col_"):
        ob.hide_render = True  # (never drawn in the game)
pictures(out, "rowboat", (0.0, 0.0, 0.5), 6.0)
