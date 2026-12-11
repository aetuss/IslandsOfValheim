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
link("Amber", fish, material("IoV_LureAmber", (0.74, 0.42, 0.12), 0.30, glow=(0.16, 0.07, 0.01)), smooth=False)

# its carving: a darker back along its top, and the gill cut behind the head
def radius(x):
    for (r0, z0), (r1, z1) in zip(PROFILE, PROFILE[1:]):
        if z0 <= x <= z1:
            return r0 + (r1 - r0) * (x - z0) / (z1 - z0)
    return 0.0
back = [(x, 0.0, 0.016 + radius(x) * 0.62 + 0.0004) for x in (-0.052, -0.036, -0.018, 0.000, 0.018, 0.034, 0.046)]
carving = [tube(back, 0.0042, 4)]
gill = [(-0.030 + 0.004 * math.sin(a), radius(-0.030) * math.sin(a) * 1.01, 0.016 + radius(-0.030) * 0.62 * math.cos(a) * 1.01) for a in (-1.3, -0.6, 0.0, 0.6, 1.3)]
carving.append(tube(gill, 0.0016, 4))
link("Scales", merge(carving), material("IoV_LureAmberDeep", (0.46, 0.22, 0.06), 0.4), smooth=False)
# the eye, inlaid jet
link("Eye", box((-0.044, -0.006, 0.0285), (0.008, 0.008, 0.003)), material("IoV_LureEyeJet", (0.06, 0.05, 0.05), 0.3), smooth=False)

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
link("Hook", tube(hook, 0.0022, 5), material("IoV_LureHookBone", (0.80, 0.74, 0.60), 0.7), smooth=False)

# the bronze ring at its nose
ring = [(-0.064 + 0.006 * math.cos(math.tau * i / 8), 0.0, 0.016 + 0.006 * math.sin(math.tau * i / 8)) for i in range(8)]
link("Ring", tube(ring, 0.0016, 4, closed=True), material("IoV_LureBronze", (0.66, 0.46, 0.24), 0.5, 0.75), smooth=False)

export(out, "ancientlure", icon_from=(0.25, -0.40, 0.85), icon_roll=-25.0, length=0.17)
pictures(out, "ancientlure", (0.0, 0.0, 0.016), 0.16)
