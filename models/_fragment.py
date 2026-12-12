# The Brim Folk's heart and its six fragments (brimpiece1..6.py call make(n); brimheart.py builds the heart whole).
# The heart was one thick round shell of dark sea-stone, a knotwork band carved round it; broken, each fragment is
# a curved piece of that shell, its knotwork running on across the pieces, its broken edges thick and jagged with
# the heart's amber showing in them and veined over its hollow side; and each is marked by where it lay: salt from
# a fish's belly (2), gone dark in Ormr's keeping (3), clamped by the dvergr's runed iron (4), scorched in the ashes
# (5), frosted in Hafdís's hand (6); the first just as it was found, its light the brightest. (Fable's review,
# 2026-12-12: the first fragments were faceted nuggets, cheese, butter, amethyst, lava and ice, nothing saying
# "a shard of one heart".)
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

R, T = 0.060, 0.020   # the heart's shell: its radius and thickness
SHELL = (0.43, 0.45, 0.40)  # (lighter: on the ground the shards were dark lumps, Fable's second review)
AMBER = (0.42, 0.26, 0.12)
VEIN = (0.86, 0.60, 0.26)
GROOVE = (0.15, 0.16, 0.14)

def direction(n):
    # where on the heart fragment n was: six round its middle, a little above and below the knotwork in turn
    a = math.radians(60 * (n - 1) + 12)
    return Vector((math.cos(a), math.sin(a), 0.28 if n % 2 else -0.28)).normalized()

def basis(d):
    u = d.cross(Vector((0, 0, 1)))
    if u.length < 1e-4:
        u = d.cross(Vector((1, 0, 0)))
    u.normalize()
    return u, d.cross(u).normalized()

def outline(n):
    # the fragment's broken edge round its middle: (how far from its middle in radians, which way), jagged
    rnd = random.Random(1000 + 37 * n)
    k = 11
    return [(rnd.uniform(0.40, 0.55) + (0.12 if i % 2 else 0.0), TAU * i / k + rnd.uniform(-0.12, 0.12)) for i in range(k)]

def way(d, reach, turn):
    u, v = basis(d)
    return (d * math.cos(reach) + (u * math.cos(turn) + v * math.sin(turn)) * math.sin(reach)).normalized()

def knotwork(place):
    # the carved band round the heart's middle: two strands crossing, and a line either side; place(p) puts a
    # point of the whole heart where it is now
    marks = []
    ts = [TAU * i / 240 for i in range(241)]
    for strand in (1, -1):
        marks.append(stroke([tuple(place(Vector((math.cos(t), math.sin(t), strand * 0.16 * math.sin(6 * t))).normalized() * R)) for t in ts], 0.0060, GROOVE, part="Shell"))
    for z in (0.27, -0.27):
        marks.append(stroke([tuple(place(Vector((math.cos(t), math.sin(t), z)).normalized() * R)) for t in ts], 0.0032, GROOVE, part="Shell"))
    return marks

def fragment_mesh(n, outer):
    # the shell's piece in the heart's own space: its carved outer face (outer), or its hollow inner face and the
    # thick broken edge round it
    d = direction(n)
    edge = outline(n)
    rnd = random.Random(77 + n)
    jitter = [rnd.uniform(-0.003, 0.003) for _ in edge]
    bm = bmesh.new()
    def layer(r, inner):
        mid = bm.verts.new(d * r)
        half = [bm.verts.new(way(d, reach * 0.4, turn) * r) for reach, turn in edge]
        near = [bm.verts.new(way(d, reach * 0.75, turn) * r) for reach, turn in edge]
        rim = []
        for k, (reach, turn) in enumerate(edge):
            p = way(d, reach, turn) * r
            if inner:  # (the break a little uneven through its thickness)
                p += p.normalized().cross(d).normalized() * jitter[k]
            rim.append(bm.verts.new(p))
        return mid, half, near, rim
    k = len(edge)
    om, oh, on, orim = layer(R, False)
    if outer:
        for i in range(k):
            j = (i + 1) % k
            bm.faces.new((om, oh[i], oh[j]))
            bm.faces.new((oh[i], on[i], on[j], oh[j]))
            bm.faces.new((on[i], orim[i], orim[j], on[j]))
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    else:
        im, ih, inn, irim = layer(R - T, True)
        for i in range(k):
            j = (i + 1) % k
            bm.faces.new((im, ih[j], ih[i]))
            bm.faces.new((ih[i], ih[j], inn[j], inn[i]))
            bm.faces.new((inn[i], inn[j], irim[j], irim[i]))
            bm.faces.new((orim[i], irim[i], irim[j], orim[j]))
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # outwards: away from the heart's middle for the outer face, towards it for the hollow, the edge's round it
    for f in bm.faces:
        c = f.calc_center_median()
        if c.length > R - T * 0.25:
            want = c.normalized()
        elif c.length < R - T * 0.75:
            want = -c.normalized()
        else:
            want = (c - d * c.dot(d)).normalized()
        if f.normal.dot(want) < 0:
            f.normal_flip()
    return bm

def make(n):
    out = begin()
    d = direction(n)
    # it lies with its carved face up, tilted a little towards whoever looks (the icon's eye is to -y)
    lie = d.rotation_difference(Vector((0.0, -0.35, 1.0)).normalized()).to_matrix().to_4x4()
    shell = fragment_mesh(n, True)
    core = fragment_mesh(n, False)
    shell.transform(lie)
    core.transform(lie)
    low = min(min(v.co.z for v in shell.verts), min(v.co.z for v in core.verts))
    shift = Matrix.Translation((0, 0, -low))
    shell.transform(shift)
    core.transform(shift)
    place = lambda p: shift @ (lie @ Vector(p))
    link("Shell", shell, material("IoV_Piece%dShell" % n, SHELL, 0.75))
    link("Core", core, material("IoV_Piece%dCoreAmber" % n, AMBER, 0.45, glow=(0.20, 0.11, 0.02) if n == 1 else (0.10, 0.05, 0.01)))

    marks = knotwork(place)
    rnd = random.Random(5 + n)
    # the amber's veins over its hollow side, a little alight
    for k in range(9 if n == 1 else 6):
        p = way(d, rnd.uniform(0.0, 0.45), rnd.uniform(0, TAU))
        a = rnd.uniform(0, TAU)
        pts = []
        for s in range(6):
            pts.append(tuple(place(p * (R - T))))
            p = way(p, 0.05, a)
            a += rnd.uniform(-0.8, 0.8)
        marks.append(stroke(pts, 0.0040, VEIN, glow=(0.32, 0.18, 0.04) if n == 1 else (0.20, 0.11, 0.02), part="Core"))
    rim = [place(way(d, reach * 0.94, turn) * R) for reach, turn in outline(n)]

    if n == 2:
        # salt crusted over one side of it, white in grains, from years in a fish's belly
        c = rim[3]
        marks += [patch(tuple(c), 0.032, (0.70, 0.69, 0.64), 0.65, part="Shell"), dots(tuple(c), 0.035, 90, 0.0016, (0.86, 0.85, 0.80), part="Shell")]
    if n == 3:
        # gone dark in Ormr's keeping: a black-violet stain spread over most of it, its light low
        # (the stain no longer over all of it: its knotwork showed nowhere, Fable's second review; and Ormr's sea
        # crusted on its edge, barnacles)
        marks += [patch(tuple(rim[2]), 0.040, (0.20, 0.15, 0.22), 0.6, part="Shell"), patch(tuple(place(d * (R - T))), 0.045, (0.18, 0.10, 0.16), 0.7, part="Core"),
                  dots(tuple(rim[7]), 0.022, 26, 0.0020, (0.62, 0.60, 0.55), part="Shell")]
    if n == 4:
        # the dvergr's iron clamp across its edge: a strap over the outside, round the break and under, two fat
        # rivets, its runes struck in it and alight
        reach, turn = outline(n)[2]
        w = way(d, reach, turn)
        normal = d.cross(w).normalized()
        path = [way(d, reach - 0.26, turn) * (R + 0.002), way(d, reach - 0.12, turn) * (R + 0.002), way(d, reach + 0.02, turn) * (R + 0.001),
                way(d, reach + 0.06, turn) * (R - T * 0.5), way(d, reach + 0.02, turn) * (R - T - 0.001), way(d, reach - 0.12, turn) * (R - T - 0.002), way(d, reach - 0.22, turn) * (R - T - 0.002)]
        strap = flat_tube([tuple(place(p)) for p in path], 0.0055, normal=tuple((lie.to_3x3() @ normal).normalized()), sides=4)
        rivets = []
        for p, out_ in ((path[0], 1), (path[-1], -1)):
            r = lathe([(0.0, 0.0), (0.0065, 0.0), (0.0055, 0.0030), (0.0, 0.0045)], 8)
            turn_m = Vector((0, 0, 1)).rotation_difference(lie.to_3x3() @ (p.normalized() * out_)).to_matrix().to_4x4()
            r.transform(Matrix.Translation(place(p * (1 + out_ * 0.05))) @ turn_m)
            rivets.append(r)
        link("Iron", merge([strap] + rivets), from_library("IoV_Piece4Iron", IRON))
        for t in (0.35, 0.55):
            p = place(way(d, reach - 0.26 + 0.28 * t, turn) * (R + 0.006))
            marks.append(dots(tuple(p), 0.005, 1, 0.0030, (0.42, 0.66, 0.80), glow=(0.16, 0.36, 0.56), part="Iron"))
    if n == 5:
        # scorched in the ashes: blackened over half, and embers glowing in cracks across the black
        c = rim[0]
        marks.append(patch(tuple(c), 0.070, (0.12, 0.10, 0.09), 0.75, part="Shell"))  # (wider, less black: it vanished at night)
        for k in range(3):
            p = way(d, rnd.uniform(0.1, 0.4), rnd.uniform(0, TAU))
            a = rnd.uniform(0, TAU)
            pts = []
            for s in range(8):
                pts.append(tuple(place(p * R)))
                p = way(p, 0.045, a)
                a += rnd.uniform(-1.0, 1.0)
            marks.append(stroke(pts, 0.0040, (0.90, 0.44, 0.14), glow=(0.70, 0.20, 0.03), part="Shell"))
    if n == 6:
        # frosted in Hafdís's cold hand: a pale rim of frost along its edge and three ice spikes grown out of it
        for c in rim[::3]:
            marks.append(patch(tuple(c), 0.010, (0.66, 0.72, 0.76), 0.55, part="Shell"))  # (only a rim of frost: all pale, it read as paper, Fable's second review)
        ice = []
        for c in (rim[1], rim[4], rim[8]):
            s = 0.011
            f = bmesh.new()
            tipv = f.verts.new(tuple(c + Vector((0, 0, s * 1.4))))
            base = [f.verts.new(tuple(c + Vector((s * 0.45 * math.cos(TAU * i / 4 + c.x * 30), s * 0.45 * math.sin(TAU * i / 4 + c.x * 30), -s * 0.2)))) for i in range(4)]
            for i in range(4):
                f.faces.new((tipv, base[i], base[(i + 1) % 4]))
            f.faces.new(tuple(reversed(base)))
            bmesh.ops.recalc_face_normals(f, faces=f.faces)
            ice.append(f)
        link("Ice", merge(ice), material("IoV_Piece6Ice", (0.70, 0.78, 0.84), 0.5, glow=(0.06, 0.09, 0.12)))

    name = "brimpiece%d" % n
    height = max(v.co.z for ob in scene().objects if ob.type == "MESH" for v in ob.data.vertices)
    export(out, name, icon_from=(0.40, -0.70, 0.75), icon_roll=-14.0, length=0.22, marks=marks, texture=256, turn_outwards=False)  # (beside the game's things: Fable's scale chart; its faces turned by hand: open pieces)
    pictures(out, name, (0.0, 0.0, height / 2), 0.12)
