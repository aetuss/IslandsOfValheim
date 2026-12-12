# Storm Mead ("brewed for night watches in foul weather"): a squat stoneware jug, its lower half bare clay, its upper
# half glazed the dark blue-grey of a storm sky, the glaze running down in drips; an ear of a handle; a stopper sealed
# with dark wax and tied with twine; a lightning rune scratched through the glaze, a little alight.
#   blender --background --factory-startup --python models/stormmead.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

SIDES = 14
PROFILE = [(0.0, 0.0), (0.060, 0.0), (0.078, 0.014), (0.090, 0.050), (0.092, 0.090), (0.084, 0.130), (0.064, 0.160),
           (0.040, 0.178), (0.030, 0.190), (0.031, 0.218), (0.037, 0.226), (0.0, 0.226)]

def r_at(z):
    for (r0, z0), (r1, z1) in zip(PROFILE, PROFILE[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0

def by_hand(a, z):
    return 1.0 + 0.020 * math.sin(3 * a + 1.0) * math.cos(25 * z) + 0.010 * math.sin(7 * a)

link("Clay", lathe(PROFILE, SIDES, wobble=by_hand), material("IoV_MeadClay", (0.55, 0.42, 0.30), 0.85), smooth=False)

# the glaze: a skin over the upper half, its lower edge running down in drips
def drip(a):
    return 0.088 - 0.016 * max(0.0, math.sin(5 * a + 0.4)) ** 3 - 0.008 * max(0.0, math.sin(9 * a + 2.0)) ** 4
bm = bmesh.new()
heights = [0.0, 0.25, 0.5, 0.75, 1.0]
top_z = 0.230
rings = []
for h in heights:
    ring = []
    for i in range(SIDES * 2):
        a = math.tau * i / (SIDES * 2)
        z = drip(a) + (top_z - drip(a)) * h
        r = (r_at(min(z, 0.2259)) * 1.035 + 0.004) if z < 0.2259 else 0.034  # (well over the clay's unevenness: nearer, the clay came through in spots)
        ring.append(bm.verts.new((r * math.cos(a), r * math.sin(a), z)))
    rings.append(ring)
for r0, r1 in zip(rings, rings[1:]):
    n = len(r0)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
for f in bm.faces:
    c = f.calc_center_median()
    if f.normal.dot(Vector((c.x, c.y, 0))) < 0:
        f.normal_flip()
link("Glaze", bm, material("IoV_MeadGlaze", (0.30, 0.36, 0.44), 0.55), smooth=False)

# the handle: a thick ear from the shoulder to the belly
pts = [(0.070, 0.0, 0.150), (0.112, 0.0, 0.150), (0.128, 0.0, 0.118), (0.120, 0.0, 0.080), (0.090, 0.0, 0.060)]
link("Handle", tube(pts, 0.011, 6), material("IoV_MeadGlazeHandle", (0.30, 0.36, 0.44), 0.55), smooth=False)

# the stopper, wax over it, twine round the neck
link("Wax", lathe([(0.0, 0.212), (0.036, 0.212), (0.040, 0.228), (0.034, 0.242), (0.0, 0.246)], 10,
                  wobble=lambda a, z: 1.0 + 0.10 * math.sin(4 * a + 1.3) * max(0.0, 0.232 - z) * 40), material("IoV_MeadWax", (0.30, 0.10, 0.08), 0.55), smooth=False)
twine = [(0.0345 * math.cos(math.tau * i / 10), 0.0345 * math.sin(math.tau * i / 10), 0.200) for i in range(10)]
link("Twine", merge([tube(twine, 0.0045, 5, closed=True), tube([(0.0, -0.036, 0.200), (0.005, -0.043, 0.182), (0.003, -0.047, 0.160)], 0.0040, 5)]),
     material("IoV_MeadTwine", (0.58, 0.50, 0.36), 1.0), smooth=False)

# the lightning rune on its front, scratched through the glaze, a little alight: painted (Fable's review: the tube
# stuck on looked neon), and the glaze's runs a little paler at their ends
bolt = [(-0.016, 0.156), (0.008, 0.130), (-0.006, 0.124), (0.016, 0.094)]
pts = [(x, -(r_at(z) * 1.035 + 0.004), z) for x, z in bolt]
marks = [stroke(pts, 0.0085, (0.74, 0.66, 0.46), glow=(0.22, 0.18, 0.07), part="Glaze", facing=(0, -1, 0))]  # (less neon: Fable's second review)
for k in range(5):
    a = math.tau * k / 5 + 0.4
    z = drip(a)
    marks.append(patch(((r_at(z) * 1.035 + 0.004) * math.cos(a), (r_at(z) * 1.035 + 0.004) * math.sin(a), z + 0.004), 0.014, (0.34, 0.40, 0.48), 0.5, part="Glaze"))

export(out, "stormmead", icon_from=(0.30, -0.65, 0.35), icon_roll=-16.0, marks=marks)
pictures(out, "stormmead", (0.0, 0.0, 0.12), 0.26)