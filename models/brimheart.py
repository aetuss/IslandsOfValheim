# The Heart of the Sea: what the light left of the six fragments, small, clean and quiet: a sea-green stone with
# a warm light deep in it, held in silver claws, a loop to hang it by.
#   blender --background --factory-startup --python models/brimheart.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

MIDDLE, RG = 0.045, 0.026  # the stone's middle's height (standing, its face to -Y) and size

# the stone: a faceted drop, rounder above, coming to a soft point below, flattened front to back
gem = bmesh.new()
bmesh.ops.create_icosphere(gem, subdivisions=1, radius=RG)
for v in gem.verts:
    x, y, z = v.co
    if z < 0:
        k = 1.0 + 0.55 * (-z / RG)
        z *= k
        x *= 1.0 - 0.35 * (-z / (RG * 1.55))
    v.co = Vector((x * 0.95, y * 0.62, z + MIDDLE))
link("Stone", gem, material("IoV_HeartStone", (0.16, 0.56, 0.54), 0.45, glow=(0.03, 0.14, 0.13)), smooth=False)

# its light: a smaller warm stone inside, showing through its lower facets as a glow (the fragments' warmth)
inner = bmesh.new()
bmesh.ops.create_icosphere(inner, subdivisions=1, radius=RG * 0.45)
for v in inner.verts:
    v.co = Vector((v.co.x, v.co.y * 1.24, v.co.z + MIDDLE - RG * 0.15))
link("Light", inner, material("IoV_HeartLight", (1.00, 0.82, 0.45), 0.5, glow=(0.55, 0.36, 0.10)), smooth=False)

# the silver: a band round its edge, a cap and the loop at the top
silver = []
band = [(RG * 0.99 * math.cos(TAU * i / 12), 0.0, MIDDLE + RG * 0.99 * math.sin(TAU * i / 12)) for i in range(12)]
silver.append(flat_tube(band, 0.0030, normal=(0.0, 1.0, 0.0), sides=4, closed=True))
cap = lathe([(0.0, MIDDLE + RG * 0.92), (0.007, MIDDLE + RG * 0.92), (0.006, MIDDLE + RG + 0.004), (0.0, MIDDLE + RG + 0.005)], 6)
silver.append(cap)
loop = [(0.0065 * math.sin(TAU * i / 8), 0.0, MIDDLE + RG + 0.011 + 0.0065 * math.cos(TAU * i / 8)) for i in range(8)]
silver.append(flat_tube(loop, 0.0018, normal=(0.0, 1.0, 0.0), sides=4, closed=True))
link("Silver", merge(silver), material("IoV_HeartSilver", (0.78, 0.80, 0.82), 0.40, 0.85), smooth=False)

export(out, "brimheart", icon_from=(0.20, -0.62, 0.20), icon_roll=-12.0, length=0.12)
pictures(out, "brimheart", (0.0, 0.0, MIDDLE), 0.09)
