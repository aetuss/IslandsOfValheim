# The Seafarer's Cape: a sailor's cloak of oiled wool, dark sea-grey, hung from the shoulders and falling to the
# backs of the knees, its hem bound in leather, a woven border of the Brim Folk's knotwork above it, a roll of wool
# at the collar, lined in undyed linen, held at the right shoulder by a bronze brooch. Worn, it is the game's own
# cape cloth (MagicaCloth): the game's cape's held and moving points are matched to ours by where they are, so ours
# hangs from the same shoulders and swings as the game's does (Models.WearCape); on the ground, a folded bundle.
#   blender --background --factory-startup --python models/seafarercape.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
ALL = set(range(len(body.bones)))
TORSO = {0, 1, 2, 3, 4, 7, 26}

ROWS, COLS = 10, 8
TOP, HEM = 1.72, 0.66     # its collar's middle (behind the neck) and its hem (the backs of the knees)

def back_of(x, y):
    # how far back the body (torso and arms near) reaches at (x, y): its surface's z
    origin = Vector((x, y, 0.0))
    r = body.outermost(origin, Vector((0.0, 0.0, -1.0)), TORSO | {8, 27, 45, 49}, far=0.6)
    return -r if r > 0 else -0.10

def point(r, c):
    t = r / ROWS                      # 0 at the collar, 1 at the hem
    u = c / COLS * 2.0 - 1.0          # -1 (the player's right) .. 1 (left)
    width = 0.27 + 0.13 * t ** 0.8
    x = u * width
    # the collar line: highest behind the neck, down and forward over the shoulders
    y_top = TOP - 0.17 * u * u
    y = y_top + (HEM - y_top) * t
    # hanging behind, clear of the body, flaring a little as it falls (the game's cape is held behind the shoulders
    # and the neck: its held points are matched to ours by where they are)
    z = back_of(x, y) - 0.035 - 0.07 * t
    # folds: a few soft pleats down its back
    z -= 0.018 * math.sin(u * 4.5 * math.pi / 2) * t
    return Vector((x, y, z))

grid = [[point(r, c) for c in range(COLS + 1)] for r in range(ROWS + 1)]
outward = lambda m: m + Vector((0.0, 0.0, 0.3))   # (the outside faces away from the body)
inward = lambda m: m - Vector((0.0, 0.0, 0.3))
for r in range(ROWS):
    for c in range(COLS):
        a, b, cc, d = grid[r][c], grid[r][c + 1], grid[r + 1][c + 1], grid[r + 1][c]
        g.quad("Wool", a, b, cc, d, outward)
# (one layer only, both its sides drawn by the game's cape material: a second layer of faces on the same points
# fought the cloth's bending and tore it apart, the 2026-12-12 tour; nothing stiff on it either, the brooch and the
# collar's roll are on the bundle only, painted on the cape)

looks = {"Wool": material("IoV_CapeWool", (0.20, 0.23, 0.26), 0.85),
         "Lining": material("IoV_CapeLiningLinen", (0.52, 0.48, 0.40), 0.95),
         "Collar": material("IoV_CapeCollarWool", (0.30, 0.27, 0.24), 1.0),
         "Bronze": from_library("IoV_CapeBrooch", BRONZE)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]
# its unwrapping its own, one piece, flat as it hangs (seen from behind): each point of the cloth one point with one
# place on the picture, so the game can join its triangles' corners into one cloth (unjoined, the cloth flew apart
# in strips, the 2026-12-12 tour)
for o in worn:
    uv = o.data.uv_layers.new(name="UVMap")
    for loop in o.data.loops:
        p = o.data.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = ((p.x + 0.45) / 0.9, (p.y - HEM + 0.05) / (TOP - HEM + 0.1))
    o["iov_keep_uv"] = True

# ---- on the ground: the cape folded in a bundle, its collar roll and brooch on top (made apart, far off) ----
G = Vector((4.0, 0.0, 0.0))
fold = []
for k in range(3):
    h0, h1 = 0.036 * k, 0.036 * k + 0.034
    w, d = 0.50 - 0.03 * k, 0.36 - 0.02 * k
    s = bmesh.new()
    ring0 = [s.verts.new(G + Vector((w / 2 * math.cos(TAU * i / 12) * (1.0 + 0.08 * math.cos(TAU * i / 6)), d / 2 * math.sin(TAU * i / 12), h0))) for i in range(12)]
    ring1 = [s.verts.new(G + Vector((w / 2 * 0.97 * math.cos(TAU * i / 12) * (1.0 + 0.08 * math.cos(TAU * i / 6)), d / 2 * 0.95 * math.sin(TAU * i / 12), (h0 + h1) / 2 + 0.003))) for i in range(12)]
    ring2 = [s.verts.new(G + Vector((w / 2 * 0.90 * math.cos(TAU * i / 12) * (1.0 + 0.08 * math.cos(TAU * i / 6)), d / 2 * 0.88 * math.sin(TAU * i / 12), h1))) for i in range(12)]
    for a, b in ((ring0, ring1), (ring1, ring2)):
        for i in range(12):
            j = (i + 1) % 12
            s.faces.new((a[i], a[j], b[j], b[i]))
    s.faces.new(list(reversed(ring0)))
    s.faces.new(ring2)
    fold.append(s)
link("Wool", merge(fold), looks["Wool"])
link("Collar", tube([tuple(G + Vector((-0.20 + 0.40 * i / 8, -0.11 + 0.02 * math.sin(i), 0.112))) for i in range(9)], 0.022, 6), looks["Collar"])
b = lathe([(0.0, 0.0), (0.034, 0.0), (0.036, 0.008), (0.028, 0.014), (0.0, 0.016)], 8)
b.transform(Matrix.Translation(G + Vector((0.14, -0.08, 0.118))))
link("Bronze", b, looks["Bronze"])
link("Lining", tube([tuple(G + Vector((-0.24 + 0.48 * i / 8, 0.17, 0.02 + 0.006 * math.sin(i * 1.3)))) for i in range(9)], 0.010, 5), looks["Lining"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]

smooth_shading()
from _paint import paint
# painted: the hem bound in dark leather, the woven knotwork border above it, a seam down its back with its
# stitches, the oil's sheen and salt dried pale low down; on the bundle, its folds' edges and the border showing
marks = [band((0, 1, 0), HEM - 0.05, HEM + 0.035, (0.22, 0.15, 0.09), 1.0, part="CapeWool"),
         stroke([tuple(grid[0][c] + Vector((0.0, -0.012, 0.0))) for c in range(COLS + 1)], 0.040, (0.30, 0.27, 0.24), part="CapeWool", depth=0.05),
         dots(tuple(grid[0][0] + Vector((0.03, -0.05, 0.0))), 0.01, 1, 0.026, (0.62, 0.46, 0.26), part="CapeWool"),
         band((0, 1, 0), HEM + 0.035, HEM + 0.10, (0.28, 0.30, 0.31), 0.9, part="CapeWool")]
for strand in (1, -1):
    pts = []
    for c in range(COLS * 6 + 1):
        p = point(ROWS, c / 6)
        u = c / (COLS * 6) * 2 - 1
        pts.append((p.x, HEM + 0.067 + strand * 0.022 * math.sin(u * 14.0), p.z))
    marks.append(stroke(pts, 0.010, (0.54, 0.50, 0.40), part="CapeWool", depth=0.05))
seam = [grid[r][COLS // 2] for r in range(ROWS + 1)]
marks.append(stroke([tuple(p) for p in seam], 0.012, (0.14, 0.16, 0.18), part="CapeWool", depth=0.05))
marks.append(dots((0.0, HEM + 0.15, -0.25), 0.30, 50, 0.004, (0.34, 0.36, 0.37), part="CapeWool"))  # (salt dried in it, low down)
marks.append(patch((0.10, 1.30, -0.22), 0.25, (0.30, 0.34, 0.38), 0.4, part="CapeWool"))
marks.append(band((0, 0, 1), 0.030, 0.040, (0.22, 0.15, 0.09), 1.0, part="CapeWool"))  # (the bundle's middle fold's edge: leather showing)
paint(out, "seafarercape", 512, up=(0.0, 1.0, 0.0), marks=marks)
g.write_objects(out, "seafarercape", body, worn,
                adjust=lambda part, p, w: [(4, 0.5), (3, 0.5), (0, 0.0), (0, 0.0)] if p.y > 1.55 else [(3, 0.7), (2, 0.3), (0, 0.0), (0, 0.0)])
# (all of it on the upper back's bones: the cloth moves the rest, as the game's cape)

proof = os.environ.get("IOV_PROOF")
if proof:
    # (local only: as worn, painted, on the game's body from the rig dump, from behind, the side and the front)
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in body.points]
    for f in body.faces:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    skin_mat = material("IoV_ProofSkin", (0.72, 0.52, 0.42), 0.9)
    skin_mat.diffuse_color = (0.55, 0.36, 0.27, 1.0)
    link("ProofBody", bm, skin_mat, smooth=True)
    for o in ground:
        o.hide_render = True
    sc = scene()
    cam = bpy.data.objects.new("ProofCam", bpy.data.cameras.new("ProofCam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 2.0
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x = 600
    sc.render.resolution_y = 900
    for nm, at in (("back", (0.0, 1.1, -4.0)), ("side", (4.0, 1.1, -0.3)), ("front", (0.0, 1.1, 4.0)), ("three", (-2.6, 1.6, -3.0))):
        cam.location = at
        cam.rotation_euler = (Vector((0.0, 1.1, -0.1)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(proof, "cape_" + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.data.objects["ProofBody"])
    bpy.data.objects.remove(cam)
    for o in ground:
        o.hide_render = False

for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.name = o.name.split(".")[0]  # (its parts named as the worn ones, whose names they had to wait for: one look a part)
    for v in o.data.vertices:
        v.co -= G
export(out, "seafarercape", icon_from=(0.35, -0.65, 0.65), icon_roll=-12.0, length=0.55, painted=True)
# (the worn parts' looks too, for the mod's materials: the same materials, so the same lines)
pictures(out, "seafarercape", (0.0, 0.0, 0.06), 0.55)
