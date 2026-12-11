# The Storm Glass: the weather-glass old sailors read the weather by (and with it you calm the restless sea): a
# stoppered glass bulb, teardrop-shaped, of murky blue-grey water, a cloud of pale crystals grown in its bottom,
# sitting in a bronze cradle (a foot, three straps up round its belly to a ring) and tied at its neck with cord.
# (Fable's review, 2026-12-12: the first, a glass tube in a four-post wooden frame with white diamonds on it, read
# as a lantern or an hourglass.)
#   blender --background --factory-startup --python models/stormglass.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(2203)

SIDES = 12
FOOT = 0.022
# the bulb: round below, drawn up into a neck (radius, height)
BULB = [(0.0, FOOT), (0.030, FOOT + 0.002), (0.046, FOOT + 0.020), (0.052, FOOT + 0.050), (0.048, FOOT + 0.080),
        (0.036, FOOT + 0.108), (0.020, FOOT + 0.132), (0.013, FOOT + 0.150), (0.013, FOOT + 0.166)]
LEVEL = FOOT + 0.096  # the water's top, inside: above it the glass shows pale

def r_at(z):
    for (r0, z0), (r1, z1) in zip(BULB, BULB[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0

def by_hand(a, z):
    return 1.0 + 0.018 * math.sin(4 * a + 1.1) * math.cos(30 * z)

# (the game draws no glass to see through: below the water's level the bulb shows the water, above it the glass)
below = [p for p in BULB if p[1] < LEVEL] + [(r_at(LEVEL), LEVEL), (0.0, LEVEL)]
above = [(0.0, LEVEL), (r_at(LEVEL), LEVEL)] + [p for p in BULB if p[1] > LEVEL] + [(0.0, BULB[-1][1])]
link("Water", lathe(below, SIDES, wobble=by_hand), material("IoV_StormGlassWater", (0.26, 0.34, 0.40), 0.55, glow=(0.10, 0.14, 0.17)))
link("Glass", lathe(above, SIDES, wobble=by_hand), material("IoV_StormGlassGlass", (0.50, 0.58, 0.60), 0.70, glow=(0.05, 0.07, 0.08)))

# the stopper: a cork, waxed over, and cord tied round the neck
top = BULB[-1][1]
link("Cork", lathe([(0.0, top - 0.010), (0.014, top - 0.010), (0.016, top + 0.010), (0.012, top + 0.016), (0.0, top + 0.017)], 8), from_library("IoV_StormCork", WOOD))
cord = [(0.0150 * math.cos(math.tau * i / 10), 0.0150 * math.sin(math.tau * i / 10), top - 0.004) for i in range(10)]
link("Cord", merge([tube(cord, 0.0036, 5, closed=True), tube([(0.0, -0.016, top - 0.004), (0.004, -0.022, top - 0.020), (0.002, -0.025, top - 0.036)], 0.0032, 5)]),
     from_library("IoV_StormCordRope", ROPE))

# the bronze cradle: a round foot, a ring round the belly and three straps between them, hugging the glass
foot = lathe([(0.0, 0.0), (0.040, 0.0), (0.044, 0.006), (0.040, 0.014), (0.032, FOOT), (0.0, FOOT)], SIDES)
ring_z = FOOT + 0.060
ring = [(r_at(ring_z) * 1.04 * math.cos(math.tau * i / SIDES), r_at(ring_z) * 1.04 * math.sin(math.tau * i / SIDES), ring_z) for i in range(SIDES)]
parts = [foot, tube(ring, 0.0042, 5, closed=True)]
for k in range(3):
    a = math.tau * k / 3 + 0.3
    pts = [((r_at(z) * by_hand(a, z) + 0.003) * math.cos(a), (r_at(z) * by_hand(a, z) + 0.003) * math.sin(a), z) for z in (FOOT - 0.002, FOOT + 0.010, FOOT + 0.025, FOOT + 0.042, ring_z)]
    parts.append(tube(pts, 0.0040, 5))
link("Bronze", merge(parts), from_library("IoV_StormBronze", BRONZE))

# painted: the crystals' cloud grown up from the bottom of the water, pale and a little alight (feathered, as a
# storm glass's are before a storm), the glass's lighter shine high on it, the bronze's green in its hollows
marks = []
for k in range(14):
    a = rnd.uniform(0, math.tau)
    z0 = FOOT + rnd.uniform(0.006, 0.020)
    h = rnd.uniform(0.020, 0.048)
    lean = rnd.uniform(-0.25, 0.25)
    pts = []
    for s in range(4):
        z = z0 + h * s / 3
        aa = a + lean * s / 3
        r = r_at(z) * by_hand(aa, z)
        pts.append((r * math.cos(aa), r * math.sin(aa), z))
    marks.append(stroke(pts, 0.0034, (0.78, 0.82, 0.84), glow=(0.22, 0.28, 0.32), part="Water", depth=0.01))
    for s in (1, 2):
        z = z0 + h * s / 3
        for side in (-1, 1):
            aa = a + lean * s / 3 + side * 0.16
            r = r_at(z + 0.008) * by_hand(aa, z + 0.008)
            marks.append(stroke([pts[s], (r * math.cos(aa), r * math.sin(aa), z + 0.008)], 0.0024, (0.74, 0.78, 0.80), glow=(0.16, 0.20, 0.24), part="Water", depth=0.01))
marks.append(band((0, 0, 1), FOOT, FOOT + 0.016, (0.66, 0.72, 0.74), 0.6, part="Water", glow=(0.14, 0.18, 0.21)))
marks.append(patch((0.03, -0.03, LEVEL + 0.03), 0.02, (0.72, 0.78, 0.80), 0.55, part="Glass"))
marks.append(dots((0.0, 0.0, FOOT), 0.08, 14, 0.0035, (0.30, 0.42, 0.30), part="Bronze"))

export(out, "stormglass", icon_from=(0.35, -0.65, 0.30), icon_roll=-14.0, size=0.30, marks=marks, texture=256)  # (beside the game's mead: Fable's scale chart)
pictures(out, "stormglass", (0.0, 0.0, 0.09), 0.20)
