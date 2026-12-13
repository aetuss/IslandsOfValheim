# The Raven's Hood (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a deep hood of black wool, a
# little pointed, framing the face down to the jaw and open at the throat; over the eyes and nose a mask of
# blackened iron whose beak juts forward and down, a raven's (Huginn's and Muninn's, Odin's ravens). Made in metres
# in the hat's space round the game's own head (_gear.head_points), as the Einherjar's helm; seated there (@fit,
# @seat); on the ground it stands as worn (@stand).
#   blender --background --factory-startup --python models/ravenhood.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body
from _gear import head_points, reach, seat_of, proof_hat
import bmesh
from mathutils import Vector

out = begin()
head, rest = head_points(Body())
everything = head + rest

RX, RY = 0.124, 0.146          # its half width and depth over the crown (the head 0.094 and 0.121; cloth hangs loose)
TOP = 0.205                    # its point, swept back
A, V = 32, 12                  # round, and up
LOW_BACK, LOW_SIDE = -0.150, -0.135   # its bottom edge at the nape and at the jaw's sides (3 cm lower: a helmet's hard rim, Fable's eighth review; it tucks under the mantle)
FACE_Z, FACE_H, FACE_A = -0.020, 0.078, math.radians(47)   # the face's opening: its middle, half its height, half its width

def bottom(a):
    back = 0.5 - 0.5 * math.cos(a)
    return LOW_SIDE + (LOW_BACK - LOW_SIDE) * back ** 1.3

def half_open(z):
    # the opening's half width at a height: an oval above its middle; below it open on to the throat
    if z <= FACE_Z:
        return FACE_A
    q = (z - FACE_Z) / FACE_H
    return FACE_A * math.sqrt(max(0.0, 1.0 - q * q))

def opening(a, z):
    return abs(math.atan2(math.sin(a), math.cos(a))) < half_open(z)

def hood(a, v, inset=0.0):
    z0 = bottom(a)
    z = z0 + (TOP - z0) * v
    # over the crown an oval closing in to a point set back (a hood's peak), softly; lower down it hangs a little out
    k = 1.0 if z <= 0.06 else max(0.0, 1.0 - ((z - 0.06) / (TOP - 0.06)) ** 1.7) ** 0.62
    k *= 1.0 + 0.10 * max(0.0, -z / 0.12)
    rx, ry = RX * k, RY * k
    p = Vector((math.sin(a) * rx, -math.cos(a) * ry + 0.055 * v ** 2.6, z))
    # its brim over the brow brought forward a little, over the mask
    f = max(0.0, math.cos(a)) ** 3
    p.y -= 0.020 * f * max(0.0, 1.0 - abs(z - 0.075) / 0.06)
    # never inside the head or the neck there (measured round them, rest), standing off them; but not flared far out
    # by the shoulders' slope behind (a ledge at the nape)
    need = reach(everything if z < -0.05 else head, z, a, band=0.014, spread=0.30, sy=RY / RX) + (0.022 if z < -0.05 else 0.020)
    flat = Vector((p.x, p.y / (RY / RX)))
    if flat.length < need:
        s = min(need / max(1e-6, flat.length), 1.0 + 0.035 / max(1e-6, flat.length))
        p = Vector((p.x * s, p.y * s, z))
    if inset:
        d = Vector((p.x, p.y / (RY / RX), 0.0)).normalized()
        p = p - Vector((d.x, d.y * (RY / RX), 0.0)) * inset
    return p
def shell(inset, flip):
    bm = bmesh.new()
    grid = [[bm.verts.new(hood(2 * math.pi * i / A, r / V, inset)) for i in range(A)] for r in range(V + 1)]
    for r in range(V):
        for i in range(A):
            j = (i + 1) % A
            a = 2 * math.pi * (i + 0.5) / A
            z = (grid[r][i].co.z + grid[r + 1][i].co.z) / 2
            if opening(a, z):
                continue
            f = (grid[r][i], grid[r][j], grid[r + 1][j], grid[r + 1][i])
            bm.faces.new(tuple(reversed(f)) if flip else f)
    tip = bm.verts.new(hood(0.0, 1.0, inset) + Vector((0, 0.010, 0.012)))
    for i in range(A):
        f = (grid[V][i], grid[V][(i + 1) % A], tip)
        bm.faces.new(tuple(reversed(f)) if flip else f)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    return bm

wool = material("IoV_RavenHoodWool", (0.18, 0.18, 0.19), 0.95)  # (black, not navy: the sky's blue added to a blue base, Fable's eighth review)
link("Wool", shell(0.0, False), wool)
link("Lining", shell(0.007, True), material("IoV_RavenHoodLiningWool", (0.13, 0.13, 0.14), 0.95))
# its edge round the face rolled thick, and along its bottom hem
# (the face's edge: up one cheek, over the brow, down the other, along the opening's own line)
def at_height(a, z):
    return hood(a, (z - bottom(a)) / (TOP - bottom(a)))
zs = [bottom(FACE_A)] + [FACE_Z + FACE_H * math.sin(math.pi / 2 * k / 6) for k in range(0, 7)]
face_edge = [at_height(-half_open(z) if z < FACE_Z + FACE_H - 1e-4 else 0.0, z) for z in zs]
face_edge += [at_height(half_open(z), z) for z in reversed(zs[:-1])]
link("Hem", merge([tube([tuple(p) for p in face_edge], 0.0085, 6),
                   tube([tuple(hood(FACE_A + (2 * math.pi - 2 * FACE_A) * k / 24, 0.0)) for k in range(25)], 0.0075, 6)]),
     material("IoV_RavenHoodHemWool", (0.16, 0.16, 0.17), 0.95))

# the mask: a plate of blackened iron over the brow, the eyes and the nose, close over the face; its beak from the
# bridge of the nose, forward and down
def face_front(x, z):
    # how far forward the face is at (x, z) (the head's points near there), as -y
    near = [p for p in head if abs(p.x - x) < 0.018 and abs(p.z - z) < 0.018]
    return min((p.y for p in near), default=-0.10)
mask = bmesh.new()
MW, MZ0, MZ1 = 0.084, -0.030, 0.064
cols, rows = 8, 5
mg = []
for r in range(rows + 1):
    z = MZ0 + (MZ1 - MZ0) * r / rows
    row = []
    for c in range(cols + 1):
        u = c / cols * 2 - 1
        w = MW * (1.0 - 0.25 * (1 - r / rows) ** 2)  # (narrower over the nose)
        x = u * w
        y = min(face_front(x, z) - 0.020, -0.090) + 0.018 * u * u
        row.append(mask.verts.new((x, y, z)))
    mg.append(row)
back = [[mask.verts.new(v.co + Vector((0, 0.008, 0))) for v in row] for row in mg]
for r in range(rows):
    for c in range(cols):
        mask.faces.new((mg[r][c], mg[r][c + 1], mg[r + 1][c + 1], mg[r + 1][c]))
        mask.faces.new((back[r][c], back[r + 1][c], back[r + 1][c + 1], back[r][c + 1]))
for r in range(rows):
    for c in (0, cols):
        mask.faces.new((mg[r][c], mg[r + 1][c], back[r + 1][c], back[r][c]))
for c in range(cols):
    for r in (0, rows):
        mask.faces.new((mg[r][c], back[r][c], back[r][c + 1], mg[r][c + 1]))
bmesh.ops.recalc_face_normals(mask, faces=mask.faces)
mgco = [[v.co.copy() for v in row] for row in mg]  # (kept: the bmesh is gone once linked)
iron = material("IoV_RavenMaskBlackened", (0.30, 0.31, 0.33), 0.75, 0.15)  # (a chrome visor at 0.42 and metallic, Fable's eighth review)  # (not 'iron': painted as metal it rusted brown all over; lighter than the hood's wool: one black on another, the mask was lost)
link("Mask", mask, iron)
# the beak: a tapered six-sided horn along a curve, from the bridge of the nose (between the eyes) to its point
base = Vector((0.0, mgco[2][cols // 2].y + 0.004, 0.012))
spine = [base + Vector((0.0, -0.110 * s, -0.050 * s ** 1.7)) for s in [k / 6 for k in range(7)]]
beak = bmesh.new()
rings = []
for k, p in enumerate(spine):
    s = k / 6
    w, h = 0.032 * (1 - s) ** 0.8 + 0.003, 0.040 * (1 - s) ** 0.9 + 0.003
    ring = []
    for j in range(6):
        ang = math.tau * j / 6 + math.pi / 6
        ring.append(beak.verts.new(p + Vector((math.cos(ang) * w, 0.0, math.sin(ang) * h + (0.010 * (1 - s) if math.sin(ang) > 0 else 0.0)))))
    rings.append(ring)
for r0, r1 in zip(rings, rings[1:]):
    for j in range(6):
        beak.faces.new((r0[j], r0[(j + 1) % 6], r1[(j + 1) % 6], r1[j]))
beak.faces.new(list(reversed(rings[0])))
beak.faces.new(rings[-1])
bmesh.ops.recalc_face_normals(beak, faces=beak.faces)
link("Beak", beak, material("IoV_RavenBeakBlackened", (0.30, 0.31, 0.33), 0.70, 0.2))

# painted: the mask's eye holes (dark, deep), its brow ridge caught light, a silver rivet at each temple; the beak's
# ridge and its edge; the hood's few folds down from its peak, its wool lighter on the top planes
marks = []
for side in (-1, 1):
    eye = Vector((side * 0.034, face_front(side * 0.034, 0.018) - 0.017, 0.018))
    marks.append(dots(tuple(eye), 0.0005, 1, 0.026, (0.05, 0.05, 0.06), part="Mask"))
    marks.append(stroke([tuple(eye + Vector((-side * 0.016, -0.002, 0.020))), tuple(eye + Vector((side * 0.020, -0.002, 0.024)))], 0.007, (0.40, 0.41, 0.43), part="Mask", depth=0.03))
    marks.append(dots(tuple(mgco[3][0 if side < 0 else cols]), 0.0005, 1, 0.010, (0.66, 0.67, 0.70), part="Mask"))
marks.append(stroke([tuple(p + Vector((0, 0, 0.034 * (1 - k / 6) ** 0.9 + 0.010 * (1 - k / 6)))) for k, p in enumerate(spine)], 0.006, (0.40, 0.41, 0.43), part="Beak", depth=0.03))
for a in (math.radians(130), math.radians(180), math.radians(230), math.radians(95), math.radians(265)):
    marks.append(stroke([tuple(hood(a, v, -0.001)) for v in (0.95, 0.75, 0.5, 0.25, 0.05)], 0.010, (0.11, 0.11, 0.12), part="HoodWool", depth=0.03))
marks.append(band((0, 0, 1), 0.10, 0.25, (0.25, 0.25, 0.26), 0.4, part="HoodWool"))

# its icon three-quarters from the front, a little above: the beak's jut and the hood's point
seat = seat_of([o for o in scene().objects if o.type == "MESH"])
export(out, "ravenhood", icon_from=(0.70, -0.70, 0.22), icon_roll=-3.0, fit=True, seat=seat, marks=marks, grain=0.45, stand=True)
proof_hat("ravenhood", [o for o in scene().objects if o.type == "MESH"], head)
pictures(out, "ravenhood", (0.0, 0.0, 0.03), 0.42)
