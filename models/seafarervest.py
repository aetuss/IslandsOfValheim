# The Seafarer's Vest, in Valheim's way (the user's, 2026-12-11: the first, a smooth tube with a stripe for a V
# and white blocks for sleeves, didn't please at all): a linen tunic with sleeves to the elbow and navy cuffs;
# over it a thick navy wool jerkin open in a real V at the front, laced across with rope, a fleece collar round the
# neck, its skirt flaring over the hips, leather trim along its edges; a broad belt with an iron buckle and a pouch.
# Worn, it bends with the body (made on the game's skeleton: _garment.py). On the ground it lies folded, its own
# small model (not the worn one, which is hollow).
#   blender --background --factory-startup --python models/seafarervest.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()

TORSO = {0, 1, 2, 3, 4, 7, 26, 45, 49}
ARMS = {8, 27}
N = 16  # sides round the body: few, so it is faceted as the game's armour is

def centre_z(y):
    zs = [p.z for i, p in enumerate(body.points) if abs(p.y - y) < 0.05 and body.bone(i) in TORSO]
    return (min(zs) + max(zs)) / 2 if zs else -0.03

def reach_at(y, a, bones=TORSO):
    zc = centre_z(y)
    torso = body.reach((0.0, zc), y, a, bones)
    near = body.reach((0.0, zc), y, a, set(bones) | ARMS)
    if torso <= 0:
        # (no torso there: the arms' root, near the body, is the surface; the arm itself, further out, is not)
        return near if 0 < near < 0.27 else 0.0
    return (near if near <= torso + 0.05 else torso)

def ring(y, out_by, start=0.0, end=math.tau, count=N, bones=TORSO):
    # points round the body at a height from angle start to end (0: the face's way), out_by beyond its surface;
    # ways with no surface (under the arms) bridged between the nearest measured ones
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

TOP = 1.585    # the jerkin's top at the shoulders
NECK = 1.628   # the collar's
def v_half(y):
    # the jerkin's V: closed below the belt's top, opening to 34 degrees at the shoulders
    return 0.0 if y < 1.06 else math.radians(34) * min(1.0, (y - 1.06) / (TOP - 1.06)) ** 0.9

# the tunic, under the jerkin (seen in its V), up to the neck
tunic = [ring(y, 0.014) for y in (1.04, 1.15, 1.26, 1.36, 1.45, 1.52, TOP)] + [ring(NECK - 0.012, 0.010, bones={2, 3, 4, 7, 26})]
ring_loft(g, "Tunic", tunic, from_spine, closed=False)

# the jerkin: its skirt flaring out below the belt, open at the front above it
def flare(y):
    return 0.0 if y >= 1.0 else (1.0 - y) * 0.42
jerkin_levels = [0.84, 0.90, 0.96, 1.00, 1.08, 1.17, 1.26, 1.35, 1.43, 1.50, 1.545, TOP]
jerkin = [ring(y, 0.034 + flare(y), start=v_half(y), end=math.tau - v_half(y)) for y in jerkin_levels]  # (well over the tunic: at 0.026 the tunic's facets came through as white specks)
ring_loft(g, "Wool", jerkin, from_spine, closed=False)

def trim(points, part="Trim", r=0.0085, sides=4):
    # a cord or a leather band along points, square in section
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

# leather trim along the skirt's hem and up both edges of the V
hem = jerkin[0]
trim(hem, r=0.010)
trim([r[0] for r, y in zip(jerkin, jerkin_levels) if y >= 1.0])
trim([r[-1] for r, y in zip(jerkin, jerkin_levels) if y >= 1.0])

# the collar: a thick roll of fleece round the neck, over the jerkin's top
NECKBONES = {2, 3, 4, 7, 26}
ring_loft(g, "Collar", [ring(TOP - 0.020, 0.044, bones=NECKBONES), ring(NECK + 0.008, 0.046, bones=NECKBONES), ring(NECK + 0.036, 0.014, bones={3, 4, 7, 26})], from_spine, closed=False)

# rope lacing across the V: three crosses
def edge_point(y, side):
    return ring(y, 0.030, start=side * v_half(y), end=side * v_half(y), count=1)[0]
for y0, y1 in ((1.10, 1.20), (1.20, 1.31), (1.31, 1.42)):
    la, lb, ra, rb = edge_point(y0, 1), edge_point(y1, 1), edge_point(y0, -1), edge_point(y1, -1)
    trim([la, (la + rb) / 2 + Vector((0, 0, 0.010)), rb], part="Lacing", r=0.0045)
    trim([ra, (ra + lb) / 2 + Vector((0, 0, 0.010)), lb], part="Lacing", r=0.0045)

# the belt, broad, over the jerkin; its buckle at the front and a pouch on one hip
ring_loft(g, "Belt", [ring(0.985, 0.040 + flare(0.985)), ring(1.045, 0.040)], from_spine, closed=False)
def block(part, centre, size):
    c = [centre + Vector((dx * size[0], dy * size[1], dz * size[2])) for dx in (-0.5, 0.5) for dy in (-0.5, 0.5) for dz in (-0.5, 0.5)]
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        g.quad(part, *[c[k] for k in f], lambda m, centre=centre: centre)
front = ring(1.015, 0.046, start=0.0, end=0.0, count=1)[0]
block("Buckle", front + Vector((0, 0, 0.006)), (0.070, 0.062, 0.014))
block("Belt", front + Vector((0, 0, 0.014)), (0.036, 0.030, 0.010))  # (the leather through the buckle)
hip = ring(0.975, 0.062, start=math.radians(-62), end=math.radians(-62), count=1)[0]
block("Pouch", hip, (0.075, 0.085, 0.050))
block("Belt", hip + Vector((0, 0.035, 0.0)), (0.080, 0.024, 0.056))  # its flap

# the tunic's sleeves to the elbow, a navy cuff at their end
for arm, fore, shoulder in (("LeftArm", "LeftForeArm", "LeftShoulder"), ("RightArm", "RightForeArm", "RightShoulder")):
    a, b = body.at[arm], body.at[fore]
    bones = {body.bones.index(arm), body.bones.index(shoulder), 3}
    def sleeve_ring(t, extra, a=a, b=b, bones=bones):
        pts = []
        for k in range(10):
            ang = math.tau * k / 10
            r, here, axis, side, up = body.reach_round(a, b, t, ang, bones)
            pts.append(here + (side * math.sin(ang) + up * math.cos(ang)) * (max(r, 0.045) + extra))
        return pts
    def from_arm(m, a=a.copy(), b=b.copy()):
        d = (b - a).normalized()
        return a + d * (m - a).dot(d)
    ring_loft(g, "Tunic", [sleeve_ring(t, 0.024) for t in (-0.20, 0.05, 0.35, 0.62, 0.80)], from_arm)  # (looser: at 0.012 the skin came through, the posed proof showed)
    ring_loft(g, "Cuffs", [sleeve_ring(t, 0.032) for t in (0.76, 0.84, 0.90)], from_arm)

def skirt_on_hips(part, p, w):
    # the skirt below the belt hangs from the hips: mostly the pelvis's, a little of the thighs' bend (wholly the
    # thighs', its hem went round the knees in a stride, the posed proof showed)
    if p.y >= 1.02:
        return w
    return lean_to(w, 0, min(1.0, (1.02 - p.y) / 0.10) * 0.80)

# its parts' looks (the painting's colours, and each part's gloss and metal in the game)
looks = {"Wool": material("IoV_VestWool", (0.17, 0.21, 0.34), 0.92),
         "Tunic": material("IoV_VestTunic", (0.72, 0.68, 0.58), 0.95),
         "Trim": material("IoV_VestTrim", (0.38, 0.25, 0.14), 0.85),
         "Collar": material("IoV_VestCollar", (0.46, 0.40, 0.32), 1.0),
         "Lacing": material("IoV_VestLacing", (0.60, 0.52, 0.36), 1.0),
         "Belt": material("IoV_VestBelt", (0.30, 0.19, 0.10), 0.8),
         "Buckle": material("IoV_VestBuckle", (0.42, 0.41, 0.40), 0.5, 0.7),
         "Pouch": material("IoV_VestPouch", (0.40, 0.27, 0.15), 0.85),
         "Cuffs": material("IoV_VestCuffs", (0.17, 0.21, 0.34), 0.92)}
# made in Blender as worn (the player's space), painted (_paint.py: one picture for it all, the light from above
# the player's way: +y), and the worn skin written from it, each corner with its place on the picture
g.lay(looks, link, bmesh, Matrix.Identity(4))
from _paint import paint
paint(out, "seafarervest", 1024, up=(0.0, 1.0, 0.0))
g.write_objects(out, "seafarervest", body, [o for o in scene().objects if o.type == "MESH"], adjust=skirt_on_hips)

# ---- on the ground: the vest itself, lying on its back (its front up), both sides of its cloth drawn (worn, only
# the outside shows; lying, the inside does too; a folded one read as a box with rings on it) ----
for ob in [o for o in scene().objects if o.type == "MESH"]:
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    inside = bmesh.ops.duplicate(bm, geom=bm.faces[:])
    faces = [f for f in inside["geom"] if isinstance(f, bmesh.types.BMFace)]
    bmesh.ops.reverse_faces(bm, faces=faces)
    for f in faces:
        for v in f.verts:
            v.co -= f.normal * 0.0015  # (a hair inside, so the two never fight)
    bm.to_mesh(ob.data)
    bm.free()
meshes = [o for o in scene().objects if o.type == "MESH"]
low = min(v.co.z for o in meshes for v in o.data.vertices)
mid = sum((v.co for o in meshes for v in o.data.vertices), Vector()) / sum(len(o.data.vertices) for o in meshes)
for o in meshes:
    for v in o.data.vertices:
        v.co = Vector((v.co.x - mid.x, v.co.y - mid.y, v.co.z - low))
export(out, "seafarervest", icon_from=(0.0, -0.30, 0.95), icon_roll=0.0, length=0.62, painted=True, turn_outwards=False)
pictures(out, "seafarervest", (0.0, 0.0, 0.1), 0.8)
