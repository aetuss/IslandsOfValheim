# The Einherjar's Cloak (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a long cloak of red wool,
# down to the calves, under a grey wolf-fur mantle over the shoulders; its hem darker, bound in leather. Worn, it is
# the game's own cape cloth, as the Seafarer's (Models.WearCape; _gear.Cape); on the ground, rolled up, its fur on top.
#   blender --background --factory-startup --python models/einherjarcape.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment
from _gear import Cape, proof
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
TOP, HEM = 1.72, 0.56  # (to mid-calf: longer, its hem corner jutted out like a shelf and folded into a hole, Fable's eighth review)
FUR = 0.20   # the mantle's share of the cloak from its top (painted on the cloth: nothing stiff on the cloth)
cape = Cape(body, top=TOP, hem=HEM, rows=10, cols=10, width=(0.25, 0.03), folds=0.012, clear=0.025,
            puff=lambda t: 0.022 * max(0.0, 1.0 - t / FUR) ** 0.7)   # (the fur standing out a little at the top)
cape.lay(g, "Wool")
looks = {"Wool": material("IoV_EinherjarCloakWool", (0.34, 0.11, 0.12), 0.92),  # (towards wine: orange in the sun, Fable's eighth review)
         "Fur": material("IoV_EinherjarCloakFur", (0.36, 0.35, 0.33), 1.0),
         "Leather": material("IoV_EinherjarCloakLeather", (0.30, 0.20, 0.12), 0.82),
         "Gold": from_library("IoV_EinherjarCloakGold", GOLD)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]
cape.unwrap(worn)

# ---- on the ground: rolled up, its fur mantle a thick roll on top of it, a gilt ring pinned on it (made apart) ----
G = Vector((4.0, 0.0, 0.0))
link("Wool", roll(G, 0.48, 0.072, sides=12), looks["Wool"])
fur = tube([tuple(G + Vector((-0.20 + 0.40 * i / 8, 0.0, 0.135 + 0.006 * math.sin(i * 1.9)))) for i in range(9)], 0.036, 8)
for v in fur.verts:
    k = 1.0 + 0.14 * math.sin(v.co.x * 57.0) * math.cos(v.co.z * 120.0 + v.co.y * 47.0)
    c = Vector((v.co.x, G.y, G.z + 0.135))
    v.co = c + (v.co - c) * k
link("Fur", fur, looks["Fur"])
cords = [tube([tuple(G + Vector((x, 0.075 * math.cos(TAU * i / 12), 0.060 + 0.062 * math.sin(TAU * i / 12)))) for i in range(12)], 0.0055, 5, closed=True) for x in (-0.13, 0.11)]
link("Leather", merge(cords), looks["Leather"])
link("Gold", tube([tuple(G + Vector((0.05 + 0.026 * math.cos(TAU * i / 10), -0.035 + 0.026 * math.sin(TAU * i / 10), 0.172))) for i in range(10)], 0.0075, 5, closed=True), looks["Gold"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: the fur mantle over the top (grey, in clumps, its edge ragged tufts hanging on the red, lowest in the
# middle of the back as the concept's), the hem's leather binding and a darker band above it
# (grey, not cream; the tufts broad and uneven, 4 to 12 cm, their tips dark, and a V at the spine: cream lace with
# icing drips before, Fable's eighth review)
import random
rnd = random.Random(5)
FUR_DEPTH = lambda u: 0.20 + 0.10 * max(0.0, 1.0 - abs(u) * 2.2) + 0.04 * (1.0 - abs(u)) ** 1.5
FURC, LIGHT, DARK, TIP = (0.36, 0.35, 0.33), (0.46, 0.45, 0.42), (0.22, 0.21, 0.20), (0.18, 0.17, 0.16)
marks = []
STEPS = cape.cols * 4
for i in range(STEPS + 1):
    c = i / 4
    u = c / cape.cols * 2.0 - 1.0
    top = cape.point(0, c)
    low_t = min(1.0, FUR_DEPTH(u) / max(0.05, top.y - cape.hem))
    col = [tuple(cape.point(cape.rows * low_t * k / 6, c)) for k in range(7)]
    marks.append(stroke(col, 0.045, FURC, part="CloakWool", depth=0.06, outline=False))
span = TOP - cape.hem
for i in range(0, STEPS + 1, 2):
    c = min(cape.cols, i / 4 + rnd.uniform(-0.1, 0.1))
    u = c / cape.cols * 2.0 - 1.0
    low_t = min(1.0, FUR_DEPTH(u) / max(0.05, cape.point(0, c).y - cape.hem))
    root = cape.point(cape.rows * (low_t - 0.02), c)
    drop = rnd.uniform(0.04, 0.12) / span
    tip = cape.point(cape.rows * min(1.0, low_t + drop), c + rnd.uniform(-0.15, 0.15))
    mid = (root + tip) / 2
    marks.append(stroke([tuple(root), tuple(mid), tuple(tip)], rnd.uniform(0.045, 0.07), FURC, part="CloakWool", depth=0.06, outline=False))
    marks.append(stroke([tuple(mid + (tip - mid) * 0.5), tuple(tip)], 0.028, TIP, part="CloakWool", depth=0.06, outline=False))
for c in range(1, cape.cols, 1):
    at = cape.point(cape.rows * 0.07, c)
    marks.append(dots(tuple(at), 0.06, 28, 0.0075, LIGHT, part="CloakWool"))
    marks.append(dots(tuple(at), 0.06, 24, 0.0070, DARK, part="CloakWool"))
marks.append(band((0, 1, 0), HEM - 0.05, HEM + 0.030, (0.24, 0.16, 0.10), 1.0, part="CloakWool"))
marks.append(band((0, 1, 0), HEM + 0.030, HEM + 0.090, (0.26, 0.09, 0.10), 0.8, part="CloakWool"))
# on the roll: its hem's binding round one end, the fur's clumps
marks.append(band((1, 0, 0), 4.18, 4.24, (0.24, 0.16, 0.10), 1.0, part="CloakWool"))
marks.append(dots(tuple(G + Vector((0, 0, 0.135))), 0.24, 90, 0.0075, LIGHT, part="CloakFur"))
marks.append(dots(tuple(G + Vector((0, 0, 0.135))), 0.24, 80, 0.0070, DARK, part="CloakFur"))
paint(out, "einherjarcape", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.3)  # (0.5: pale clouds over the red)
g.write_objects(out, "einherjarcape", body, worn, adjust=Cape.weights)

proof(body, "cape", ground, (("back", (0.0, 1.1, -4.0), (0.0, 1.1, -0.1)), ("side", (4.0, 1.1, -0.3), (0.0, 1.1, -0.1)), ("front", (0.0, 1.1, 4.0), (0.0, 1.1, -0.1))), 2.0, (600, 900))

export_icon_shape(out, "einherjarcape", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "einherjarcape", icon_from=(-0.25, 1.0, 0.18), icon_roll=0.0, length=0.52, painted=True)
pictures(out, "einherjarcape", (0.0, 0.0, 0.07), 0.55)
