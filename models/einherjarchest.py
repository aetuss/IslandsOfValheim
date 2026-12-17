# The Einherjar's Hauberk (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a shirt of steel scales
# over mail, to the belt, and below it six tabs of scale edged in gilt to mid-thigh; a standing collar of red wool;
# three steel lames on each shoulder, their edges gilt; mail sleeves past the elbow, under steel vambraces on the forearms;
# a broad leather belt with a gilt wolf's head at its buckle and its end hanging; two gilt rings on the breast (where
# the cape is pinned, when it's worn). Made on the game's skeleton as the Seafarer's vest is (_garment.py, _tailor.py),
# painted (_paint.py); on the ground, folded with its belt round it.
#   blender --background --factory-startup --python models/einherjarchest.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body, Garment, ring_loft, lean_to
from _tailor import Tailor, skirt
from _gear import proof
import bmesh
from mathutils import Vector, Matrix

out = begin()
body = Body()
g = Garment()
t = Tailor(body, g)

NECKBONES = {2, 3, 4, 7, 26}
TOP, NECK, BELT = 1.585, 1.628, 1.015
N = 18

# the mail under it all, seen at the sides between the tabs and at the collar: a shirt to the belt
ring_loft(g, "Mail", [t.ring(y, 0.020, count=N) for y in (1.00, 1.12, 1.26, 1.38, 1.48, TOP)], t.from_spine)
# the scale shirt over it, a little further out (scales stand off the mail)
levels = [0.995, 1.08, 1.17, 1.26, 1.35, 1.43, 1.50, 1.545, TOP]
scales = [t.ring(y, 0.036, count=N) for y in levels]
ring_loft(g, "Scales", scales, t.from_spine)
# its edge at the neck gilt, and a standing collar of red wool inside it
t.trim(scales[-1] + [scales[-1][0]], "Gold", r=0.009, sides=5)
low = t.ring(TOP - 0.010, 0.046, count=N, bones=NECKBONES)
high = t.ring(NECK + 0.004, 0.034, count=N, bones=NECKBONES)
crown = t.ring(NECK + 0.026, 0.022, count=N, bones={3, 4, 7, 26})
ring_loft(g, "Collar", [low, high, crown], t.from_spine)

# six tabs below the belt, scale, edged in gilt, a little apart, flaring a little (as the vest's)
for k in range(6):
    centre = math.radians(30 + 60 * k)
    a0, a1 = centre - math.radians(28), centre + math.radians(28)
    rows = skirt(t.ring, t.centre_z, (1.00, 0.93, 0.86, 0.79), lambda y: 0.044 + (1.0 - y) * 0.24, a0, a1, 4)
    ring_loft(g, "Tabs", rows, t.from_spine, closed=False)
    t.trim([r[0] for r in rows] + list(rows[-1]) + [r[-1] for r in reversed(rows)], "Gold", r=0.0075)

# the belt over it all: broad, its buckle a gilt wolf's head, its end hanging down the front
ring_loft(g, "Belt", [t.ring(0.975, 0.050, count=N), t.ring(1.055, 0.048, count=N)], t.from_spine)
front = t.ring(BELT, 0.056, start=0.0, end=0.0, count=1)[0]
t.block("Gold", front + Vector((0, 0.002, 0.010)), (0.105, 0.090, 0.022))  # (half again: a square with a V at 0.072, Fable's eighth review)
t.block("Belt", front + Vector((0.050, -0.090, 0.006)), (0.040, 0.130, 0.010))
t.block("Gold", front + Vector((0.050, -0.160, 0.008)), (0.044, 0.022, 0.012))
# the two gilt rings on the breast (chunky: a ring the size of a palm, as the concept)
for side in (-1, 1):
    at = t.ring(1.505, 0.042, start=side * math.radians(34), end=side * math.radians(34), count=1)[0]
    pts = [at + Vector((math.cos(math.tau * i / 10) * 0.026, math.sin(math.tau * i / 10) * 0.026, 0.006)) for i in range(11)]
    t.trim(pts, "Gold", r=0.0075, sides=5)

# the arms: mail sleeves to the elbow; three steel lames on each shoulder, gilt at their edges; steel vambraces
for arm, fore, hand, shoulder in (("LeftArm", "LeftForeArm", "LeftHand", "LeftShoulder"), ("RightArm", "RightForeArm", "RightHand", "RightShoulder")):
    a, b = body.at[arm], body.at[fore]
    bones = {body.bones.index(arm), body.bones.index(shoulder), body.bones.index(fore), 3}  # (the elbow's skin is the forearm's too)
    axis = (b - a).normalized()
    upv = Vector((0, 1, 0)) - axis * axis.y
    upv.normalize()
    sidev = axis.cross(upv).normalized()
    def around(tt, ang, extra, a=a, b=b, upv=upv, sidev=sidev, bones=bones):
        here = a + (b - a) * tt
        d = upv * math.cos(ang) + sidev * math.sin(ang)
        r = body.outermost(here, d, bones, far=0.5)
        return here + d * (max(r, 0.045) + extra)
    def from_arm(m, a=a.copy(), b=b.copy()):
        d = (b - a).normalized()
        return a + d * (m - a).dot(d)
    # (through the elbow and on under the vambrace, as the Raven's sleeves: ended at the elbow, the bare elbow showed
    # and the icon, drawn without the body, had the vambraces float apart from the hauberk, the user's roadmap, 2.4.1)
    ring_loft(g, "Mail", [[around(tt, math.tau * k / 10, 0.022) for k in range(10)] for tt in (-0.20, 0.05, 0.35, 0.62, 0.85, 1.02)], from_arm)
    # (the lames over each other from the top down, the lowest the smallest; their edges gilt)
    for (t0, t1, extra) in ((-0.38, -0.10, 0.064), (-0.20, 0.08, 0.056), (-0.02, 0.24, 0.048)):
        lame = [[around(tt, math.radians(-112 + 224 * k / 8), extra + 0.012 * (1 - abs(k - 4) / 4)) for k in range(9)] for tt in (t0, (t0 + t1) / 2, t1)]
        ring_loft(g, "Plates", lame, from_arm, closed=False)
        t.trim(list(reversed(lame[-1])), "Gold", r=0.0065)
    # the vambrace round the forearm, its two ends rolled and gilt
    fa, fb = body.at[fore], body.at[hand]
    fbones = {body.bones.index(fore), body.bones.index(arm), body.bones.index(hand)}
    fax = (fb - fa).normalized()
    fup = Vector((0, 1, 0)) - fax * fax.y
    fup.normalize()
    fside = fax.cross(fup).normalized()
    def fore_around(tt, ang, extra, fa=fa, fb=fb, fup=fup, fside=fside, fbones=fbones):
        here = fa + (fb - fa) * tt
        d = fup * math.cos(ang) + fside * math.sin(ang)
        r = body.outermost(here, d, fbones, far=0.4)
        return here + d * (max(r, 0.035) + extra)
    def from_fore(m, fa=fa.copy(), fb=fb.copy()):
        d = (fb - fa).normalized()
        return fa + d * (m - fa).dot(d)
    ring_loft(g, "Mail", [[fore_around(tt, math.tau * k / 10, e) for k in range(10)] for tt, e in ((-0.08, 0.022), (0.12, 0.019), (0.32, 0.014))], from_fore)
    brace = [[fore_around(tt, math.tau * k / 10, e) for k in range(10)] for tt, e in ((0.24, 0.020), (0.30, 0.024), (0.55, 0.024), (0.80, 0.021), (0.86, 0.018))]
    ring_loft(g, "Vambrace", brace, from_fore)
    t.trim(brace[1] + [brace[1][0]], "Vambrace", r=0.006)  # (rolled steel, not gilt: the concept has none there, Fable's eighth review)
    t.trim(brace[3] + [brace[3][0]], "Vambrace", r=0.006)

NECK_ONLY = {2, 3, 4, 7, 26}
def hauberk_on_body(part, p, w):
    # the collar: the neck's, the chest's and the shoulders' alone (as the vest's: never the head's or the jaw's)
    if p.y > 1.45 and part in ("Collar", "Scales", "Mail", "Gold") and abs(p.x) < 0.16:
        sums = {}
        for bn, x in body.weights_at(p, bones=NECK_ONLY):
            if x > 0:
                bn = 4 if bn in (5, 6) else bn
                sums[bn] = sums.get(bn, 0.0) + x
        best = sorted(sums.items(), key=lambda kv: -kv[1])[:4]
        total = sum(x for bn, x in best) or 1.0
        best = [(bn, x / total) for bn, x in best]
        return best + [(0, 0.0)] * (4 - len(best))
    # the belt's hanging end and what hangs below the belt follow the hips, the thighs only a little, and each tab only
    # its own side's thigh (the front tabs took both thighs' and crumpled in a stride, Fable's eighth review)
    if p.y >= 1.02:
        return w
    return lean_to(own_thigh(p, w), 0, min(1.0, (1.02 - p.y) / 0.10) * 0.80)

def own_thigh(p, w):
    # the nearest tab's middle round the body decides the side (the left leg is at -x)
    a = math.atan2(p.x, p.z - t.centre_z(p.y))
    centres = [math.radians(30 + 60 * k) for k in range(6)]
    c = min(centres, key=lambda c: abs(math.atan2(math.sin(a - c), math.cos(a - c))))
    left = math.sin(c) < 0
    return body.weights_at(p, bones={0, 1, 45, 46} if left else {0, 1, 49, 50})

# (neutral and little of a mirror: a blue base and the sky mirrored in it made the steel sky-blue, Fable's eighth review)
STEEL = (0.36, 0.36, 0.37)  # (0.44 went white in a sun from the front, the third tour)
looks = {"Scales": material("IoV_EinherjarScalesSteel", STEEL, 0.70, 0.25),
         "Tabs": material("IoV_EinherjarTabsSteel", STEEL, 0.70, 0.25),
         "Plates": material("IoV_EinherjarPlatesSteel", (0.35, 0.35, 0.36), 0.70, 0.25),
         "Vambrace": material("IoV_EinherjarVambraceSteel", (0.35, 0.35, 0.36), 0.70, 0.25),
         "Mail": material("IoV_EinherjarMailIron", (0.30, 0.30, 0.31), 0.70, 0.25),
         "Gold": material("IoV_EinherjarGold", (0.60, 0.49, 0.31), 0.50, 0.5),
         "Collar": material("IoV_EinherjarCollarWool", (0.46, 0.18, 0.14), 0.95),
         "Belt": material("IoV_EinherjarBeltLeather", (0.32, 0.21, 0.13), 0.80)}

g.lay(looks, link, bmesh, Matrix.Identity(4))
worn = [o for o in scene().objects if o.type == "MESH"]

# ---- on the ground: the hauberk folded in two, a shoulder's lames on top, the belt buckled round it, the two
# vambraces beside it (made apart, far off) ----
G = Vector((4.0, 0.0, 0.0))
link("Scales", merge([slab(G + Vector((0, 0, 0.000)), 0.40, 0.31, 0.036, sag=0.02), slab(G + Vector((0.01, 0.005, 0.036)), 0.37, 0.29, 0.034, sag=0.02)]), looks["Scales"])
link("Mail", slab(G + Vector((-0.02, -0.01, 0.024)), 0.41, 0.315, 0.012), looks["Mail"])
link("Tabs", slab(G + Vector((0.0, -0.145, 0.004)), 0.38, 0.09, 0.020), looks["Tabs"])
link("Collar", tube([tuple(G + Vector((-0.15 + 0.30 * i / 8, 0.125, 0.080 + 0.004 * math.sin(i * 1.3)))) for i in range(9)], 0.020, 7), looks["Collar"])
lames = []
for k in range(3):
    lames.append(slab(G + Vector((-0.06 + 0.035 * k, 0.02 - 0.03 * k, 0.074 + 0.012 * (2 - k))), 0.16 - 0.02 * k, 0.11 - 0.012 * k, 0.012, sag=-0.03))
link("Plates", merge(lames), looks["Plates"])
belt = [tuple(G + Vector((0.10 + 0.012 * math.sin(TAU * i / 12), 0.175 * math.cos(TAU * i / 12), 0.038 + 0.042 * math.sin(TAU * i / 12)))) for i in range(12)]
link("Belt", flat_tube(belt, 0.026, normal=(1.0, 0.0, 0.0), sides=4, closed=True), looks["Belt"])
link("Gold", merge([box(tuple(G + Vector((0.10, -0.02, 0.084))), (0.066, 0.058, 0.018)), tube([tuple(G + Vector((-0.10 + 0.026 * math.cos(TAU * i / 10), -0.07 + 0.026 * math.sin(TAU * i / 10), 0.074))) for i in range(10)], 0.0075, 5, closed=True)]), looks["Gold"])
link("Vambrace", merge([roll(G + Vector((side * 0.0, 0.0, 0.0)) + Vector((0.0, -0.27 - 0.075 * k, 0.0)), 0.20, 0.034, sides=10) for k, side in enumerate((0, 0))]), looks["Vambrace"])
ground = [o for o in scene().objects if o.type == "MESH" and o not in worn]
smooth_shading()
from _paint import paint

# painted: the scales in rows (each row a line of little arcs, the light of each scale's top caught), the mail's
# rows, the lames' rivets, the vambraces' rivets and their middle ridge, the wolf's head on the buckle, the steel
# lighter on top and darker low, the belt's stitching
marks = []
def scale_rows(part, y0, y1, step, out_by, start=0.0, end=math.tau, across=36):
    # each row of scales a line of little arcs hanging from it (each scale's round foot), every other row half a
    # scale over; one ring measured a row (each point measured alone took minutes)
    rows = []
    y, k = y1, 0
    per = 4  # (each segment of a stroke is painted over the whole picture: six a scale took twelve minutes)
    while y > y0:
        ring_pts = t.ring(y, out_by, start=start, end=end, count=across * per)
        pts = []
        for i, p in enumerate(ring_pts):
            phase = (i / per + (0.5 if k % 2 else 0.0)) % 1.0
            pts.append(tuple(p + Vector((0, -0.020 * math.sin(phase * math.pi), 0))))
        rows.append(stroke(pts, 0.0040, (0.24, 0.24, 0.25), part=part, depth=0.03))
        # (and the next row's top caught light just under it: taller scales, each lit at its lip; at the old pitch they
        # read as knitting or waves, Fable's eighth review)
        rows.append(stroke([(x, y - 0.006, z) for (x, y, z) in pts], 0.0030, (0.48, 0.48, 0.48), part=part, depth=0.03, outline=False))
        y -= step
        k += 1
    return rows
marks += scale_rows("Scales", 1.00, TOP - 0.02, 0.045, 0.036)
for k in range(6):
    centre = math.radians(30 + 60 * k)
    marks += scale_rows("Tabs", 0.80, 0.985, 0.045, 0.044 + 0.05, start=centre - math.radians(26), end=centre + math.radians(26), across=5)
for y in [1.02 + 0.025 * i for i in range(23)]:
    marks.append(stroke([tuple(p) for p in t.ring(y, 0.020, count=36)], 0.0035, (0.30, 0.30, 0.31), part="Mail", depth=0.03))
marks.append(band((0, 1, 0), 1.30, 1.62, (0.56, 0.57, 0.58), 0.30, part="Scales", facing=(0, 1, 0), facing_min=0.1))
marks.append(band((0, 1, 0), 1.30, 1.70, (0.46, 0.46, 0.46), 0.35, part="Plates", facing=(0, 1, 0), facing_min=0.2))
# (a wolf's head: two ears up, the cheeks, a pointed muzzle, the brow, the eyes and the nose's ridge)
wolf = [[(-0.9, 0.95), (-0.55, 0.5), (-0.75, 0.05), (0.0, -0.95), (0.75, 0.05), (0.55, 0.5), (0.9, 0.95)],
        [(-0.9, 0.95), (-0.35, 0.55), (0.35, 0.55), (0.9, 0.95)], [(-0.4, 0.15), (-0.18, 0.2)], [(0.18, 0.2), (0.4, 0.15)], [(0.0, 0.35), (0.0, -0.75)]]
marks += glyph(tuple(front + Vector((0, 0.002, 0.022))), (1, 0, 0), (0, 1, 0), wolf, 0.042, 0.0045, (0.36, 0.27, 0.14), part="Gold", facing=(0, 0, 1))
marks.append(stroke([tuple(p) for p in t.ring(0.982, 0.051, count=36)], 0.0030, (0.50, 0.40, 0.27), part="Belt", depth=0.02))
marks.append(stroke([tuple(p) for p in t.ring(1.048, 0.049, count=36)], 0.0030, (0.50, 0.40, 0.27), part="Belt", depth=0.02))
paint(out, "einherjarchest", 512, up=(0.0, 1.0, 0.0), marks=marks, grain=0.4, shine=True)
g.write_objects(out, "einherjarchest", body, worn, adjust=hauberk_on_body)

proof(body, "chest", ground, (("front", (0.0, 1.25, 4.0), (0.0, 1.25, 0.0)), ("back", (0.0, 1.25, -4.0), (0.0, 1.25, 0.0)), ("three", (2.6, 1.6, 3.0), (0.0, 1.25, 0.0))), 1.25, (700, 900))

export_icon_shape(out, "einherjarchest", worn)
for o in worn:
    bpy.data.objects.remove(o)
for o in ground:
    o.hide_render = False
    o.name = o.name.split(".")[0]
    for v in o.data.vertices:
        v.co -= G
export(out, "einherjarchest", icon_from=(0.30, -1.0, 0.12), icon_roll=0.0, length=0.48, painted=True)
pictures(out, "einherjarchest", (0.0, 0.0, 0.05), 0.5)
