# Sleipnir's Shoe: a great horseshoe hammered from dark iron for the Allfather's eight-legged horse, thick at the
# toe and tapering to its heels, a groove (the fuller) round its face with eight square nail holes in it, one for
# each leg, a band of runes struck across its toe, its edges worn bright; a leather thong through its heels to
# wear it by. Lying flat. (Fable's review, 2026-12-12: the first was a flat grey C with yellow squares, nothing
# forged or mythic about it.)
#   blender --background --factory-startup --python models/sleipnirshoe.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

RC = 0.052            # its bend's radius, to the middle of the bar
OPEN = 1.00           # half the opening at the heels, radians from straight back

def at(a, r, z=0.0):
    # a measured from the toe (+y), going round; the heels open towards -y
    # (drawn out a little towards the heels: a shoe's branches run nearly straight back)
    return Vector((r * math.sin(a) * (1.0 - 0.10 * max(0.0, -math.cos(a))), r * math.cos(a) * (1.0 + 0.22 * max(0.0, -math.cos(a))), z))

def width(a):
    # broad at the toe, narrower at the heels
    return 0.024 - 0.008 * (abs(a) / (math.pi - OPEN)) ** 1.5

def thick(a):
    return 0.012 - 0.003 * (abs(a) / (math.pi - OPEN))

steps = 22
a0, a1 = -(math.pi - OPEN), (math.pi - OPEN)
bm = bmesh.new()
rings = []
for s in range(steps + 1):
    a = a0 + (a1 - a0) * s / steps
    w, t = width(a), thick(a)
    hammered = 1.0 + 0.04 * math.sin(9 * a + 0.7)  # (struck by hand: not quite even)
    # its section: flat below, the face a little domed, its edges eased
    rings.append([bm.verts.new(at(a, RC - w / 2, 0.0)), bm.verts.new(at(a, RC + w / 2, 0.0)),
                  bm.verts.new(at(a, RC + w / 2 - 0.0012, t * 0.80 * hammered)), bm.verts.new(at(a, RC + w * 0.15, t * hammered)),
                  bm.verts.new(at(a, RC - w * 0.15, t * hammered)), bm.verts.new(at(a, RC - w / 2 + 0.0012, t * 0.80 * hammered))])
for p, q in zip(rings, rings[1:]):
    for i in range(6):
        j = (i + 1) % 6
        bm.faces.new((p[i], p[j], q[j], q[i]))
bm.faces.new(list(reversed(rings[0])))
bm.faces.new(rings[-1])
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
# the heels turned down into calkins, and a toe clip standing up at the front
calkins = []  # (none: as boxes they stuck out sideways)
clip = bmesh.new()
cb = [clip.verts.new(tuple(at(a, RC + 0.010, 0.010))) for a in (-0.22, 0.0, 0.22)]
ct = [clip.verts.new(tuple(at(a * 0.6, RC + 0.011, 0.024))) for a in (-0.22, 0.0, 0.22)]
cbi = [clip.verts.new(tuple(at(a, RC + 0.004, 0.010))) for a in (-0.22, 0.0, 0.22)]
cti = [clip.verts.new(tuple(at(a * 0.6, RC + 0.006, 0.024))) for a in (-0.22, 0.0, 0.22)]
for i in range(2):
    clip.faces.new((cb[i], cb[i + 1], ct[i + 1], ct[i]))
    clip.faces.new((cbi[i + 1], cbi[i], cti[i], cti[i + 1]))
for a, b in ((cb, cbi), (ct, cti)):
    for i in range(2):
        clip.faces.new((a[i + 1], a[i], b[i], b[i + 1]))
clip.faces.new((cb[0], ct[0], cti[0], cbi[0]))
clip.faces.new((cbi[2], cti[2], ct[2], cb[2]))
bmesh.ops.recalc_face_normals(clip, faces=clip.faces)
link("Iron", merge([bm, clip] + calkins), from_library("IoV_ShoeIron", IRON))

# the thong: a leather loop through a hole in one heel, hanging out behind it, to wear it by (across the opening
# it closed the shoe into a ring)
h = at(a0 + 0.12, RC, 0.006)
thong = [(h.x + 0.014 * math.sin(math.tau * k / 10) - 0.002, h.y - 0.016 + 0.018 * math.cos(math.tau * k / 10) - 0.002, 0.004 + 0.003 * math.sin(math.tau * k / 10)) for k in range(10)]
link("Thong", tube(thong, 0.0040, 5, closed=True), from_library("IoV_ShoeThongLeather", DARK_LEATHER))
# painted: the fuller round its face, eight square nail holes in it (four a side), the runes struck across the toe
# and lit a little (Sleipnir's), the iron's edges worn bright and rust in its groove
def face(a, off=0.0):
    return tuple(at(a, RC + off, thick(a)))
marks = [stroke([face(a0 + 0.30 + (a1 - a0 - 0.60) * k / 30, 0.003) for k in range(31)], 0.0035, (0.14, 0.13, 0.12), part="Iron", facing=(0, 0, 1))]
for side in (-1, 1):
    for k in range(4):
        a = side * (0.70 + k * 0.50)
        marks.append(dots(face(a, 0.003), 0.003, 1, 0.0034, (0.05, 0.05, 0.05), part="Iron", facing=(0, 0, 1)))
RUNES = [[(-1, -1), (-1, 1)], [(-1, 1), (-0.4, 0.2)], [(0.0, -1), (0.0, 1)], [(0.0, 0.3), (0.6, 1)], [(0.0, -0.2), (0.6, 0.4)], [(0.9, -1), (0.9, 1)], [(0.9, 0.0), (1.4, 0.8)]]
for k, a in enumerate((-0.40, -0.13, 0.13, 0.40)):
    o = at(a, RC - 0.004, thick(a))
    tang = Vector((math.cos(a), -math.sin(a), 0.0))
    radial = Vector((math.sin(a), math.cos(a), 0.0))
    for st in RUNES[k:k + 3]:
        marks.append(stroke([tuple(o + tang * x * 0.0035 + radial * y * 0.0042) for (x, y) in st], 0.0018, (0.74, 0.62, 0.36), glow=(0.16, 0.12, 0.04), part="Iron", facing=(0, 0, 1), depth=0.004))
marks.append(dots((0.0, -0.03, 0.006), 0.07, 10, 0.0030, (0.28, 0.17, 0.10), part="Iron"))

export(out, "sleipnirshoe", icon_from=(0.25, -0.55, 0.80), icon_roll=-18.0, length=0.22, marks=marks, texture=256)  # (beside the game's things: Fable's scale chart)
pictures(out, "sleipnirshoe", (0.0, 0.0, 0.006), 0.13)
