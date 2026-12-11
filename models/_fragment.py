# The six fragments of the Brim Folk's broken heart (brimpiece1..6.py call make(n)): each a shard of one thick,
# round shell, warm light in its hollow side, its own shape (so they look like pieces of one thing, not six
# copies) and each marked by where it lay: salt from a fish's belly, gone dark in Ormr's keeping, bound by the
# dvergr's runed iron, scorched in the ashes, cold in Hafdís's hand.
import os, sys, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector, Matrix

R, T = 0.060, 0.016  # the whole shell's radius and thickness

LOOKS = {
    # shell colour, its roughness, core colour, core glow
    1: ((0.62, 0.46, 0.22), 0.55, (0.96, 0.74, 0.40), (0.36, 0.22, 0.06)),
    2: ((0.62, 0.50, 0.30), 0.70, (0.98, 0.84, 0.52), (0.40, 0.28, 0.10)),
    3: ((0.24, 0.20, 0.26), 0.60, (0.46, 0.34, 0.56), (0.08, 0.04, 0.12)),
    4: ((0.58, 0.46, 0.26), 0.55, (0.90, 0.80, 0.50), (0.36, 0.26, 0.08)),
    5: ((0.14, 0.11, 0.10), 0.85, (1.00, 0.42, 0.14), (0.70, 0.18, 0.04)),
    6: ((0.72, 0.80, 0.86), 0.45, (0.86, 0.95, 1.00), (0.20, 0.30, 0.40)),
}

def shard(seed):
    # a patch of the shell round a direction, bounded by an uneven outline, its hollow side up
    rnd = random.Random(seed)
    n = 7
    c = Vector((0, 0, -1))
    u, v = Vector((1, 0, 0)), Vector((0, 1, 0))
    reach = [rnd.uniform(0.48, 0.78) for _ in range(n)]
    turn = [TAU * k / n + rnd.uniform(-0.25, 0.25) for k in range(n)]
    def way(a, t):
        d = c * math.cos(a) + (u * math.cos(t) + v * math.sin(t)) * math.sin(a)
        return d.normalized()
    bm = bmesh.new()
    def layer(r):
        mid = bm.verts.new(c * r)
        half = [bm.verts.new(way(reach[k] * 0.5, turn[k]) * r) for k in range(n)]
        rim = [bm.verts.new(way(reach[k], turn[k]) * r) for k in range(n)]
        return mid, half, rim
    om, oh, orim = layer(R)
    im, ih, irim = layer(R - T)
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new((om, oh[k], oh[j]))
        bm.faces.new((oh[k], orim[k], orim[j], oh[j]))
        bm.faces.new((im, ih[j], ih[k]))
        bm.faces.new((ih[k], ih[j], irim[j], irim[k]))
        bm.faces.new((orim[k], irim[k], irim[j], orim[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    edge = [(orim[k].co + irim[k].co) / 2 for k in range(n)]  # (the broken edge's middle, round the shard)
    return bm, rnd, edge

def make(n):
    out = begin()
    shell_colour, rough, core_colour, glow = LOOKS[n]
    bm, rnd, edge = shard(1000 + 37 * n)
    # the hollow side's faces are the core's (its light); the outside and the broken edges the shell's: split by
    # whether a face looks inwards to the shell's middle
    core_bm = bm.copy()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().length < R - T * 0.75 and f.normal.dot(f.calc_center_median()) < 0], context="FACES")
    bmesh.ops.delete(core_bm, geom=[f for f in core_bm.faces if not (f.calc_center_median().length < R - T * 0.75 and f.normal.dot(f.calc_center_median()) < 0)], context="FACES")
    # (lift the core a hair, so it never fights the shell for the same place)
    for v in core_bm.verts:
        v.co = v.co * 0.999
    # sit it on the ground: its lowest point at 0
    low = min(v.co.z for v in bm.verts)
    shift = Matrix.Translation((0, 0, -low))
    bm.transform(shift)
    core_bm.transform(shift)
    edge = [p + Vector((0, 0, -low)) for p in edge]
    rim_pts = sorted([v.co.copy() for v in bm.verts], key=lambda p: -p.z)[:10]
    top_z = max(v.co.z for v in bm.verts)
    reach_x = max(abs(v.co.x) for v in bm.verts)  # (for the bands: as wide as the shard, not the whole shell)
    reach_y = max(abs(v.co.y) for v in bm.verts)
    hollow = sorted([v.co.copy() for v in core_bm.verts], key=lambda p: p.z)[:6]  # (the hollow's deepest points)

    link("Shell", bm, material("IoV_Piece%dShell" % n, shell_colour, rough), smooth=False)
    link("Core", core_bm, material("IoV_Piece%dCore" % n, core_colour, 0.4, glow=glow), smooth=False)

    if n == 2:
        # salt: white crusts along its edges, from years in a fish's belly
        crust = []
        for p in rim_pts[:10] + edge:
            for k in range(2):
                s = rnd.uniform(0.0030, 0.0055)
                crust.append(box((p.x + rnd.uniform(-0.004, 0.004), p.y + rnd.uniform(-0.004, 0.004), p.z + s * 0.1), (s, s * 0.8, s * 0.45), rnd.uniform(0, TAU)))
        link("Salt", merge(crust), material("IoV_Piece2Salt", (0.93, 0.93, 0.90), 0.9), smooth=False)
    if n == 4:
        # the dvergr's iron round its broken edge, a band hugging it all round, its runes alight
        ring, runes = [], []
        for k in range(len(edge)):
            p, q = edge[k], edge[(k + 1) % len(edge)]
            for s in range(3):
                m = p + (q - p) * (s / 3)
                out_ = Vector((m.x, m.y, 0)).normalized() * 0.0035
                ring.append(tuple(m + out_))
        for k in range(0, len(ring), 3):
            p = Vector(ring[k])
            out_ = Vector((p.x, p.y, 0)).normalized()
            runes.append(box(tuple(p + out_ * 0.0034), (0.0022, 0.0022, 0.0055), math.atan2(out_.y, out_.x)))
        link("Band", flat_tube(ring, 0.0034, normal=(0.0, 0.0, 1.0), sides=4, closed=True), material("IoV_Piece4Band", (0.32, 0.31, 0.30), 0.5, 0.7), smooth=False)
        link("Runes", merge(runes), material("IoV_Piece4Runes", (0.45, 0.80, 1.00), 0.5, glow=(0.20, 0.45, 0.70)), smooth=False)
    if n == 5:
        # embers on its hollow side, still alight
        chips = []
        for p in hollow:
            s = rnd.uniform(0.0025, 0.0045)
            chips.append(box((p.x * 0.8, p.y * 0.8, p.z + 0.002), (s, s, s * 0.6), rnd.uniform(0, TAU)))
        link("Embers", merge(chips), material("IoV_Piece5Embers", (1.00, 0.55, 0.20), 0.6, glow=(0.90, 0.30, 0.05)), smooth=False)
    if n == 6:
        # frost on its edges, small and sharp
        frost = []
        for p in rim_pts[:9]:
            s = rnd.uniform(0.004, 0.008)
            f = bmesh.new()
            a = f.verts.new((p.x, p.y, p.z + s * 1.4))
            b = [f.verts.new((p.x + s * 0.5 * math.cos(TAU * i / 3 + p.x * 40), p.y + s * 0.5 * math.sin(TAU * i / 3 + p.x * 40), p.z - s * 0.2)) for i in range(3)]
            for i in range(3):
                f.faces.new((a, b[i], b[(i + 1) % 3]))
            f.faces.new((b[2], b[1], b[0]))
            bmesh.ops.recalc_face_normals(f, faces=f.faces)
            frost.append(f)
        link("Frost", merge(frost), material("IoV_Piece6Frost", (0.95, 0.98, 1.00), 0.4, glow=(0.10, 0.14, 0.18)), smooth=False)

    name = "brimpiece%d" % n
    height = max(v.co.z for ob in scene().objects if ob.type == "MESH" for v in ob.data.vertices)
    export(out, name, icon_from=(0.45, -0.60, 0.75), icon_roll=-14.0, length=0.15)
    pictures(out, name, (0.0, 0.0, height / 2), 0.12)
