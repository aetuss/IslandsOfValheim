# Rán's Blessing: a flask full of the deep sea's water in Rán's net, stoppered with a cork and a small spiral shell.
#   blender --background --factory-startup --python models/ransblessing.py -- <out folder>
# The game draws no glass you can see through (its things are solid), so the flask shows what's in it: below its
# shoulder it is the sea's deep green-blue, a little light of its own; above, a band of pale glass to the lip
# (the user's, 2026-12-11: a pale glossy flask on the ground looked empty, the sky's shine all over it).
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *

out = begin()

water = material("IoV_RanWater", (0.11, 0.30, 0.33), 0.72, glow=(0.010, 0.045, 0.050))  # (deep sea, not mint: Fable's review)
glass = material("IoV_RanGlass", (0.46, 0.58, 0.56), 0.65)
cork = material("IoV_RanCork", (0.48, 0.34, 0.20), 0.95)
shell = material("IoV_RanShell", (0.88, 0.82, 0.70), 0.8)
rope = material("IoV_RanNet", (0.36, 0.26, 0.15), 1.0)

SIDES = 12
def by_hand(a, z):
    # a little uneven, the same wherever the flask's two parts meet (by the angle and height alone)
    return 1.0 + 0.022 * math.sin(5.0 * a + 1.3) * math.cos(37.0 * z) + 0.012 * math.sin(11.0 * a)

# the flask's outline, bottom to top (radius, height), and where the water ends: at the shoulder
LOW_BODY = [(0.0, 0.0), (0.045, 0.0), (0.066, 0.020), (0.071, 0.065), (0.062, 0.115), (0.040, 0.148),
            (0.022, 0.168), (0.021, 0.200), (0.028, 0.207), (0.020, 0.213)]
FULL = 0.132

def radius_at(z):
    for (r0, z0), (r1, z1) in zip(LOW_BODY, LOW_BODY[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0

below = [p for p in LOW_BODY if p[1] < FULL] + [(radius_at(FULL), FULL), (0.0, FULL)]
above = [(0.0, FULL), (radius_at(FULL), FULL)] + [p for p in LOW_BODY if p[1] > FULL]
link("Flask", lathe(below, SIDES, wobble=by_hand), water)
link("Glass", lathe(above, SIDES, wobble=by_hand), glass)

# the cork, a little proud of the lip
link("Cork", lathe([(0.0, 0.198), (0.018, 0.198), (0.019, 0.224), (0.015, 0.230), (0.0, 0.230)], 8), cork, smooth=False)

# the shell on the cork: a cone wound in a spiral
whorl = lambda a, z: 1.0 + 0.14 * math.sin(3 * a - 140 * z)
SHELL = [(0.0, 0.228), (0.017, 0.229), (0.014, 0.241), (0.010, 0.253), (0.006, 0.263), (0.0, 0.272)]
link("Shell", lathe(SHELL, 8, twist=160.0, wobble=whorl), shell, smooth=False)

# Rán's net: three thick rings round the belly and cords crossing in big diamonds, square in section
net = []
for z, r in ((0.022, 0.070), (0.070, 0.077), (0.118, 0.068)):
    net.append(tube([(r * math.cos(TAU * i / SIDES), r * math.sin(TAU * i / SIDES), z) for i in range(SIDES)], 0.0055, 5, closed=True))
for direction in (1, -1):
    for k in range(4):
        pts = []
        for s in range(7):
            z = 0.022 + (0.118 - 0.022) * s / 6
            a = TAU * k / 4 + direction * (z - 0.022) * 6.5
            r = radius_at(z) * 1.02 + 0.005
            pts.append((r * math.cos(a), r * math.sin(a), z))
        net.append(tube(pts, 0.0048, 5))
# and a cord tied round the neck, for carrying
net.append(tube([(0.0260 * math.cos(TAU * i / 8), 0.0260 * math.sin(TAU * i / 8), 0.184) for i in range(8)], 0.0050, 5, closed=True))
link("Net", merge(net), rope, smooth=False)

export(out, "ransblessing", icon_from=(0.40, -0.60, 0.30), icon_roll=-20.0)
pictures(out, "ransblessing", (0.0, 0.0, 0.135), 0.27)
