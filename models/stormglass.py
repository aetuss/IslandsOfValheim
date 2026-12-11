# The Storm Glass: a sealed glass of clear water in a wooden frame with brass bands, a cloud of pale crystals
# grown in it, the way old sailors read the weather by (and with it you calm the restless sea).
#   blender --background --factory-startup --python models/stormglass.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(2203)

# colours as the game shows them (the same as Models.StormGlass in the mod)
wood = material("IoV_StormWood", (0.40, 0.27, 0.16), 0.95)
brass = material("IoV_StormBrass", (0.66, 0.50, 0.24), 0.45, 0.6)
glass = material("IoV_StormGlassGlass", (0.30, 0.48, 0.60), 0.35, glow=(0.18, 0.246, 0.30))  # (its calm light, as the item's glow)
crystal = material("IoV_StormCrystal", (0.93, 0.96, 0.98), 0.6, glow=(0.27, 0.369, 0.45))

# the frame: an eight-sided foot and cap, four posts between them
foot = lathe([(0.0, 0.0), (0.046, 0.0), (0.048, 0.010), (0.044, 0.020), (0.0, 0.020)], 8)
cap = lathe([(0.0, 0.200), (0.044, 0.200), (0.047, 0.210), (0.040, 0.220), (0.0, 0.222)], 8)
posts = [box((0.036 * math.cos(math.radians(45 + 90 * i)), 0.036 * math.sin(math.radians(45 + 90 * i)), 0.110), (0.009, 0.009, 0.180), math.radians(45 + 90 * i)) for i in range(4)]
link("Frame", merge([foot, cap] + posts), wood, smooth=False)

# the glass: a tube with a rounded top, sealed
link("Glass", lathe([(0.0, 0.020), (0.022, 0.020), (0.023, 0.150), (0.021, 0.172), (0.015, 0.186), (0.0, 0.192)], 10), glass)

# brass bands where the glass meets the wood
bands = [lathe([(0.0255, z - 0.004), (0.0265, z), (0.0255, z + 0.004)], 10, caps=False) for z in (0.026, 0.180)]
link("Brass", merge(bands), brass, smooth=False)

# the crystals: pale flakes grown on the glass from the bottom up, like frost on a window (the game draws the glass
# solid, so they're on it, not in it)
flakes = []
for i in range(16):
    a = rnd.uniform(0, math.tau)
    z = rnd.uniform(0.032, 0.120) if i < 12 else rnd.uniform(0.120, 0.150)
    size = rnd.uniform(0.008, 0.014) * (1.0 if z < 0.120 else 0.7)
    r = 0.0236
    c, s = math.cos(a), math.sin(a)
    # a diamond lying on the glass, longer than it's wide, leaning as the frost grows
    lean = rnd.uniform(-0.6, 0.6)
    pts = [(0, -size), (size * 0.45, 0), (0, size), (-size * 0.45, 0)]
    bm = bmesh.new()
    vs = []
    for (u, w) in pts:
        u2 = u * math.cos(lean) - w * math.sin(lean)
        w2 = u * math.sin(lean) + w * math.cos(lean)
        vs.append(bm.verts.new(((r * c) - s * u2, (r * s) + c * u2, z + w2)))
    bm.faces.new(vs)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        if f.normal.dot(Vector((c, s, 0))) < 0:
            f.normal_flip()
    flakes.append(bm)
link("Crystals", merge(flakes), crystal, smooth=False)
export(out, "stormglass")
pictures(out, "stormglass", (0.0, 0.0, 0.110), 0.222)
