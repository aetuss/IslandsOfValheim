# Salted Fish: a whole fish split and dried flat for a voyage, grey-silver and crusted with salt, tied at the tail
# with twine to hang it by, lying on its side.
#   blender --background --factory-startup --python models/saltedfish.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

out = begin()
rnd = random.Random(52)

# the body: turned round its length (x), from the snout (x = -0.13) to the tail's root (x = 0.09), then pressed
# flat (dried fish are thin) and laid on its side
PROFILE = [(0.0, -0.135), (0.012, -0.128), (0.026, -0.112), (0.036, -0.085), (0.040, -0.050), (0.038, -0.010),
           (0.031, 0.030), (0.020, 0.065), (0.011, 0.088), (0.0, 0.092)]
body = lathe(PROFILE, 8)
for v in body.verts:
    x, y, z = v.co.z, v.co.x, v.co.y   # the lathe's up axis becomes the fish's length
    v.co = Vector((x, y, z * 0.30))
low = min(v.co.z for v in body.verts)
for v in body.verts:
    v.co.z -= low
link("Body", body, material("IoV_FishBody", (0.62, 0.58, 0.50), 0.75), smooth=False)
top = max(v.co.z for ob in scene().objects for v in ob.data.vertices)
mid = top / 2

def fin(points, thick):
    bm = bmesh.new()
    a = [bm.verts.new((x, y, mid + thick)) for x, y in points]
    b = [bm.verts.new((x, y, mid - thick)) for x, y in points]
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(len(points)):
        j = (i + 1) % len(points)
        bm.faces.new((a[i], b[i], b[j], a[j]))
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

fins = [
    fin([(0.080, 0.0), (0.125, 0.040), (0.112, 0.004), (0.112, -0.004), (0.125, -0.040)], 0.0015),  # the tail, forked
    fin([(-0.040, 0.034), (0.010, 0.036), (0.030, 0.052), (-0.025, 0.050)], 0.0012),                # the back fin
    fin([(-0.020, -0.034), (0.020, -0.030), (0.005, -0.046)], 0.0012),                               # the belly fin
]
link("Fins", merge(fins), material("IoV_FishFins", (0.48, 0.42, 0.34), 0.8), smooth=False)

# its eye, and the cut where it was split, darker
eye = box((-0.108, 0.012, top - 0.002), (0.007, 0.007, 0.003))
link("Eye", eye, material("IoV_FishEye", (0.08, 0.07, 0.06), 0.4), smooth=False)

# salt: white crystals scattered on its upper side
salt = []
for k in range(16):
    x = rnd.uniform(-0.09, 0.06)
    w = 0.030 * (1.0 - abs(x + 0.02) / 0.12)
    y = rnd.uniform(-w, w)
    s = rnd.uniform(0.003, 0.0055)
    salt.append(box((x, y, top - 0.0005), (s, s, s * 0.6), rnd.uniform(0, TAU)))
link("Salt", merge(salt), material("IoV_FishSalt", (0.94, 0.94, 0.92), 0.85), smooth=False)

# the twine round the tail's root, and a loop of it
tie = [(0.090, 0.012 * math.cos(TAU * i / 8), mid + 0.008 * math.sin(TAU * i / 8)) for i in range(8)]
loop = [(0.092 + 0.022 * (1 - math.cos(TAU * i / 10)) / 2, 0.012 * math.sin(TAU * i / 10), top + 0.002) for i in range(10)]
link("Twine", merge([tube(tie, 0.0018, 4, closed=True), tube(loop, 0.0016, 4, closed=True)]), material("IoV_FishTwine", (0.55, 0.42, 0.26), 1.0), smooth=False)

export(out, "saltedfish", icon_from=(0.30, -0.50, 0.80), icon_roll=-25.0, length=0.30)
pictures(out, "saltedfish", (0.0, 0.0, mid), 0.15)
