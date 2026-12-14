# The Einherjar's Helm (Brokkr's goods, after Starkaðr: the user's concept, 2026-12-13): a steel nasal helm of four
# plates on a frame, a little pointed, a gilt brow band with a knot at its front, a nasal down the nose; a mail
# curtain (aventail) from its rim round the sides and back of the neck. Made in metres in the hat's space, round the
# game's own head (measured from the rig dump, _gear.head_points): the mod seats it there (@fit, @seat) and it
# stands on the ground as worn (@stand).
#   blender --background --factory-startup --python models/einherjarhelm.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
from _garment import Body
from _gear import head_points, reach, seat_of, proof_hat
import bmesh
from mathutils import Vector

out = begin()
head, rest = head_points(Body())

RX, RY = 0.114, 0.137        # the dome's half width and half depth at its rim (the head 0.094 and 0.121, its hair hidden)
TOP = 0.192                  # its point
ZC = 0.060                   # where the dome starts closing in
A, R = 24, 9                 # round, and up

def rim(a):
    # the rim's height round the head (0: the face's way): over the brows in front, lower over the ears and behind
    f = 0.5 + 0.5 * math.cos(a)
    return -0.022 + 0.072 * f ** 2.2

def dome(a, t, out_by=0.0):
    # a point of the dome at angle a, t from its rim (0) to its point (1)
    z0 = rim(a)
    z = z0 + (TOP - z0) * t
    k = 1.0 if z <= ZC else max(0.0, 1.0 - ((z - ZC) / (TOP - ZC)) ** 2) ** 0.5
    k = k * (1.0 - 0.10 * t ** 3)   # (a little pointed)
    return Vector((math.sin(a) * (RX * k + out_by), -math.cos(a) * (RY * k + out_by), z))

def shell(part, pts_of, closed_top=True):
    bm = bmesh.new()
    rings = [[bm.verts.new(pts_of(2 * math.pi * i / A, r / R)) for i in range(A)] for r in range(R)]
    for r0, r1 in zip(rings, rings[1:]):
        for i in range(A):
            j = (i + 1) % A
            bm.faces.new((r0[i], r0[j], r1[j], r1[i]))
    if closed_top:
        tip = bm.verts.new(pts_of(0.0, 1.0))
        for i in range(A):
            bm.faces.new((rings[-1][i], rings[-1][(i + 1) % A], tip))
    return bm, rings

# the steel dome, its inside a little in, its rim between them (seen from below as it stands, and on the head)
outer, orings = shell("Steel", lambda a, t: dome(a, t))
inner = bmesh.new()
irings = [[inner.verts.new(dome(2 * math.pi * i / A, r / R * 0.92, -0.008)) for i in range(A)] for r in range(R)]
for r0, r1 in zip(irings, irings[1:]):
    for i in range(A):
        j = (i + 1) % A
        inner.faces.new((r0[i], r1[i], r1[j], r0[j]))
itip = inner.verts.new(dome(0.0, 0.92, -0.008))
for i in range(A):
    inner.faces.new((irings[-1][(i + 1) % A], irings[-1][i], itip))
# (joined into one: the rim's band between the outer and inner first rings)
me = bpy.data.meshes.new("tmp")
inner.to_mesh(me)
inner.free()
outer.from_mesh(me)
bpy.data.meshes.remove(me)
outer.verts.ensure_lookup_table()
n_outer = R * A + 1
for i in range(A):
    j = (i + 1) % A
    o0, o1 = outer.verts[i], outer.verts[j]
    i0, i1 = outer.verts[n_outer + i], outer.verts[n_outer + j]
    outer.faces.new((o0, i0, i1, o1))
bmesh.ops.recalc_face_normals(outer, faces=outer.faces)
link("Steel", outer, material("IoV_EinherjarHelmSteel", (0.36, 0.36, 0.37), 0.70, 0.25))  # (neutral, little of a mirror: sky-blue in the game, Fable's eighth review)  # (darker and less of a mirror: in the sun it shone near white, the first tour)

# the gilt brow band round the rim, standing a little proud of the steel, and the nasal from its front down the nose
brow = bmesh.new()
lo = [brow.verts.new(dome(2 * math.pi * i / A, 0.0, 0.0055) + Vector((0, 0, -0.002))) for i in range(A)]
hi = [brow.verts.new(dome(2 * math.pi * i / A, 0.0, 0.0055) + Vector((0, 0, 0.030))) for i in range(A)]
lo_in = [brow.verts.new(dome(2 * math.pi * i / A, 0.0, -0.001) + Vector((0, 0, -0.002))) for i in range(A)]
hi_in = [brow.verts.new(dome(2 * math.pi * i / A, 0.0, -0.001) + Vector((0, 0, 0.030))) for i in range(A)]
for i in range(A):
    j = (i + 1) % A
    brow.faces.new((lo[i], lo[j], hi[j], hi[i]))
    brow.faces.new((hi[i], hi[j], hi_in[j], hi_in[i]))
    brow.faces.new((lo_in[i], lo_in[j], lo[j], lo[i]))
bmesh.ops.recalc_face_normals(brow, faces=brow.faces)
# the nasal: a tapered bar, its top under the band's front, its foot over the nose's tip
top_z, foot_z = rim(0.0) + 0.010, -0.040
nasal = bmesh.new()
def bar(z, half, y):
    return [nasal.verts.new((x, y + dy, z)) for x, dy in ((-half, 0.0), (half, 0.0), (half, 0.011), (-half, 0.011))]
rows = [bar(top_z, 0.017, -RY - 0.007), bar(rim(0.0) - 0.020, 0.013, -RY - 0.010), bar(foot_z, 0.011, -0.146)]
for r0, r1 in zip(rows, rows[1:]):
    for k in range(4):
        nasal.faces.new((r0[k], r0[(k + 1) % 4], r1[(k + 1) % 4], r1[k]))
nasal.faces.new(list(reversed(rows[0])))
nasal.faces.new(rows[-1])
bmesh.ops.recalc_face_normals(nasal, faces=nasal.faces)
gold = material("IoV_EinherjarHelmGold", (0.60, 0.49, 0.31), 0.50, 0.5)
link("Gold", brow, gold)
link("Nasal", nasal, material("IoV_EinherjarHelmNasalSteel", (0.36, 0.36, 0.37), 0.70, 0.25))

# the mail curtain: from inside the rim round the sides and back (the face and the throat left open), hanging to the
# nape, standing off the neck where the game's body is (measured round it, rest), its hem a little ragged
AV = 15
def curtain(k, s):
    # k across (0..AV, from the right cheek round the back to the left), s down (0 at the rim, 1 its hem)
    a = math.radians(62 + (360 - 124) * k / AV)
    z0 = rim(a) + 0.004
    back = 0.5 - 0.5 * math.cos(a)              # 1 behind, 0 in front
    z1 = -0.088 - 0.024 * back ** 1.5            # (its hem: to the jaw's line at the sides, to the nape behind; lower, it stood out from the shoulders' slope like a tail)
    z = z0 + (z1 - z0) * s
    top = dome(a, 0.0, -0.002)
    r_top = Vector((top.x, top.y / (RY / RX))).length
    body = reach(head + rest, z, a, band=0.014, spread=0.30, sy=RY / RX)
    r = min(max(r_top + 0.012 * s, body + 0.022), r_top + 0.045)
    return Vector((math.sin(a) * r, -math.cos(a) * r * (RY / RX), z))
mail = bmesh.new()
grid = [[mail.verts.new(curtain(k, s / 4)) for k in range(AV + 1)] for s in range(5)]
# (both sides of the mail drawn: a curtain, seen from inside below the rim and from behind)
back_grid = [[mail.verts.new(curtain(k, s / 4) * 1.0 - Vector((math.sin(math.radians(62 + 236 * k / AV)), -math.cos(math.radians(62 + 236 * k / AV)), 0)) * 0.004) for k in range(AV + 1)] for s in range(5)]
for s in range(4):
    for k in range(AV):
        mail.faces.new((grid[s][k], grid[s][k + 1], grid[s + 1][k + 1], grid[s + 1][k]))
        mail.faces.new((back_grid[s][k], back_grid[s + 1][k], back_grid[s + 1][k + 1], back_grid[s][k + 1]))
for k in range(AV):  # its hem's edge
    mail.faces.new((grid[4][k], grid[4][k + 1], back_grid[4][k + 1], back_grid[4][k]))
for s in range(4):   # its two ends
    mail.faces.new((grid[s][0], grid[s + 1][0], back_grid[s + 1][0], back_grid[s][0]))
    mail.faces.new((grid[s][AV], back_grid[s][AV], back_grid[s + 1][AV], grid[s + 1][AV]))
link("Mail", mail, material("IoV_EinherjarMailIron", (0.31, 0.31, 0.32), 0.70, 0.25))

# painted: the frame's four ribs from the band to the point with their rivets, the band's knot at the front and its
# punched edges, the mail's rows, the steel's wear (lighter on its top planes, darker low)
marks = []
for a in (0.0, math.pi / 2, math.pi, -math.pi / 2):
    rib = [tuple(dome(a, t, 0.001)) for t in (0.10, 0.3, 0.5, 0.7, 0.9, 1.0)]
    marks.append(stroke(rib, 0.017, (0.38, 0.39, 0.40), part="Steel", depth=0.02))
    for t in (0.22, 0.48, 0.74):
        marks.append(dots(tuple(dome(a, t, 0.001)), 0.001, 1, 0.011, (0.70, 0.70, 0.68), part="Steel"))
front = dome(0.0, 0.0, 0.006) + Vector((0, 0, 0.014))
knot = [[(-0.6, 0.0), (0.0, 0.7), (0.6, 0.0), (0.0, -0.7), (-0.6, 0.0)], [(-1.0, -0.4), (1.0, 0.4)], [(-1.0, 0.4), (1.0, -0.4)]]
marks += glyph(tuple(front), (1, 0, 0), (0, 0, 1), knot, 0.017, 0.0040, (0.40, 0.29, 0.13), part="Gold", facing=(0, -1, 0))
for z in (-0.0005, 0.0285):
    pts = [tuple(dome(2 * math.pi * i / 48, 0.0, 0.0062) + Vector((0, 0, z))) for i in range(49)]
    marks.append(stroke(pts, 0.0035, (0.48, 0.36, 0.17), part="Gold", depth=0.02))
for s in range(1, 9):
    row = [tuple(curtain(k / 2, s / 9) + Vector((0, 0, 0.0))) for k in range(2 * AV + 1)]
    marks.append(stroke(row, 0.0040, (0.30, 0.30, 0.31), part="Mail", depth=0.02))
marks.append(band((0, 0, 1), 0.13, 0.20, (0.46, 0.46, 0.46), 0.35, part="Steel"))  # (a white egg on the ground at (0.66), Fable's eighth review)
marks.append(band((0, 0, 1), -0.03, 0.03, (0.34, 0.35, 0.36), 0.40, part="Steel"))

seat = seat_of([o for o in scene().objects if o.type == "MESH"])
# its icon three-quarters from the front, a little above (the band, the nasal and the mail's fall)
export(out, "einherjarhelm", icon_from=(0.55, -0.85, 0.28), icon_roll=-3.0, fit=True, seat=seat, marks=marks, grain=0.45, stand=True, shine=True)
proof_hat("einherjarhelm", [o for o in scene().objects if o.type == "MESH"], head)  # (after the export: with its paint)
pictures(out, "einherjarhelm", (0.0, 0.0, 0.05), 0.42)
