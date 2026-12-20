# The eagle pillar's climb and nest (3.0.0's islets: the Meadows "eagle pillar", the idea list's sixth: a lone sheer
# stone pillar out of the sea, a great nest on its top; the climb to it, and in the nest what the birds have gathered).
# The pillar is the game's own rock (HeathRockPillar, scaled 0.7, 0.55, 0.7 on Isle_Meadows_2); its faces were measured
# in the game (the isle tour's probe: models/data/eaglepillar_probe.tsv, how far out the rock is every 5 degrees and
# every half metre up, and its top's heights), and everything here is fitted to them:
#   - a walkway of planks pegged to the rock, wound a little over once round it from the foot to the summit at about
#     30 degrees, the egg-gatherers' way up: two stringers, the planks across them as steps, struts down into the rock,
#     posts and two ropes along its outer edge;
#   - the nest on the summit's flattest part: a thick ring of laid sticks, its inside floored with straw and down, three
#     great eggs.
# What you walk on and bump into, never drawn (the isles' props, src/IsletIsles.cs): Walk_col (the walkway's ramp),
# Rail_col (its railing, so nobody steps off by mistake), NestFloor_col, NestRim_col.
# Made in the isle's own space, its pillar's axis at 0, heights over the sea: the game's x, up and z are Blender's -x, z
# and -y here (the rowboat's lesson: Blender's +y comes out as the game's -z).
#   blender --background --factory-startup --python models/eaglepillar.py -- <out folder>
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()
rnd = random.Random(4242)

def U(ux, uy, uz):
    return (-ux, -uz, uy)

# ---- the measured rock
face, top = {}, {}
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "eaglepillar_probe.tsv")) as fh:
    for line in fh:
        p = line.rstrip("\n").split("\t")
        if p[0] == "face":
            face[(round(float(p[1]) * 2), int(p[2]))] = float(p[3])
        elif p[0] == "top":
            top[(round(float(p[1]) * 2), round(float(p[2]) * 2))] = float(p[3])
HMAX = max(k[0] for k in face) / 2.0

def face_r(h, a):
    # the rock's distance out at height h, angle a (degrees from +z towards +x), 0 above it
    h = max(0.0, min(HMAX, h))
    a = a % 360.0
    h0, a0 = int(math.floor(h * 2)), int(math.floor(a / 5.0)) * 5
    th, ta = h * 2 - h0, (a - a0) / 5.0
    def f(hi, ai):
        return face.get((min(hi, int(HMAX * 2)), ai % 360), 0.0)
    return (f(h0, a0) * (1 - th) * (1 - ta) + f(h0 + 1, a0) * th * (1 - ta) + f(h0, a0 + 5) * (1 - th) * ta + f(h0 + 1, a0 + 5) * th * ta)

def outline(h, a):
    # the rock's outline for the walkway: its face at h, and over the summit's edge (it ends from 20 m up) its face at
    # 19.5 m still, so the walkway goes on round it at the summit's edge (above the rock the face is 0, and the first
    # walkway turned in there over the summit, under the nest, tours 12-14)
    return face_r(h, a) if h <= 19.5 else max(face_r(h, a), face_r(19.5, a))

def top_h(x, z):
    k = (round(x * 2), round(z * 2))
    return top.get(k, float("nan"))

def polar(a, r):
    return (r * math.sin(math.radians(a)), r * math.cos(math.radians(a)))

# ---- the nest's place: the summit's flattest 4 m (the probe: the south-west top, 22.5 to 24.1)
best = None
for cx2 in range(-8, 9):
    for cz2 in range(-8, 9):
        cx, cz = cx2 / 2.0, cz2 / 2.0
        hs = [top_h(cx + dx / 2.0, cz + dz / 2.0) for dx in range(-3, 4) for dz in range(-3, 4) if dx * dx + dz * dz <= 9]
        if any(math.isnan(v) for v in hs):
            continue
        score = max(hs) - min(hs) - 0.15 * sum(hs) / len(hs)
        if best is None or score < best[0]:
            best = (score, cx, cz, min(hs), max(hs), sum(hs) / len(hs))
_, NX, NZ, NLO, NHI, NMEAN = best
N_OUT, N_IN = 2.3, 1.55
FLOOR = NHI + 0.25                     # the nest's floor, level, a little over the highest rock under it
RIM = FLOOR + 0.55
print("IoV eagle: the nest at x %.1f z %.1f, the rock under it %.2f..%.2f; its floor %.2f, rim %.2f" % (NX, NZ, NLO, NHI, FLOOR, RIM))

# ---- the walkway's line: from the foot on the south-west, round by the west, north, east and south, and on to the
# west again, rising evenly; it stays clear of the rock by its measured faces (from its deck up to a head's height,
# the widest of them a little either side, smoothed), and ends beside the nest
A0, TURN = 200.0, 400.0   # (it ends 3.2 m from the nest's middle, at the rim's height: going on to 250 degrees it ran in under the nest's rim, 2.1 m from its middle and below it, and a walker struck it, the climb tests of tours 12-14)
H0, H1 = 1.7, RIM - 0.12   # (its foot a little under the ground there, 2 m on the islet's west ridge (the tour's grid): it rises out of it, no lip to stop a walker, the first climb test)
STEP = 2.5
CLEAR, WIDTH = 0.18, 1.3
samples = []
n = int(TURN / STEP)
for i in range(n + 1):
    t = i / n
    a = A0 + TURN * t
    h = H0 + (H1 - H0) * t
    need = max(outline(hh, a + da) for hh in (h - 0.3, h + 0.5, h + 1.2, h + 2.0) for da in (-7.5, -5.0, -2.5, 0.0, 2.5, 5.0, 7.5))
    samples.append([a, h, need + CLEAR, 0.0])
for _ in range(3):   # (its outer line smoothed: a moving widest, then a mean, so it bends gently)
    rs = [s[2] for s in samples]
    for i in range(len(samples)):
        win = rs[max(0, i - 2):i + 3]
        samples[i][2] = 0.5 * max(win) + 0.5 * sum(win) / len(win)
# its inner edge close along the rock at the deck (the first try kept it out with the outer line, and left gaps of a
# metre by the pillar's flat faces, to fall through), its width so between 0.9 and 2.2 m
for s in samples:
    a, h = s[0], s[1]
    s[3] = s[2] + WIDTH
    s[2] = max(outline(h + 0.15, a + da) for da in (-2.5, 0.0, 2.5)) + 0.12
rin = [s[2] for s in samples]
for i, s in enumerate(samples):
    win = rin[max(0, i - 1):i + 2]
    s[2] = max(sum(win) / len(win), outline(s[1] + 0.15, s[0]) + 0.06)
    s[2] = min(max(s[2], s[3] - 2.2), s[3] - 0.9)
gaps = [s[2] - face_r(s[1] + 0.15, s[0]) for s in samples if face_r(s[1] + 0.15, s[0]) > 0]
widths = [s[3] - s[2] for s in samples]
for i, s in enumerate(samples):
    fr = face_r(s[1] + 0.15, s[0])
    if fr > 0 and s[2] - fr > 0.4:
        print("IoV eagle: off the rock %.2f at sample %d, angle %.0f, height %.1f (rock %.2f)" % (s[2] - fr, i, s[0] % 360, s[1], fr))
print("IoV eagle: the walkway %d samples, %.1f m long; its inner edge %.2f..%.2f off the rock; %.2f..%.2f wide" % (len(samples), sum(math.hypot(math.radians(STEP) * (s[2] + s[3]) / 2, (H1 - H0) / n) for s in samples), min(gaps), max(gaps), min(widths), max(widths)))

for i in range(len(samples) - 40, len(samples), 2):
    a, h, ri, ro = samples[i]
    xi, zi = polar(a, ri); xc, zc = polar(a, (ri + ro) / 2)
    print("IoV eagle: near the nest: sample %d angle %.0f h %.2f; inner edge %.2f, middle %.2f from the nest's middle (rim %.2f, floor %.2f)" % (i, a % 360, h, math.hypot(xi - NX, zi - NZ), math.hypot(xc - NX, zc - NZ), RIM, FLOOR))

def W(i):
    return samples[i][3] - samples[i][2]

def at(i, off, dy=0.0):
    # a point on the walkway at sample i, off metres out from its inner edge, dy over its deck: in Blender's space
    a, h, r = samples[i][0], samples[i][1], samples[i][2]
    x, z = polar(a, r + off)
    return U(x, h + dy, z)
# the deck: planks across, level each (steps), on two stringers
planks, frame = [], []
L_STEP = 0.32
dist = 0.0
plank_at = []
for i in range(1, len(samples)):
    a0, h0, r0 = samples[i - 1][:3]
    a1, h1, r1 = samples[i][:3]
    seg = math.hypot(math.radians(a1 - a0) * (r0 + W(i) / 2), h1 - h0)
    dist += seg
    while dist >= L_STEP:
        dist -= L_STEP
        plank_at.append(i)
for k, i in enumerate(plank_at):
    a, h, r = samples[i][:3]
    mid = r + W(i) / 2
    x, z = polar(a, mid)
    w = 0.26 + rnd.uniform(-0.03, 0.02)
    pb = box(U(x, h - 0.03 + rnd.uniform(-0.015, 0.015), z), (W(i) + rnd.uniform(-0.05, 0.08), w, 0.06))
    # box() turns about Blender's up; the radius in Blender's space points along (-sin a, -cos a)
    ang = math.atan2(-math.cos(math.radians(a)), -math.sin(math.radians(a))) + rnd.uniform(-0.04, 0.04)
    c, s_ = math.cos(ang), math.sin(ang)
    cx, cy, _ = U(x, 0, z)
    for v in pb.verts:
        dx, dy = v.co.x - cx, v.co.y - cy
        v.co.x, v.co.y = cx + dx * c - dy * s_, cy + dx * s_ + dy * c
    planks.append(pb)
frame.append(tube([at(i, 0.08, -0.12) for i in range(len(samples))], 0.07, 6))
frame.append(tube([at(i, W(i) - 0.08, -0.12) for i in range(len(samples))], 0.07, 6))
# struts: from under the outer stringer down and in, into the rock, every ~2.4 m
for i in range(0, len(samples), 8):
    a, h, r = samples[i][:3]
    lo = h - 1.7
    if lo < 0.4:
        continue
    rin = face_r(lo, a) - 0.25
    x0, z0 = polar(a, r + W(i) - 0.1)
    x1, z1 = polar(a, max(rin, 0.5))
    frame.append(tube([U(x0, h - 0.15, z0), U(x1, lo, z1)], 0.06, 6))
    xi, zi = polar(a, r - 0.35)
    frame.append(tube([U(xi, h - 0.12, zi), at(i, W(i) - 0.05, -0.12)], 0.055, 6))   # (the cross-bearer, its end in the rock)
# posts and ropes along the outer edge (the last two metres open, to step off to the nest)
posts, ropes = [], []
post_i = list(range(5, len(samples) - 4, 7)) + [len(samples) - 5]   # (its foot open: one comes on from the reef's side there too)
for i in post_i:
    b = at(i, W(i) - 0.06, -0.25)
    t_ = at(i, W(i) - 0.06, 1.15)
    posts.append(tube([b, t_], 0.055, 6))
for hgt in (0.55, 1.05):
    for j in range(len(post_i) - 1):
        i0, i1 = post_i[j], post_i[j + 1]
        pts = []
        for k in range(7):
            ii = i0 + (i1 - i0) * k / 6
            iA = int(math.floor(ii)); iB = min(iA + 1, len(samples) - 1); f = ii - iA
            pa, pb_ = at(iA, W(iA) - 0.06, hgt), at(iB, W(iB) - 0.06, hgt)
            sag = 0.07 * math.sin(math.pi * k / 6)
            pts.append(tuple(pa[m] * (1 - f) + pb_[m] * f - (sag if m == 2 else 0) for m in range(3)))
        ropes.append(tube(pts, 0.018, 4))

# the last steps, from the walkway's end up onto the nest's rim on its near side
a_end, h_end, r_end = samples[-1][:3]
ex, ez = polar(a_end, r_end + W(len(samples) - 1) / 2)
dx, dz = ex - NX, ez - NZ
d = math.hypot(dx, dz)
rx, rz = NX + dx / d * (N_OUT + 0.15), NZ + dz / d * (N_OUT + 0.15)
run = math.hypot(rx - ex, rz - ez)
rise = RIM - 0.05 - h_end
# (built as the walkway goes on, the user's choice, 2026-12-20: planks across with gaps between, the two stringers
# under its edges, posts and two ropes along both sides; it was a flat square of boards on legs, and read as a thing
# apart: "remove that ramp")
nb = max(3, int(round(run / 0.32)))
print("IoV eagle: the last flight %.2f m on, %.2f m up, %d planks" % (run, rise, nb))
last = []
ang = math.atan2(rz - ez, rx - ex)
bang = math.atan2(-(rz - ez), -(rx - ex))
pxn, pzn = -math.sin(ang), math.cos(ang)          # across it
BW = WIDTH
for k in range(nb):
    t = (k + 0.5) / nb
    px, pz = ex + (rx - ex) * t, ez + (rz - ez) * t
    ph = h_end + rise * t
    sb = box(U(px, ph - 0.03 + rnd.uniform(-0.012, 0.012), pz), (0.26 + rnd.uniform(-0.03, 0.02), BW + rnd.uniform(-0.05, 0.08), 0.06))
    c, s_ = math.cos(bang + rnd.uniform(-0.04, 0.04)), math.sin(bang + rnd.uniform(-0.04, 0.04))
    cx, cy, _ = U(px, 0, pz)
    for v in sb.verts:
        ddx, ddy = v.co.x - cx, v.co.y - cy
        v.co.x, v.co.y = cx + ddx * c - ddy * s_, cy + ddx * s_ + ddy * c
    last.append(sb)
for side in (-1, 1):
    ox, oz = pxn * side * (BW / 2 - 0.08), pzn * side * (BW / 2 - 0.08)
    frame.append(tube([U(ex + ox, h_end - 0.12, ez + oz), U(rx + ox, RIM - 0.17, rz + oz)], 0.07, 6))
    # its legs: a strut from each stringer's ends down into the rock under it
    for t in (0.2, 0.8):
        px, pz = ex + (rx - ex) * t + ox, ez + (rz - ez) * t + oz
        under = top_h(round(px * 2) / 2, round(pz * 2) / 2)
        if not math.isnan(under) and h_end - under > 0.3:
            frame.append(tube([U(px, h_end + rise * t - 0.15, pz), U(px - (rx - ex) * 0.15, under - 0.2, pz - (rz - ez) * 0.15)], 0.055, 6))
    # posts at its ends and two ropes between, as the walkway's railing (stopping short of the rim)
    ox, oz = pxn * side * (BW / 2 - 0.06), pzn * side * (BW / 2 - 0.06)
    p0 = (ex + ox, h_end, ez + oz)
    p1 = (ex + (rx - ex) * 0.85 + ox, h_end + rise * 0.85, ez + (rz - ez) * 0.85 + oz)
    for p_ in (p0, p1):
        posts.append(tube([U(p_[0], p_[1] - 0.25, p_[2]), U(p_[0], p_[1] + 1.15, p_[2])], 0.055, 6))
    for hgt in (0.55, 1.05):
        pts = []
        for k in range(7):
            t = k / 6
            pts.append(U(p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t + hgt - 0.06 * math.sin(math.pi * t), p0[2] + (p1[2] - p0[2]) * t))
        ropes.append(tube(pts, 0.018, 4))
planks.extend(last)

link("WoodPlanks", merge(planks), from_library("IoV_EagleWalkPlanks_wood", ((0.47, 0.37, 0.26), 0.9, 0.0)))
link("WoodFrame", merge(frame), from_library("IoV_EagleWalkFrame_wood", ((0.40, 0.31, 0.22), 0.9, 0.0)))
link("WoodPosts", merge(posts), from_library("IoV_EagleWalkPosts_wood", ((0.42, 0.33, 0.23), 0.9, 0.0)))
link("Ropes", merge(ropes), from_library("IoV_EagleWalkRope", ROPE))

# ---- the nest: sticks laid round in a thick ring, its inside floored, three eggs
sticks = []
# (thin, round and bent, many of them, a few forked: the first nest's were few, square and thick, and read as planks,
# the user, 2026-12-20: "the nest and the eggs look very bad")
for k in range(330):
    a = rnd.uniform(0, 360)
    r = rnd.uniform(N_IN + 0.02, N_OUT - 0.05)
    y = rnd.uniform(-0.4, RIM - FLOOR - 0.02)
    r += max(0.0, -y) * 0.3
    length = rnd.uniform(0.7, 1.7)
    span = math.degrees(length / max(r, 0.5)) * rnd.uniform(0.7, 1.0)
    tilt = rnd.uniform(-0.12, 0.12)
    pts = []
    for j in range(6):
        t = j / 5.0
        aa = a - span / 2 + span * t
        x, z = polar(aa, r + rnd.uniform(-0.05, 0.05) + 0.04 * math.sin(t * 3.0 + k))
        pts.append(U(NX + x, FLOOR + y + tilt * (t - 0.5) + rnd.uniform(-0.025, 0.025), NZ + z))
    sticks.append(tube(pts, rnd.uniform(0.014, 0.03), 5))
    if k % 9 == 0:   # a fork off it
        mid = pts[2]
        fx, fz = polar(a + rnd.uniform(-30, 30), 0.35)
        sticks.append(tube([mid, (mid[0] - fx, mid[1] - fz, mid[2] + rnd.uniform(-0.05, 0.08))], 0.012, 5))
# the heap under the ring, down to the rock
for k in range(90):
    a = rnd.uniform(0, 360)
    r0 = rnd.uniform(0.6, N_OUT + 0.1)
    x0, z0 = polar(a, r0)
    under = top_h(round((NX + x0) * 2) / 2, round((NZ + z0) * 2) / 2)
    if math.isnan(under):
        under = NLO
    y0 = under - 0.1
    y1 = FLOOR - 0.12
    if y1 - y0 < 0.1:
        continue
    a2 = a + rnd.uniform(-40, 40)
    x1, z1 = polar(a2, max(0.4, r0 - rnd.uniform(0.2, 0.7)))
    sticks.append(tube([U(NX + x0, y0, NZ + z0), U(NX + (x0 + x1) / 2 + rnd.uniform(-0.1, 0.1), (y0 + y1) / 2, NZ + (z0 + z1) / 2 + rnd.uniform(-0.1, 0.1)), U(NX + x1, y1, NZ + z1)], rnd.uniform(0.018, 0.035), 5))
# twigs and down strewn on the floor inside (the floor alone, bare, read as sand)
for k in range(70):
    a = rnd.uniform(0, 360)
    r = rnd.uniform(0.15, N_IN - 0.05)
    x0, z0 = polar(a, r)
    b_ = rnd.uniform(0, 360)
    ln = rnd.uniform(0.25, 0.6)
    dx_, dz_ = polar(b_, ln / 2)
    sticks.append(tube([U(NX + x0 - dx_, FLOOR + 0.05, NZ + z0 - dz_), U(NX + x0, FLOOR + 0.07, NZ + z0), U(NX + x0 + dx_, FLOOR + 0.05, NZ + z0 + dz_)], rnd.uniform(0.008, 0.016), 4))
link("WoodSticks", merge(sticks), from_library("IoV_EagleNestSticks_wood", ((0.38, 0.29, 0.20), 0.92, 0.0)))
floor = lathe([(0.0, FLOOR - 0.08), (N_IN + 0.15, FLOOR - 0.08), (N_IN + 0.2, FLOOR + 0.12), (N_IN * 0.75, FLOOR + 0.07), (N_IN * 0.4, FLOOR + 0.03), (0.0, FLOOR + 0.02)], 28, wobble=lambda a, z: 1.0 + 0.04 * math.sin(a * 7.0) + 0.03 * math.sin(a * 13.0 + 1.0))
for v in floor.verts:
    ux, uy, uz = v.co.x, v.co.z, v.co.y   # (the lathe: round Blender's up; its x, y are the game's x and -z mirrored)
    v.co = Vector(U(NX + ux, uy, NZ + uz))
bmesh.ops.recalc_face_normals(floor, faces=floor.faces)
link("Lining", floor, from_library("IoV_EagleNestLining_straw_herbs", ((0.50, 0.42, 0.27), 0.97, 0.0)))   # (a darker straw: the first, light, read as sand)
eggs = []
for k, (ea, er) in enumerate(((20, 1.05), (140, 1.08), (250, 1.02))):   # (by the ring: the sea chest stands in the middle)
    x, z = polar(ea, er)
    e = lathe([(0.0, 0.0), (0.07, 0.01), (0.13, 0.04), (0.18, 0.09), (0.205, 0.16), (0.21, 0.23), (0.2, 0.3), (0.17, 0.37), (0.12, 0.43), (0.06, 0.47), (0.0, 0.48)], 24)   # (smooth: the first, 14 round, was a faceted ball)
    tilt = rnd.uniform(-0.5, 0.5)
    for v in e.verts:
        vx, vy, vz = v.co
        # lying on its side
        lx, ly, lz = vz - 0.24, vy, vx + 0.2
        c, s_ = math.cos(math.radians(ea) + tilt), math.sin(math.radians(ea) + tilt)
        v.co = Vector(U(NX + x + lx * c - ly * s_, FLOOR + 0.02 + lz, NZ + z + lx * s_ + ly * c))
    bmesh.ops.recalc_face_normals(e, faces=e.faces)
    eggs.append(e)
link("Eggs", merge(eggs), from_library("IoV_EagleEggs_shell", ((0.60, 0.53, 0.42), 1.0, 0.0)))   # (a darker, warmer shell, no shine: pale ones took the sky's blue on their shaded side, the second look)   # (a warm cream, matt: the first, pale and glossy, showed sky-blue)

# ---- the jumping plank: from the nest's rim out over the deep water on the west-north-west (the user's choice: a leap
# into the sea from the top, 2026-12-20), two planks side by side on two bearers, battens across, braced to the rock
# below; it reaches 8.5 m out from the pillar's axis, past the walkway's outer edge (6.5 m at most) far below there
PLANK_A, PLANK_R, PLANK_W = 320.0, 8.5, 0.75   # (out of the nest's north-west side, straight away from it: the first try went
# from its west side towards the west-north-west and crossed the walkway's last metres at a walker's waist, tour 12)
PZ = RIM - 0.05
ux_, uz_ = polar(PLANK_A, 1.0)                      # along it
# how far along it its end is PLANK_R from the pillar's axis: |N + L u| = PLANK_R
bq = 2 * (NX * ux_ + NZ * uz_)
cq = NX * NX + NZ * NZ - PLANK_R * PLANK_R
LQ = (-bq + math.sqrt(bq * bq - 4 * cq)) / 2
tx, tz = NX + ux_ * LQ, NZ + uz_ * LQ
px0, pz0 = NX + ux_ * (N_IN + 0.35), NZ + uz_ * (N_IN + 0.35)   # it starts on the ring
plen = math.hypot(tx - px0, tz - pz0)
nx_, nz_ = -uz_, ux_                                # across it
pl, braces = [], []
for side in (-1, 1):
    ox, oz = nx_ * side * PLANK_W / 4, nz_ * side * PLANK_W / 4
    seg = box(U((px0 + tx) / 2 + ox, PZ - 0.04, (pz0 + tz) / 2 + oz), (plen, PLANK_W / 2 - 0.02, 0.08))
    ang_ = math.atan2(-uz_, -ux_)
    cc, ss = math.cos(ang_), math.sin(ang_)
    cx, cy, _ = U((px0 + tx) / 2 + ox, 0, (pz0 + tz) / 2 + oz)
    for v in seg.verts:
        ddx, ddy = v.co.x - cx, v.co.y - cy
        v.co.x, v.co.y = cx + ddx * cc - ddy * ss, cy + ddx * ss + ddy * cc
    pl.append(seg)
for side in (-1, 1):   # the bearers under it
    ox, oz = nx_ * side * PLANK_W * 0.32, nz_ * side * PLANK_W * 0.32
    braces.append(tube([U(px0 + ox, PZ - 0.16, pz0 + oz), U(tx - ux_ * 0.2 + ox, PZ - 0.16, tz - uz_ * 0.2 + oz)], 0.07, 6))
for k in range(1, 6):   # battens across, and braces from the outer ones down into the rock face
    t = k / 6
    bx, bz = px0 + (tx - px0) * t, pz0 + (tz - pz0) * t
    braces.append(tube([U(bx - nx_ * PLANK_W * 0.45, PZ - 0.1, bz - nz_ * PLANK_W * 0.45), U(bx + nx_ * PLANK_W * 0.45, PZ - 0.1, bz + nz_ * PLANK_W * 0.45)], 0.04, 5))
    rb = math.hypot(bx, bz)
    if k in (1, 2):   # (two short knees by the rock; the first had a fan of long struts down the face, the user: could be better)
        low = PZ - 1.7 - 0.5 * k
        rr = face_r(low, PLANK_A)
        if rr > 0.5:
            rx2, rz2 = polar(PLANK_A, rr - 0.2)
            for side in (-1, 1):
                ox, oz = nx_ * side * PLANK_W * 0.32, nz_ * side * PLANK_W * 0.32
                braces.append(tube([U(bx + ox, PZ - 0.2, bz + oz), U(rx2 + ox * 0.6, low, rz2 + oz * 0.6)], 0.055, 6))
link("WoodPlank", merge(pl), from_library("IoV_EagleJumpPlank_wood", ((0.47, 0.37, 0.26), 0.9, 0.0)))
link("WoodBraces", merge(braces), from_library("IoV_EagleJumpBraces_wood", ((0.40, 0.31, 0.22), 0.9, 0.0)))
print("IoV eagle: the jumping plank %.1f m long, its end at x %.2f z %.2f (%.1f m out, at %.0f degrees from the axis), %.2f over the sea; 3/4 along it x %.2f z %.2f" % (plen, tx, tz, PLANK_R, math.degrees(math.atan2(tx, tz)) % 360, PZ, px0 + (tx - px0) * 0.75, pz0 + (tz - pz0) * 0.75))
# ---- what you walk on and bump into
def slab_along(ins, outs, thick):
    # a solid strip: inner and outer edges (points), its top there, thick below
    bm = bmesh.new()
    ti = [bm.verts.new(p) for p in ins]
    to = [bm.verts.new(p) for p in outs]
    bi = [bm.verts.new((p[0], p[1], p[2] - thick)) for p in ins]
    bo = [bm.verts.new((p[0], p[1], p[2] - thick)) for p in outs]
    for i in range(len(ins) - 1):
        for quad in ((ti[i], to[i], to[i + 1], ti[i + 1]), (bi[i + 1], bo[i + 1], bo[i], bi[i]), (ti[i + 1], bi[i + 1], bi[i], ti[i]), (to[i], bo[i], bo[i + 1], to[i + 1])):
            bm.faces.new(quad)
    bm.faces.new((ti[0], bi[0], bo[0], to[0]))
    bm.faces.new((to[-1], bo[-1], bi[-1], ti[-1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

ins = [at(i, 0.0, 0.0) for i in range(len(samples))]
outs = [at(i, W(i), 0.0) for i in range(len(samples))]
# (and the last flight as a ramp onto the rim)
for k in range(1, 6):
    t = k / 5
    px, pz = ex + (rx - ex) * t, ez + (rz - ez) * t
    ph = h_end + rise * t
    ox, oz = -math.sin(ang) * WIDTH * 0.42, math.cos(ang) * WIDTH * 0.42
    ins.append(U(px - ox, ph, pz - oz))
    outs.append(U(px + ox, ph, pz + oz))
pin = [U(px0 + (tx - px0) * k / 8 - nx_ * PLANK_W / 2, PZ, pz0 + (tz - pz0) * k / 8 - nz_ * PLANK_W / 2) for k in range(9)]
pout = [U(px0 + (tx - px0) * k / 8 + nx_ * PLANK_W / 2, PZ, pz0 + (tz - pz0) * k / 8 + nz_ * PLANK_W / 2) for k in range(9)]
link("Plank_col", slab_along(pin, pout, 0.2), from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
# (where the nest is, for the game: the eagle's eye, src/IsletIsles.cs; never drawn)
link("NestMark", box(U(NX, FLOOR + 0.06, NZ), (0.05, 0.05, 0.05)), from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
link("Walk_col", slab_along(ins, outs, 0.35), from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
rail_lo = [at(i, W(i) + 0.02, 0.0) for i in range(post_i[0], post_i[-1] + 1)]
rail_hi = [at(i, W(i) + 0.12, 0.0) for i in range(post_i[0], post_i[-1] + 1)]
rail = slab_along([(p[0], p[1], p[2] + 1.2) for p in rail_lo], [(p[0], p[1], p[2] + 1.2) for p in rail_hi], 1.25)
link("Rail_col", rail, from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
nf = lathe([(0.0, FLOOR - 0.6), (N_IN + 0.1, FLOOR - 0.6), (N_IN + 0.1, FLOOR), (0.0, FLOOR)], 16)
for v in nf.verts:
    v.co = Vector(U(NX + v.co.x, v.co.z, NZ + v.co.y))
bmesh.ops.recalc_face_normals(nf, faces=nf.faces)
link("NestFloor_col", nf, from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))
# the rim: a low ring wall from the floor to the rim, open nowhere (you step over it: 0.55 m), its outside straight
# down (the first one flared out and down 0.9 m under the floor, past the walkway's last metres, and stopped a walker
# at the waist just short of the nest, the climb test of tour 13)
rim = lathe([(N_IN + 0.05, FLOOR), (N_OUT - 0.1, FLOOR), (N_OUT - 0.1, RIM - 0.05), (N_IN + 0.2, RIM - 0.05), (N_IN + 0.05, FLOOR)], 20)
for v in rim.verts:
    v.co = Vector(U(NX + v.co.x, v.co.z, NZ + v.co.y))
bmesh.ops.recalc_face_normals(rim, faces=rim.faces)
link("NestRim_col", rim, from_library("IoV_EagleCol", ((0.1, 0.1, 0.1), 1.0, 0.0)))

# the walkway's middle line, every 15 degrees, then the last steps and the nest: for the tour's climb (src/IsletDevTools.cs,
# "walk"), in the game's x, height over the sea, z
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "data", "eaglepillar_path.tsv"), "w") as fh:
    sx, sz = polar(A0 - 14.0, samples[0][2] + W(0) / 2)
    fh.write("%.3f\t%.3f\t%.3f\n" % (sx, 2.0, sz))  # (on the ground, a little back along its line from its foot: one comes on at its end)
    for i in range(0, len(samples), 6):
        x, z = polar(samples[i][0], samples[i][2] + W(i) / 2)
        fh.write("%.3f\t%.3f\t%.3f\n" % (x, samples[i][1] + 0.1, z))
    fh.write("%.3f\t%.3f\t%.3f\n" % (ex, h_end + 0.1, ez))
    fh.write("%.3f\t%.3f\t%.3f\n" % (rx, RIM, rz))
    fh.write("%.3f\t%.3f\t%.3f\n" % (NX, FLOOR + 0.1, NZ))

# where the nest's finds go (for the draft): its floor, the game's x and z
print("IoV eagle: draft: the nest's floor at x %.2f z %.2f height %.2f (over the sea), inner radius %.2f" % (NX, NZ, FLOOR + 0.06, N_IN))
print("IoV eagle: draft: the walkway starts at x %.2f z %.2f height %.2f" % (polar(A0, samples[0][2] + W(0) / 2)[0], polar(A0, samples[0][2] + W(0) / 2)[1], H0))

# The wood in the game's own wood material with our wood picture, tiled (src/IsletIsles.cs, IsleProps: parts named
# Wood*), so it is as sharp as the lighthouse's timbers: painted over its 300 m2 in one picture it had 22 texels a metre,
# a blur. Its unwrapping in metres, each face's grain along its longer side (models/lighthouse.py's timber_uv).
def wood_uv(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.normal_update()
    uv = bm.loops.layers.uv.new("UVMap")
    for f_ in bm.faces:
        n_ = f_.normal
        ax = max(range(3), key=lambda k: abs(n_[k]))
        def p(co):
            x, y, z = co
            if ax == 2:
                return (x, y if n_.z > 0 else -y)
            if ax == 0:
                return ((y if n_.x > 0 else -y), z)
            return ((-x if n_.y > 0 else x), z)
        pts = [p(l.vert.co) for l in f_.loops]
        eu = max(q[0] for q in pts) - min(q[0] for q in pts)
        ev = max(q[1] for q in pts) - min(q[1] for q in pts)
        for l, q in zip(f_.loops, pts):
            l[uv].uv = (q[1], q[0]) if ev > eu else q
    bm.to_mesh(ob.data)
    bm.free()
for ob in bpy.data.objects:
    if ob.name.startswith("Wood"):
        wood_uv(ob)

export(out, "eaglepillar", icon_from=(0.6, -0.9, 0.5), icon_roll=0.0, painted=True)
for ob in bpy.data.objects:
    if ob.name.endswith("_col") or ob.name.endswith("Mark"):
        ob.hide_render = True
pictures(out, "eaglepillar", (0.0, 0.0, 12.0), 30.0)
