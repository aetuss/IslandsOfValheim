# The hall chest ("Hol sandığı", concept C of 2026-12-16, vhm\concepts\chest; the user's choice for the ruins'
# guarded chest, 2026-12-17; 3.0.0's ruin-and-guards isle, Fable's plan of 2026-12-20): a chest shaped like a small Norse hall, as the old house-shaped
# caskets were. Four dark corner posts standing proud as legs; boarded walls with two iron bands; a heavy eave
# plate with the mod's sea-blue knot band painted on it; a steep roof of three rows of thick shingles (the lid);
# at each gable two crossed bargeboards rising above the ridge and ending in horse heads; an iron ring on the ridge
# to lift the roof by, a hasp and lock plate in front; moss in the shingles.
# The roof is the lid: its parts are Lid* and its hinge runs along the back eave (LidHingeMark), so the game opens it
# while the chest is in use (src/IsleChests.cs; the user's 9th principle, 2026-12-20: our chests open and close).
#   blender --background --factory-startup --python models/hallchest.py -- <out folder>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chest import *

out = begin()
oak = material("IoV_ChestOakWood", (0.50, 0.35, 0.21), 0.88)
dark = material("IoV_ChestPostWood", (0.34, 0.23, 0.15), 0.88)
shingle = material("IoV_ChestShingleWood", (0.44, 0.33, 0.22), 0.9)
iron = material("IoV_ChestIron", (0.32, 0.31, 0.30), 0.62, 0.55)
mossm = material("IoV_ChestMossWeed", (0.30, 0.38, 0.16), 1.0)

PX, PY, PT, PS = 0.475, 0.275, 0.52, 0.045      # the posts: where, how tall, half their side
WX, WY, WZ0, WZ1 = 0.45, 0.255, 0.07, 0.50      # the walls
EX, EY, EZ0, EZ1 = 0.535, 0.315, 0.50, 0.56     # the eave plate
RY, RZ, RIDGE = 0.375, 0.555, 0.85              # the roof: the eave's half width and height, the ridge
RX = 0.56

# posts and plate
posts = [block((sx * PX - PS, sy * PY - PS, 0.0), (sx * PX + PS, sy * PY + PS, PT), 0.01, 0.004, 1 + i)
         for i, (sx, sy) in enumerate([(-1, -1), (1, -1), (-1, 1), (1, 1)])]
posts.append(block((-EX, -EY, EZ0), (EX, EY, EZ1), 0.012, 0.003, 9))
link("Posts", merge(posts), dark)
walls = [block((-WX, -WY, WZ0), (WX, WY, WZ1), 0.008, 0.002, 10)]
# the gables (under the roof, at the ends)
for sx in (-1, 1):
    walls.append(hull([(sx * x, y, z) for x in (0.47, 0.50) for (y, z) in ((-0.30, EZ1), (0.30, EZ1), (0.0, RIDGE - 0.03))], 0.006, 0.0, 11))
link("Walls", merge(walls), oak)

# the roof: three rows of thick shingles a side, each row's butt standing out over the row below
def slope(side, t, lift=0.0):
    e = Vector((0, side * RY, RZ))
    r = Vector((0, 0, RIDGE))
    n = Vector((0, side * (RIDGE - RZ), RY)).normalized()
    return e + (r - e) * t + n * lift, n
rows = []
ROWS = [(0.0, 0.36), (0.31, 0.69), (0.64, 1.0)]
for side in (-1, 1):
    for k, (t0, t1) in enumerate(ROWS):
        prof = [slope(side, t0)[0], slope(side, t0, 0.05)[0], slope(side, t1, 0.014)[0], slope(side, t1)[0]]
        rows.append(hull([(x, p.y, p.z) for x in (-RX, RX) for p in prof], 0.008, 0.004, 20 + k + side))
rows.append(hull([(x, y, z) for x in (-RX - 0.02, RX + 0.02) for (y, z) in ((-0.06, RIDGE - 0.02), (0.06, RIDGE - 0.02), (-0.03, RIDGE + 0.045), (0.03, RIDGE + 0.045))], 0.01, 0.003, 30))
link("Lid", merge(rows), shingle)
link("LidHingeMark", block((-0.02, RY - 0.02, RZ - 0.02), (0.02, RY + 0.02, RZ + 0.02)), shingle)

# crossed bargeboards at each gable, ending in horse heads above the ridge
boards = []
for sx in (-1, 1):
    x = sx * (RX + 0.022)
    for side in (-1, 1):
        e, _ = slope(side, -0.05, 0.03)
        r, _ = slope(side, 1.0, 0.03)
        d = (r - e).normalized()
        tip = r + d * 0.15
        head = tip + Vector((0, -side * 0.07, -0.015))
        nose = head + Vector((0, -side * 0.03, -0.055))
        pts = [(x, e.y, e.z), (x, r.y, r.z), (x, tip.y, tip.z), (x, head.y, head.z), (x, nose.y, nose.z)]
        boards.append(ribbon(pts, 0.04, 0.085, side=(-side, 0, 0)))
link("LidBoards", merge(boards), dark)

# the iron: two bands round the walls, the hasp and lock, a ring on the ridge, corner caps on the posts' feet
irons = []
lidirons = []
for z in (0.17, 0.40):
    for sy in (-1, 1):
        irons.append(ribbon([(-WX, sy * (WY + 0.002), z), (WX, sy * (WY + 0.002), z)], 0.05, 0.012, side=(0, 0, 1), out=[(0, sy, 0)] * 2))
    for sx in (-1, 1):
        irons.append(ribbon([(sx * (WX + 0.002), -WY, z), (sx * (WX + 0.002), WY, z)], 0.05, 0.012, side=(0, 0, 1), out=[(sx, 0, 0)] * 2))
lock_z = 0.29
irons.append(disc((0.0, -WY - 0.001, lock_z), (0, -1, 0), 0.075, 0.016, 12))
e0, _ = slope(-1, 0.20, 0.05)
lidirons.append(ribbon([(0.0, e0.y, e0.z), (0.0, -RY - 0.008, RZ + 0.03), (0.0, -EY - 0.006, EZ1), (0.0, -EY - 0.006, EZ0), (0.0, -WY - 0.006, lock_z + 0.07)], 0.05, 0.016, out=[(0, -1, 0.6), (0, -1, 0), (0, -1, 0), (0, -1, 0), (0, -1, 0)]))  # (the hasp hangs from the roof)
lidirons.append(ring((0.0, 0.0, RIDGE + 0.105), (0, 1, 0), 0.06, 0.013))
for i, (sx, sy) in enumerate([(-1, -1), (1, -1), (-1, 1), (1, 1)]):
    irons.append(block((sx * PX - PS - 0.006, sy * PY - PS - 0.006, 0.0), (sx * PX + PS + 0.006, sy * PY + PS + 0.006, 0.06), 0.006))
link("Iron", merge(irons), iron)
link("LidIron", merge(lidirons), iron)

# moss in the shingles: the front's low row at the left, the back's at the right, a tuft by the ridge
m1, _ = slope(-1, 0.18, 0.035)
m2, _ = slope(1, 0.50, 0.03)
m3, _ = slope(-1, 0.86, 0.02)
link("LidMoss", merge([moss((-0.40, m1.y, m1.z - 0.012), 0.24, 0.14, 0.03, 5),
                       moss((0.32, m2.y, m2.z - 0.012), 0.26, 0.14, 0.03, 6),
                       moss((0.20, m3.y, m3.z - 0.01), 0.10, 0.08, 0.025, 7)]), mossm)
link("Moss", moss((-0.52, -0.33, -0.01), 0.14, 0.10, 0.04, 8), mossm)

# paint: the knot band on the eave plate front and back, shingle joints, wall boards, grain
marks = []
for sy in (-1, 1):
    marks += knot_band((-0.50, sy * (EY + 0.001), (EZ0 + EZ1) / 2), (0.50, sy * (EY + 0.001), (EZ0 + EZ1) / 2), (0, 0, 1), 0.055, 13, part="Post", facing=(0, sy, 0))
for side in (-1, 1):
    r = random.Random(40 + side)
    for k, (t0, t1) in enumerate(ROWS):
        x = -RX + r.uniform(0.02, 0.10)
        while x < RX - 0.04:
            a = slope(side, t0 + 0.01, 0.05)[0]
            b = slope(side, t1 - 0.01, 0.014)[0]
            marks.append(stroke([(x, a.y, a.z), (x, b.y, b.z)], 0.008, (0.20, 0.15, 0.10), part="Shingle", depth=0.03))
            x += r.uniform(0.09, 0.14)
        marks = grain(lambda u, v, side=side, t0=t0, t1=t1: (u, *slope(side, t0 + (t1 - t0) * v, 0.05 + (0.014 - 0.05) * v)[0][1:]), -RX, RX, 0.1, 0.9, 25, 50 + k + 3 * side, part="Shingle", depth=0.03) + marks
for sy in (-1, 1):
    for x in (-0.30, -0.15, 0.15, 0.30):
        marks.append(stroke([(x, sy * (WY + 0.001), WZ0 + 0.01), (x, sy * (WY + 0.001), WZ1 - 0.01)], 0.006, DARK_SEAM, part="Oak", facing=(0, sy, 0)))
    marks = grain(lambda u, v, sy=sy: (v, sy * (WY + 0.001), u), WZ0, WZ1, -WX, WX, 45, 60 + sy, part="Oak", facing=(0, sy, 0)) + marks
marks.append(patch((-0.40, m1.y, m1.z), 0.22, (0.28, 0.34, 0.16), 0.55, part="Shingle"))
marks.append(patch((0.30, m2.y, m2.z), 0.22, (0.28, 0.34, 0.16), 0.5, part="Shingle"))
marks.append(patch((0.0, 0.0, 0.0), 0.6, (0.25, 0.21, 0.15), 0.25, part="Oak"))
# the knot band also round the walls' top, under the plate (the plate's own sits in the eaves' shade, unseen)
for sy in (-1, 1):
    marks += knot_band((-WX, sy * (WY + 0.001), 0.462), (WX, sy * (WY + 0.001), 0.462), (0, 0, 1), 0.056, 12, part="Oak", facing=(0, sy, 0))
for sx in (-1, 1):
    marks += knot_band((sx * (WX + 0.001), -WY, 0.462), (sx * (WX + 0.001), WY, 0.462), (0, 0, 1), 0.056, 7, part="Oak", facing=(sx, 0, 0))
finish(out, "hallchest", marks)
# (painted by finish: _chest.py; the house's export for the rest, the looks and the fbx)
export(out, "hallchest", icon_from=(0.45, -0.75, 0.45), icon_roll=0.0, painted=True)
pictures(out, "hallchest", (0.0, 0.0, 0.48), 1.5)
