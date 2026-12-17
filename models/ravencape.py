# The Raven's Cloak (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a long cloak of black wool to the
# calves, its hem torn into ragged points as a raven's wing-tips. Worn, it is the game's own cape cloth, as the
# Seafarer's (Models.WearCape; _gear.Cape); on the ground, rolled up and tied.
#   blender --background --factory-startup --python models/ravencape.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment
from _gear import Cape, proof
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
TOP, HEM = 1.72, 0.42
COLS = 14
def ragged(u):
    # the hem's points: every other column's corner hangs lower, the middle lowest
    c = round((u + 1.0) / 2.0 * COLS)
    return HEM + (0.0 if c % 2 == 0 else 0.085) + 0.05 * abs(u) ** 2
cape = Cape(body, top=TOP, hem=HEM, rows=14, cols=COLS, width=(0.25, 0.04), hem_of=ragged, folds=0.022, clear=0.025)
cape.lay(g, "Wool")
looks = {"Wool": material("IoV_RavenCloakWool", (0.16, 0.16, 0.18), 0.92),  # (a taupe tarpaulin in the sun at 0.25, Fable's eighth review)
         "Cord": material("IoV_RavenCloakCord", (0.36, 0.32, 0.28), 1.0)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]
cape.unwrap(worn)

# ---- on the ground: rolled up, tied with two cords, a ragged point hanging from its end ----
G = Vector((4.0, 0.0, 0.0))
link("Wool", merge([roll(G, 0.48, 0.068, sides=12), slab(G + Vector((0.27, 0.02, 0.0)), 0.10, 0.08, 0.010, sides=3, square=1.0)]), looks["Wool"])
cords = [tube([tuple(G + Vector((x, 0.071 * math.cos(TAU * i / 12), 0.056 + 0.058 * math.sin(TAU * i / 12)))) for i in range(12)], 0.0055, 5, closed=True) for x in (-0.12, 0.10)]
link("Cord", merge(cords), looks["Cord"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: the hem's points frayed darker, a few long folds down its back lighter on their ridges
marks = [band((0, 1, 0), 0.30, HEM + 0.10, (0.11, 0.11, 0.12), 0.8, part="CloakWool")]
for c in range(2, COLS, 4):
    marks.append(stroke([tuple(cape.grid[r][c]) for r in range(3, cape.rows + 1)], 0.020, (0.10, 0.10, 0.11), part="CloakWool", depth=0.05))  # (darker than the cloth and fewer: pale stitches, Fable's eighth review)
marks.append(band((1, 0, 0), 4.18, 4.24, (0.11, 0.11, 0.12), 1.0, part="CloakWool"))
paint(out, "ravencape", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.35)
g.write_objects(out, "ravencape", body, worn, adjust=Cape.weights)

proof(body, "rcape", ground, (("back", (0.0, 1.1, -4.0), (0.0, 1.1, -0.1)), ("side", (4.0, 1.1, -0.3), (0.0, 1.1, -0.1)), ("front", (0.0, 1.1, 4.0), (0.0, 1.1, -0.1))), 2.0, (600, 900))

export_icon_shape(out, "ravencape", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "ravencape", icon_from=(-0.25, 1.0, 0.18), icon_roll=0.0, length=0.52, painted=True)
pictures(out, "ravencape", (0.0, 0.0, 0.07), 0.55)
