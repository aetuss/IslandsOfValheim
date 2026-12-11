# The Ancient Lure ("a carved lure of the old sea people"): a small fish carved in amber, warm light in it, its
# back darker and its gill cut, a dark inlaid eye, a fin of bone along its back, a bone hook at its tail and a bronze ring at
# its nose for the line. Lying on its side.
#   blender --background --factory-startup --python models/ancientlure.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

# the fish: turned round its length (x), pressed a little flat, lying on its side
PROFILE = [(0.0, -0.062), (0.012, -0.058), (0.022, -0.046), (0.027, -0.028), (0.026, -0.010), (0.021, 0.010),
           (0.014, 0.028), (0.008, 0.042), (0.005, 0.052), (0.0, 0.056)]  # (thickest behind the head, tapering to the tail: a fish, not a sausage)
fish = lathe(PROFILE, 10)
for v in fish.verts:
    v.co = Vector((v.co.z, v.co.x, v.co.y * 0.62 + 0.016))
link("Amber", fish, material("IoV_LureAmber", (0.62, 0.40, 0.16), 0.30, glow=(0.06, 0.03, 0.005)), smooth=False)  # (old honey amber, not cone orange: Fable's review)

# its carving: a darker back along its top, and the gill cut behind the head
def radius(x):
    for (r0, z0), (r1, z1) in zip(PROFILE, PROFILE[1:]):
        if z0 <= x <= z1:
            return r0 + (r1 - r0) * (x - z0) / (z1 - z0)
    return 0.0
# carved into it, painted: a darker back, the gill, the scales cut as a net of small diamonds, the eye inlaid jet
# (Fable's review: as a cuddly goldfish of tubes and a box eye it wasn't carved)
def top(x):
    return 0.016 + radius(x) * 0.62
marks = [stroke([(x, 0.0, top(x)) for x in (-0.054, -0.036, -0.018, 0.000, 0.018, 0.034, 0.048)], 0.010, (0.36, 0.20, 0.07), part="Amber"),
         stroke([(-0.030, -radius(-0.030) * math.sin(a), 0.016 + radius(-0.030) * 0.62 * math.cos(a)) for a in (-1.4, -0.7, 0.0, 0.7, 1.4)], 0.0035, (0.30, 0.16, 0.05), part="Amber"),
         dots((-0.044, 0.0, 0.0285), 0.004, 1, 0.0042, (0.06, 0.05, 0.05), part="Amber", facing=(0, 0, 1))]
for k in range(-3, 5):
    x0 = -0.020 + 0.009 * k
    marks.append(stroke([(x0, -0.03, top(x0)), (x0 + 0.012, 0.03, top(x0 + 0.012))], 0.0022, (0.44, 0.26, 0.09), part="Amber", facing=(0, 0, 1)))
    marks.append(stroke([(x0, 0.03, top(x0)), (x0 + 0.012, -0.03, top(x0 + 0.012))], 0.0022, (0.44, 0.26, 0.09), part="Amber", facing=(0, 0, 1)))
# a fin of bone along its back, and the tail
fins = bmesh.new()
for pts in (((-0.012, 0.022), (0.020, 0.020), (0.010, 0.034)), ((0.046, 0.0), (0.072, 0.020), (0.066, 0.0), (0.072, -0.020))):
    top = [fins.verts.new((x, y, 0.016 + 0.002)) for x, y in pts]
    bot = [fins.verts.new((x, y, 0.016 - 0.002)) for x, y in pts]
    fins.faces.new(top)
    fins.faces.new(list(reversed(bot)))
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        fins.faces.new((top[i], bot[i], bot[j], top[j]))
bmesh.ops.triangulate(fins, faces=fins.faces[:])
bmesh.ops.recalc_face_normals(fins, faces=fins.faces)
link("Bone", fins, material("IoV_LureBone", (0.86, 0.80, 0.66), 0.7), smooth=False)

# the bone hook below its tail, curling back
hook = [(0.050, 0.0, 0.012), (0.070, 0.0, 0.004), (0.084, 0.0, 0.010), (0.086, 0.0, 0.024), (0.078, 0.0, 0.030)]
link("Hook", tube(hook, 0.0040, 5), material("IoV_LureHookBone", (0.80, 0.74, 0.60), 0.7), smooth=False)

# the bronze ring at its nose
ring = [(-0.066 + 0.007 * math.cos(math.tau * i / 8), 0.0, 0.016 + 0.007 * math.sin(math.tau * i / 8)) for i in range(8)]
link("Ring", tube(ring, 0.0030, 5, closed=True), material("IoV_LureBronze", (0.66, 0.46, 0.24), 0.5, 0.75), smooth=False)

export(out, "ancientlure", icon_from=(0.25, -0.40, 0.85), icon_roll=-25.0, length=0.26, marks=marks, texture=256)
pictures(out, "ancientlure", (0.0, 0.0, 0.016), 0.16)
