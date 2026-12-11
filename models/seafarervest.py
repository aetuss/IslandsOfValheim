# The Seafarer's Vest: a navy wool vest cut close, a V of sailcloth shirt at its front with gold buttons by it,
# the shirt's short sleeves, a leather belt with an iron buckle. Worn, it bends with the body (made on the game's
# skeleton: _garment.py); on the ground it lies on its back.
#   blender --background --factory-startup --python models/seafarervest.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()

TORSO = {0, 1, 2, 3, 4, 7, 26, 45, 49}  # (the hips' and thighs' tops too: at the waist the body's points are theirs)
SIDES = 24
ANGLES = [math.tau * i / SIDES for i in range(SIDES)]  # 0: the face's way (+z), going to +x

def centre_z(y):
    zs = [p.z for i, p in enumerate(body.points) if abs(p.y - y) < 0.04 and body.bone(i) in TORSO]
    return (min(zs) + max(zs)) / 2 if zs else -0.03

ARMS = {8, 27}

def ring(y, out_by, bones=TORSO):
    zc = centre_z(y)
    reach = []
    for a in ANGLES:
        # the torso's surface, or the arms' where it is close by (by the armpits and shoulder blades the body's
        # surface is the arms': without it the vest went in under it there and skin showed), not the arms themselves
        torso = body.reach((0.0, zc), y, a, bones)
        near = body.reach((0.0, zc), y, a, set(bones) | ARMS)
        reach.append(near if near <= torso + 0.05 else torso)
    # an empty way (under the arms from 1.38 up the body's surface is all the arms'): bridged straight between the
    # nearest measured ways on either side (a single neighbour's mean left the vest inside the body, skin showing)
    have = [i for i in range(SIDES) if reach[i] > 0]
    if have:
        for i in range(SIDES):
            if reach[i] > 0:
                continue
            back = next(k for k in range(1, SIDES) if reach[(i - k) % SIDES] > 0)
            ahead = next(k for k in range(1, SIDES) if reach[(i + k) % SIDES] > 0)
            ra, rb = reach[(i - back) % SIDES], reach[(i + ahead) % SIDES]
            reach[i] = ra + (rb - ra) * back / (back + ahead)
    else:
        reach = [0.12] * SIDES
    return [Vector((math.sin(a) * (r + out_by), y, zc + math.cos(a) * (r + out_by))) for a, r in zip(ANGLES, reach)], zc

def from_spine(m):
    return Vector((0.0, m.y, centre_z(m.y)))

# the vest: rings from the belt up to under the arms, then over the shoulders to the neck
levels = [1.00, 1.08, 1.17, 1.26, 1.35, 1.43, 1.50, 1.545, 1.585]
rings = [ring(y, 0.018)[0] for y in levels]
# over the shoulders to the neck: the body's own reach there (the trapezius is broad), a little out
neck_y = 1.625
rings.append(ring(neck_y, 0.014, {2, 3, 4, 7, 26})[0])

def v_half(y):
    # the V at its front: none below 1.30, opening to about 40 degrees at the neck
    return 0.0 if y < 1.30 else math.radians(40) * min(1.0, (y - 1.30) / (neck_y - 1.30))

for r0, r1 in zip(rings, rings[1:]):
    for i in range(SIDES):
        j = (i + 1) % SIDES
        mid = (r0[i] + r0[j] + r1[i] + r1[j]) / 4
        a = math.atan2(mid.x, mid.z - centre_z(mid.y))
        part = "Shirt" if abs(a) < v_half(mid.y) else "Wool"
        g.quad(part, r0[i], r0[j], r1[j], r1[i], from_spine)

# its buttons, three down the left of the V
for y in (1.36, 1.42, 1.48):
    r, zc = ring(y, 0.022)
    a = v_half(y) + math.radians(9)
    p = r[int(round(a / (math.tau / SIDES))) % SIDES].copy()
    s = 0.011
    c = [p + Vector((dx, dy, dz)) for dx in (-s, s) for dy in (-s, s) for dz in (-0.004, 0.006)]
    from_c = lambda m, p=p: p
    for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        g.quad("Buttons", *[c[k] for k in f], from_c)

# the belt: a band round the waist, a little out from the vest, and its buckle at the front
low, zc0 = ring(0.995, 0.030)
high, zc1 = ring(1.050, 0.030)
ring_loft(g, "Belt", [low, high], from_spine)
by, bz = 1.0225, max(p.z for p in low + high) + 0.004
c = [Vector((dx, by + dy, bz + dz)) for dx in (-0.032, 0.032) for dy in (-0.028, 0.028) for dz in (-0.006, 0.008)]
for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
    g.quad("Buckle", *[c[k] for k in f], lambda m: Vector((0.0, by, bz - 0.02)))

# the shirt's short sleeves, from inside the shoulder down half the upper arm
for arm, fore, shoulder in (("LeftArm", "LeftForeArm", "LeftShoulder"), ("RightArm", "RightForeArm", "RightShoulder")):
    a, b = body.at[arm], body.at[fore]
    bones = {body.bones.index(arm), body.bones.index(shoulder)}
    sleeve = []
    for t in (-0.25, 0.0, 0.22, 0.42):
        pts = []
        for k in range(8):
            ang = math.tau * k / 8
            r, here, axis, side, up = body.reach_round(a, b, t, ang, bones)
            r = max(r, 0.045) + 0.014
            pts.append(here + (side * math.sin(ang) + up * math.cos(ang)) * r)
        sleeve.append(pts)
    axis_a, axis_b = a.copy(), b.copy()
    def from_arm(m, a=axis_a, b=axis_b):
        d = (b - a).normalized()
        return a + d * (m - a).dot(d)
    ring_loft(g, "Sleeves", sleeve, from_arm)

g.write(out, "seafarervest", body)

# on the ground: the same, lying on its back (the player's front up)
looks = {"Wool": material("IoV_VestWool", (0.14, 0.17, 0.30), 0.92),
         "Shirt": material("IoV_VestShirt", (0.86, 0.82, 0.70), 0.95),
         "Sleeves": material("IoV_VestSleeves", (0.86, 0.82, 0.70), 0.95),
         "Buttons": material("IoV_VestButtons", (0.86, 0.66, 0.26), 0.45, 0.7),
         "Belt": material("IoV_VestBelt", (0.36, 0.22, 0.12), 0.8),
         "Buckle": material("IoV_VestBuckle", (0.40, 0.39, 0.38), 0.5, 0.7)}
g.lay(looks, link, bmesh, Matrix.Identity(4))
low_z = min(v.co.z for ob in scene().objects if ob.type == "MESH" for v in ob.data.vertices)
mid_y = sum(v.co.y for ob in scene().objects if ob.type == "MESH" for v in ob.data.vertices) / max(1, sum(len(ob.data.vertices) for ob in scene().objects if ob.type == "MESH"))
for ob in scene().objects:
    if ob.type == "MESH":
        for v in ob.data.vertices:
            v.co.z -= low_z
            v.co.y -= mid_y
export(out, "seafarervest", icon_from=(0.0, -0.35, 0.95), icon_roll=0.0, length=0.55)
pictures(out, "seafarervest", (0.0, 0.0, 0.1), 0.7)
