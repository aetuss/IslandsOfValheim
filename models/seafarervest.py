# The Seafarer's Vest, third try (the user's, 2026-12-11: the second's skin-coloured collar and its bright navy and
# white read as a child's costume): in Valheim's own way, muted and layered. Weathered blue-grey wool jerkin, open
# in a V laced with rope over an unbleached linen tunic; a dark fur collar; six wool tabs below the belt, edged in
# leather, instead of a skirt; riveted leather shoulder pieces in two layers; the linen sleeves rolled at the elbow;
# a dark leather belt, iron buckle, a pouch. Worn, it bends with the body (made on the game's skeleton:
# _garment.py; proved in poses before the game); painted (_paint.py); on the ground it lies on its back.
#   blender --background --factory-startup --python models/seafarervest.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
from _tailor import skirt
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
rnd = random.Random(7)

TORSO = {0, 1, 2, 3, 4, 7, 26, 45, 49}
ARMS = {8, 27}
NECKBONES = {2, 3, 4, 7, 26}
N = 16

def centre_z(y):
    zs = [p.z for i, p in enumerate(body.points) if abs(p.y - y) < 0.05 and body.bone(i) in TORSO]
    return (min(zs) + max(zs)) / 2 if zs else -0.03

def reach_at(y, a, bones=TORSO):
    zc = centre_z(y)
    torso = body.reach((0.0, zc), y, a, bones)
    near = body.reach((0.0, zc), y, a, set(bones) | ARMS)
    if torso <= 0:
        return near if 0 < near < 0.27 else 0.0
    return near if near <= torso + 0.05 else torso

def ring(y, out_by, start=0.0, end=math.tau, count=N, bones=TORSO):
    angles = [start + (end - start) * k / count for k in range(count + 1)]
    zc = centre_z(y)
    reach = [reach_at(y, a, bones) for a in angles]
    have = [i for i, r in enumerate(reach) if r > 0]
    for i in range(len(reach)):
        if reach[i] > 0:
            continue
        lo = max([k for k in have if k < i], default=None)
        hi = min([k for k in have if k > i], default=None)
        if lo is None and hi is None:
            reach[i] = 0.13
        elif lo is None or hi is None:
            reach[i] = reach[hi if lo is None else lo]
        else:
            reach[i] = reach[lo] + (reach[hi] - reach[lo]) * (i - lo) / (hi - lo)
    return [Vector((math.sin(a) * (r + out_by), y, zc + math.cos(a) * (r + out_by))) for a, r in zip(angles, reach)]

def from_spine(m):
    return Vector((0.0, m.y, centre_z(m.y)))

def trim(points, part="Trim", r=0.0085, sides=4):
    for a, b in zip(points, points[1:]):
        d = b - a
        if d.length < 1e-5:
            continue
        d.normalize()
        side = d.cross(Vector((0, 1, 0)))
        if side.length < 1e-3:
            side = d.cross(Vector((1, 0, 0)))
        side.normalize()
        up = side.cross(d)
        ra = [a + (side * math.cos(math.tau * k / sides) + up * math.sin(math.tau * k / sides)) * r for k in range(sides)]
        rb = [b + (side * math.cos(math.tau * k / sides) + up * math.sin(math.tau * k / sides)) * r for k in range(sides)]
        def axis_point(m, a=a.copy(), b=b.copy()):
            ab = b - a
            return a + ab * max(0.0, min(1.0, (m - a).dot(ab) / max(1e-9, ab.length_squared)))
        for k in range(sides):
            j = (k + 1) % sides
            g.quad(part, ra[k], ra[j], rb[j], rb[k], axis_point)

def block(part, centre, size):
    c = [centre + Vector((dx * size[0], dy * size[1], dz * size[2])) for dx in (-0.5, 0.5) for dy in (-0.5, 0.5) for dz in (-0.5, 0.5)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        g.quad(part, *[c[k] for k in f], lambda m, centre=centre: centre)

TOP, NECK, BELT = 1.585, 1.628, 1.015

def v_half(y):
    return 0.0 if y < 1.08 else math.radians(30) * min(1.0, (y - 1.08) / (TOP - 1.08)) ** 0.9

# the tunic under it all (seen in the V), up to the neck
ring_loft(g, "Tunic", [ring(y, 0.014) for y in (1.04, 1.15, 1.26, 1.36, 1.45, 1.52, TOP)] + [ring(NECK - 0.010, 0.010, bones=NECKBONES)], from_spine, closed=False)

# the jerkin to the belt, open in its V, its edges in leather, laced across
levels = [1.00, 1.08, 1.17, 1.26, 1.35, 1.43, 1.50, 1.545, TOP]
jerkin = [ring(y, 0.034, start=v_half(y), end=math.tau - v_half(y)) for y in levels]
ring_loft(g, "Wool", jerkin, from_spine, closed=False)
trim([r[0] for r, y in zip(jerkin, levels) if y >= 1.06], r=0.010)
trim([r[-1] for r, y in zip(jerkin, levels) if y >= 1.06], r=0.010)
def v_edge(y, side):
    return ring(y, 0.038, start=side * v_half(y), end=side * v_half(y), count=1)[0]
for y0, y1 in ((1.12, 1.21), (1.21, 1.31), (1.31, 1.41)):
    la, lb, ra, rb = v_edge(y0, 1), v_edge(y1, 1), v_edge(y0, -1), v_edge(y1, -1)
    trim([la, (la + rb) / 2 + Vector((0, 0, 0.008)), rb], part="Lacing", r=0.0045)
    trim([ra, (ra + lb) / 2 + Vector((0, 0, 0.008)), lb], part="Lacing", r=0.0045)

# six wool tabs below the belt, edged in leather, a little apart, flaring a little
for k in range(6):
    centre = math.radians(30 + 60 * k)
    a0, a1 = centre - math.radians(29), centre + math.radians(29)  # (closer: their edging read as a dashed line, Fable's third review)
    rows = skirt(ring, centre_z, (1.00, 0.93, 0.86, 0.80), lambda y: 0.040 + (1.0 - y) * 0.22, a0, a1, 3)
    ring_loft(g, "Tabs", rows, from_spine, closed=False)
    trim([r[0] for r in rows] + list(rows[-1]) + [r[-1] for r in reversed(rows)], r=0.0075)

# the fur collar: a thick ruff round the neck, lower than it was (the beard went through it, Fable's review), its
# fur painted, not tufts (they read as thorns)
low = ring(TOP - 0.012, 0.050, bones=NECKBONES)
high = ring(NECK - 0.006, 0.048, bones=NECKBONES)
crown = ring(NECK + 0.012, 0.026, bones={3, 4, 7, 26})
ring_loft(g, "Fur", [low, high, crown], from_spine, closed=False)
# the belt over it all, its buckle and a pouch
ring_loft(g, "Belt", [ring(0.985, 0.048), ring(1.045, 0.046)], from_spine, closed=False)
front = ring(BELT, 0.052, start=0.0, end=0.0, count=1)[0]
block("Iron", front + Vector((0, 0, 0.006)), (0.064, 0.058, 0.012))
block("Belt", front + Vector((0, 0, 0.013)), (0.032, 0.028, 0.010))
hip = ring(0.975, 0.070, start=math.radians(-62), end=math.radians(-62), count=1)[0]
block("Pouch", hip, (0.072, 0.082, 0.048))
block("Belt", hip + Vector((0, 0.034, 0.0)), (0.078, 0.022, 0.054))

# the sleeves, linen, rolled at the elbow; the shoulder pieces, leather in two layers with iron rivets
for arm, fore, shoulder in (("LeftArm", "LeftForeArm", "LeftShoulder"), ("RightArm", "RightForeArm", "RightShoulder")):
    a, b = body.at[arm], body.at[fore]
    bones = {body.bones.index(arm), body.bones.index(shoulder), 3}
    axis = (b - a).normalized()
    upv = Vector((0, 1, 0)) - axis * axis.y
    upv.normalize()
    sidev = axis.cross(upv).normalized()
    def around(t, ang, extra, a=a, b=b, upv=upv, sidev=sidev, bones=bones):
        here = a + (b - a) * t
        d = upv * math.cos(ang) + sidev * math.sin(ang)
        r = body.outermost(here, d, bones, far=0.5)
        return here + d * (max(r, 0.045) + extra)
    def from_arm(m, a=a.copy(), b=b.copy()):
        d = (b - a).normalized()
        return a + d * (m - a).dot(d)
    ring_loft(g, "Tunic", [[around(t, math.tau * k / 10, 0.022) for k in range(10)] for t in (-0.20, 0.05, 0.35, 0.62, 0.78)], from_arm)
    ring_loft(g, "Tunic", [[around(t, math.tau * k / 10, e) for k in range(10)] for t, e in ((0.72, 0.026), (0.76, 0.040), (0.83, 0.040), (0.87, 0.026))], from_arm)
    for (t0, t1, extra) in ((-0.34, -0.02, 0.056), (-0.10, 0.20, 0.048)):
        layer = [[around(t, math.radians(-105 + 210 * k / 7), extra + 0.010 * (1 - abs(k - 3.5) / 3.5)) for k in range(8)] for t in (t0, (t0 + t1) / 2, t1)]
        ring_loft(g, "Leather", layer, from_arm, closed=False)
        trim([r[-1] for r in layer] + list(reversed(layer[-1])) + [r[0] for r in reversed(layer)], r=0.006)
        for k in (2, 5):
            p = layer[1][k]
            block("Iron", p + (p - from_arm(p)).normalized() * 0.004, (0.010, 0.010, 0.010))

NECK_ONLY = {2, 3, 4, 7, 26}
def skirt_on_hips(part, p, w):
    # round the neck: the neck's, the chest's and the shoulders' alone, never the head's or the jaw's (the collar's
    # front, near the chin, took the jaw's and moved with the beard, the user saw)
    if p.y > 1.45:
        # (even the neck's own skin carries some of the head's weight: that share moved to the neck)
        sums = {}
        for b, x in body.weights_at(p, bones=NECK_ONLY):
            if x > 0:
                b = 4 if b in (5, 6) else b
                sums[b] = sums.get(b, 0.0) + x
        best = sorted(sums.items(), key=lambda kv: -kv[1])[:4]
        total = sum(x for b, x in best) or 1.0
        best = [(b, x / total) for b, x in best]
        return best + [(0, 0.0)] * (4 - len(best))
    # what hangs below the belt follows the hips, the thighs only a little (else its hem went round the knees)
    if p.y >= 1.02:
        return w
    return lean_to(w, 0, min(1.0, (1.02 - p.y) / 0.10) * 0.80)

looks = {"Wool": material("IoV_VestWool", (0.25, 0.31, 0.41), 0.92),  # (lighter: it went black-teal in the game, Fable's second review)
         "Tabs": material("IoV_VestWoolTabs", (0.25, 0.31, 0.41), 0.92),
         "Tunic": material("IoV_VestLinen", (0.60, 0.56, 0.47), 0.95),
         "Trim": material("IoV_VestLeatherTrim", (0.27, 0.18, 0.11), 0.85),
         "Leather": material("IoV_VestLeather", (0.34, 0.23, 0.14), 0.80),
         "Fur": material("IoV_VestFur", (0.38, 0.31, 0.24), 1.0),
         "Lacing": material("IoV_VestLacing", (0.52, 0.45, 0.32), 1.0),
         "Belt": material("IoV_VestBelt", (0.22, 0.15, 0.09), 0.8),
         "Iron": material("IoV_VestIron", (0.30, 0.30, 0.30), 0.5, 0.7),
         "Pouch": material("IoV_VestPouch", (0.32, 0.22, 0.13), 0.85)}

g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: the vest folded in two, its fur collar rolled on top, the belt buckled round it, its pouch
# on the belt (made apart, far off; Fable's second review: laid flat it was a body-sized hollow shell) ----
G = Vector((4.0, 0.0, 0.0))
link("Wool", merge([slab(G + Vector((0, 0, 0.000)), 0.40, 0.30, 0.034, sag=0.02), slab(G + Vector((0.01, 0.005, 0.034)), 0.37, 0.28, 0.032, sag=0.02)]), looks["Wool"])
link("Tunic", slab(G + Vector((-0.02, -0.01, 0.022)), 0.41, 0.305, 0.012), looks["Tunic"])  # (the linen showing between the folds)
link("Tabs", slab(G + Vector((0.0, -0.135, 0.004)), 0.36, 0.08, 0.018), looks["Tabs"])
# (the fur roll lumpy, its fur painted as on the collar, and the V's lacing across the top fold: Fable's third review,
# a satchel with a log on it)
fur = tube([tuple(G + Vector((-0.17 + 0.34 * i / 8, 0.115 + 0.008 * math.sin(i * 1.7), 0.076))) for i in range(9)], 0.026, 7)
for v in fur.verts:
    k = 1.0 + 0.16 * math.sin(v.co.x * 61.0) * math.cos(v.co.z * 140.0 + v.co.y * 50.0)
    c = Vector((v.co.x, G.y + 0.115 + 0.008 * math.sin((v.co.x - G.x + 0.17) / 0.34 * 8 * 1.7), G.z + 0.076))
    v.co = c + (v.co - c) * k
link("Fur", fur, looks["Fur"])
lace = [tuple(G + Vector(((0.028 if i % 2 else -0.028), -0.115 + 0.026 * i, 0.070 + 0.002 * (i % 2)))) for i in range(7)]
link("Lacing", merge([tube(lace, 0.0050, 5), tube([tuple(G + Vector((-0.028, -0.115 + 0.026 * i, 0.069))) for i in (0, 2, 4, 6)], 0.0055, 5)]), looks["Lacing"])
belt = [tuple(G + Vector((0.10 + 0.012 * math.sin(TAU * i / 12), 0.17 * math.cos(TAU * i / 12), 0.036 + 0.040 * math.sin(TAU * i / 12)))) for i in range(12)]
link("Belt", flat_tube(belt, 0.022, normal=(1.0, 0.0, 0.0), sides=4, closed=True), looks["Belt"])
link("Iron", box(tuple(G + Vector((0.10, -0.03, 0.078))), (0.050, 0.040, 0.010)), looks["Iron"])
link("Pouch", box(tuple(G + Vector((0.10, 0.10, 0.082))), (0.070, 0.060, 0.030), 0.2), looks["Pouch"])
link("Leather", merge([slab(G + Vector((-0.12, 0.06, 0.066)), 0.09, 0.07, 0.012), slab(G + Vector((0.13, 0.06, 0.066)), 0.09, 0.07, 0.012)]), looks["Leather"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()  # (one rule for every model; the skin carries these normals)
from _paint import paint
# painted: the fur's strands, light and dark, lying up and out; the back's seam down its middle with its stitches
# and a yoke across the shoulders (Fable's review: the back was an empty blue slab); wear at the belt
neck = Vector((0.0, (TOP + NECK) / 2, centre_z(TOP)))
# (the fur in clumps some two texels across, not specks: at the one density specks read as a chequer, Fable's third
# review; and the same on the bundle's roll)
fur_at = G + Vector((0.0, 0.115, 0.076))
# (smaller and nearer the fur's own colour: big dark and light clumps read as a leopard's spots, Fable's fourth review)
marks = [dots(tuple(neck), 0.25, 260, 0.0060, (0.43, 0.35, 0.27), part="Fur"),
         dots(tuple(neck), 0.25, 200, 0.0055, (0.30, 0.24, 0.17), part="Fur"),
         dots(tuple(fur_at), 0.22, 90, 0.0060, (0.43, 0.35, 0.27), part="Fur"),
         dots(tuple(fur_at), 0.22, 70, 0.0055, (0.30, 0.24, 0.17), part="Fur")]
seam = [ring(y, 0.034, start=math.pi, end=math.pi, count=1)[0] for y in levels]
marks.append(stroke([tuple(p) for p in seam], 0.0120, (0.13, 0.15, 0.19), part="Wool", depth=0.03))
for side in (-1, 1):
    marks.append(stroke([tuple(p + Vector((side * 0.008, 0, 0))) for p in seam], 0.0022, (0.42, 0.38, 0.30), part="Wool", depth=0.02))
yoke = ring(1.47, 0.034, start=math.pi - 1.25, end=math.pi + 1.25, count=12)
marks.append(stroke([tuple(p) for p in yoke], 0.0120, (0.13, 0.15, 0.19), part="Wool", depth=0.03))
marks.append(stroke([tuple(p + Vector((0, -0.008, 0))) for p in yoke], 0.0022, (0.42, 0.38, 0.30), part="Wool", depth=0.02))
marks.append(band((0, 1, 0), 1.47, TOP + 0.02, (0.15, 0.17, 0.21), 0.9, part="Wool", facing=(0, 0, -1), facing_min=0.2))
paint(out, "seafarervest", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.4)  # (512: at 256 a texel was 7 mm, too coarse for the seam and the fur's strands)
g.write_objects(out, "seafarervest", body, worn, adjust=skirt_on_hips)

# a proof as worn, painted, on the game's body (local only, IOV_PROOF: the body is the game's, from the rig dump)
proof = os.environ.get("IOV_PROOF")
if proof:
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
    cam_data = bpy.data.cameras.new("ProofCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 1.15
    cam = bpy.data.objects.new("ProofCam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x = 700
    sc.render.resolution_y = 900
    for nm, at in (("front", (0.0, 1.25, 4.0)), ("back", (0.0, 1.25, -4.0)), ("three", (2.6, 1.6, 3.0))):
        cam.location = at
        cam.rotation_euler = (Vector((0.0, 1.25, 0.0)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(proof, "vest_" + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.data.objects["ProofBody"])
    bpy.data.objects.remove(cam)

# its icon from the vest as worn, from in front (as the trousers' and the cape's: Fable's third review, one way for
# all); then the bundle alone on the ground, its parts named as the worn ones (one look a part)
export_icon_shape(out, "seafarervest", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "seafarervest", icon_from=(0.30, -1.0, 0.12), icon_roll=0.0, length=0.48, painted=True)  # (the icon's view: of the worn shape)
pictures(out, "seafarervest", (0.0, 0.0, 0.05), 0.5)