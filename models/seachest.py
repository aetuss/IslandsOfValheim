# The sea chest ("Deniz sandığı", concept A of 2026-12-16; the user's choice for the hidden treasure, 2026-12-17: among
# rocks, coins round it; the eagle's nest, under the fishing camp's boat): a Viking sailor's chest, wider at the foot than at the top so it
# stands on a rolling deck, on two oak runners; a low crowned lid; two heavy iron straps over it front to back with
# split ends, a round lock plate and hasp; thick rope loops at both ends to carry it ashore; the mod's sea-blue knot
# band painted across the front; moss on the lid's back corner and at the foot.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _chest import *

out = begin()
oak = material("IoV_ChestOakWood", (0.50, 0.35, 0.21), 0.88)
dark = material("IoV_ChestRunnerWood", (0.36, 0.25, 0.16), 0.88)
iron = material("IoV_ChestIron", (0.32, 0.31, 0.30), 0.62, 0.55)
rope = material("IoV_ChestRope", (0.56, 0.48, 0.34), 1.0)
mossm = material("IoV_ChestMossWeed", (0.34, 0.42, 0.18), 1.0)

Z0, ZT = 0.06, 0.56            # the body's foot and top
BX0, BY0 = 0.56, 0.31          # half its width and depth at the foot
BX1, BY1 = 0.50, 0.26          # and at the top

def front_y(z):
    return -(BY0 + (BY1 - BY0) * (z - Z0) / (ZT - Z0))
def end_x(z):
    return BX0 + (BX1 - BX0) * (z - Z0) / (ZT - Z0)
FN = Vector((0.0, -(ZT - Z0), BY0 - BY1)).normalized()   # the front's outward way (it leans in)

# runners and body
link("Runners", merge([block((-0.47, -0.34, 0.0), (-0.37, 0.34, Z0 + 0.005), 0.012, 0.004, 1),
                       block((0.37, -0.34, 0.0), (0.47, 0.34, Z0 + 0.005), 0.012, 0.004, 2)]), dark)
body = hull([(sx * BX0, sy * BY0, Z0) for sx in (-1, 1) for sy in (-1, 1)] + [(sx * BX1, sy * BY1, ZT) for sx in (-1, 1) for sy in (-1, 1)], 0.016, 0.004, 3)
# the lid: overhanging, its top a little crowned
LZ0, LZ1, LZC = ZT, 0.625, 0.665
lid = hull([(sx * 0.535, sy * 0.295, LZ0) for sx in (-1, 1) for sy in (-1, 1)] +
           [(sx * 0.53, sy * 0.29, LZ1) for sx in (-1, 1) for sy in (-1, 1)] +
           [(sx * 0.52, sy * 0.13, LZC) for sx in (-1, 1) for sy in (-1, 1)], 0.016, 0.004, 4)
# (the lid its own part, Lid*, on a hinge along its back edge, LidHingeMark: src/IsleChests.cs opens it while the chest
# is in use, the user's 9th principle of 2026-12-20; the iron on it and its moss go with it)
link("Body", body, oak)
link("Lid", lid, oak)
link("LidHingeMark", block((-0.02, 0.29 - 0.02, LZ0 - 0.02), (0.02, 0.29 + 0.02, LZ0 + 0.02)), oak)

# the iron: two straps over the lid and down front and back, ends split wide; corner irons at the foot; the lock
T, W = 0.014, 0.075
straps = []
lidiron = []
for x in (-0.31, 0.31):
    fz = [Z0 + 0.02, 0.20, 0.38, ZT - 0.005]
    straps.append(ribbon([(x, front_y(z) - 0.002, z) for z in fz], W, T, out=[FN] * len(fz)))
    straps.append(ribbon([(x, -front_y(z) + 0.002, z) for z in reversed(fz)], W, T, out=[Vector((0, -FN.y, FN.z))] * len(fz)))
    lidpath = [(x, -0.297, LZ0 + 0.004), (x, -0.297, LZ1), (x, -0.13, LZC + 0.002), (x, 0.13, LZC + 0.002), (x, 0.297, LZ1), (x, 0.297, LZ0 + 0.004)]
    lidiron.append(ribbon(lidpath, W, T))
    # the split foot of each strap (a wide plate)
    straps.append(ribbon([(x, front_y(z) - 0.002, z) for z in (Z0 + 0.005, Z0 + 0.07)], W * 1.7, T, out=[FN] * 2))
    straps.append(ribbon([(x, -front_y(z) + 0.002, z) for z in (Z0 + 0.07, Z0 + 0.005)], W * 1.7, T, out=[Vector((0, -FN.y, FN.z))] * 2))
lock_z = 0.30
straps.append(disc((0.0, front_y(lock_z) - 0.001, lock_z), FN, 0.085, 0.018, 12))
lidiron.append(ribbon([(0.0, -0.298, LZ1 - 0.005), (0.0, -0.300, LZ0), (0.0, front_y(lock_z + 0.06) - 0.004, lock_z + 0.06)], 0.05, 0.016, out=[(0, -1, 0), (0, -1, 0), FN]))  # (the hasp hangs from the lid)
straps.append(ring((0.0, front_y(lock_z) - 0.03, lock_z - 0.035), (0, -0.3, 1), 0.035, 0.009))
# cleats and rope loops at the ends
loops = []
for sx in (-1, 1):
    for sy in (-1, 1):
        zc = 0.44
        straps.append(block((sx * end_x(zc) - 0.01 * sx, sy * 0.15 - 0.035, zc - 0.035), (sx * end_x(zc) + 0.035 * sx, sy * 0.15 + 0.035, zc + 0.035), 0.006))
    pts = []
    for i in range(13):
        t = math.pi * i / 12
        z = 0.44 - 0.15 * math.sin(t)
        pts.append((sx * (end_x(z) + 0.04 + 0.025 * math.sin(t)), -0.15 * math.cos(t), z))
    loops.append(tube(pts, 0.024, 6))
link("Iron", merge(straps), iron)
link("LidIron", merge(lidiron), iron)
link("Rope", merge(loops), rope)

# moss: on the lid's back corner, and at the foot of the front left
link("LidMoss", merge([moss((-0.40, 0.19, LZC - 0.022), 0.22, 0.15, 0.028, 5),
                       moss((-0.48, 0.09, LZC - 0.028), 0.10, 0.12, 0.022, 6)]), mossm)
link("Moss", moss((-0.53, -0.31, -0.01), 0.15, 0.10, 0.04, 7), mossm)

# paint: plank seams on the body, the knot band across the front between the straps, end planks
marks = []
for z in (0.20, 0.38):
    marks.append(stroke([(-0.56, front_y(z) - 0.001, z), (0.56, front_y(z) - 0.001, z)], 0.006, DARK_SEAM, part="Oak"))
    marks.append(stroke([(-0.56, -front_y(z) + 0.001, z), (0.56, -front_y(z) + 0.001, z)], 0.006, DARK_SEAM, part="Oak"))
    for sx in (-1, 1):
        marks.append(stroke([(sx * end_x(z), -0.3, z), (sx * end_x(z), 0.3, z)], 0.006, DARK_SEAM, part="Oak"))
zb = 0.465
for x0, x1 in ((-0.50, -0.36), (-0.26, -0.05), (0.05, 0.26), (0.36, 0.50)):
    marks += knot_band((x0, front_y(zb) - 0.001, zb), (x1, front_y(zb) - 0.001, zb), (0, 0, 1), 0.085, max(1, round((x1 - x0) / 0.07)), part="Oak", facing=(0, -1, 0))
def lid_z(y):
    a = abs(y)
    return LZC if a < 0.13 else LZC + (LZ1 - LZC) * (a - 0.13) / (0.29 - 0.13)
marks = grain(lambda u, v: (u, front_y(v) - 0.001, v), -0.55, 0.55, Z0 + 0.01, ZT - 0.01, 60, 11, facing=(0, -1, 0)) + marks
marks = grain(lambda u, v: (u, -front_y(v) + 0.001, v), -0.55, 0.55, Z0 + 0.01, ZT - 0.01, 60, 12, facing=(0, 1, 0)) + marks
marks = grain(lambda u, v: (u, v, lid_z(v) + 0.001), -0.52, 0.52, -0.28, 0.28, 60, 13, facing=(0, 0, 1)) + marks
for sx in (-1, 1):
    marks = grain(lambda u, v, sx=sx: (sx * end_x(v) + sx * 0.001, u, v), -0.3, 0.3, Z0 + 0.01, ZT - 0.01, 30, 14 + sx, facing=(sx, 0, 0)) + marks
marks.append(patch((-0.40, 0.20, LZC), 0.26, (0.30, 0.36, 0.17), 0.55, part="Oak"))
marks.append(patch((-0.50, -0.30, 0.06), 0.20, (0.30, 0.34, 0.17), 0.5, part="Oak"))
marks.append(patch((0.0, 0.0, 0.0), 0.7, (0.25, 0.21, 0.15), 0.25, part="Oak", facing=(0, -1, -0.2)))
finish(out, "seachest", marks)
# (painted by finish: _chest.py; the house's export for the rest, the looks and the fbx)
export(out, "seachest", icon_from=(0.45, -0.75, 0.4), icon_roll=0.0, painted=True)
pictures(out, "seachest", (0.0, 0.0, 0.36), 1.4)
