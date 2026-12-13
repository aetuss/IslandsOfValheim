# Faces and beards for the bosses' own bodies (Fable's sixth review, 2026-12-13): the heads came from the skin modifier
# as smooth blobs with soft bumps, and the beards were one smooth shell each; neither read. Here:
#   shape_face: hard planes cut into the front of a head (a brow shelf over sockets, a nose wedge, cheekbones, a hollow
#               under them, a mouth line, a chin), in units of the head's height H, any way the head faces;
#   split_faces: the face's polygons made a part of their own (its own material and picture density, flat shaded);
#   lock / beard: a beard of overlapping locks, an inverted-U top round the mouth, a two-lock moustache; and the paint
#               marks for their ridges and gaps.
import math
import bmesh, bpy
from mathutils import Vector

V = Vector

def smooth01(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

def _g(a, b):
    return math.exp(-(a * a + b * b))

def shape_face(points, eye, H, front, up, style=None):
    # points: Vectors moved in place (a mesh's vertex coordinates); eye: the point between the eyes, on the head's
    # front; H: the head's height. style: how much of each, times H.
    s = dict(brow=0.05, socket=0.035, nose=0.10, nose_w=0.075, cheek=0.025, hollow=0.02, chin=0.025, mouth=0.012, nose_len=0.30)
    s.update(style or {})
    front, up = V(front).normalized(), V(up).normalized()
    side = up.cross(front).normalized()
    for p in points:
        d = p - eye
        u, v, w = d.dot(side), d.dot(up), d.dot(front)
        if w < -0.35 * H or abs(u) > 0.5 * H or v > 0.3 * H or v < -0.75 * H:
            continue
        facing = smooth01((w + 0.12 * H) / 0.15 / H)
        disp = 0.0
        disp += _g(u / (0.34 * H), (v - 0.075 * H) / (0.035 * H)) * s["brow"]
        for sd in (-1, 1):
            disp -= _g((u - sd * 0.17 * H) / (0.085 * H), (v + 0.005 * H) / (0.05 * H)) * s["socket"]
            disp += _g((u - sd * 0.25 * H) / (0.07 * H), (v + 0.11 * H) / (0.045 * H)) * s["cheek"]
            disp -= _g((u - sd * 0.22 * H) / (0.07 * H), (v + 0.30 * H) / (0.07 * H)) * s["hollow"]
        nw = s["nose_w"] * H
        if abs(u) < nw:
            k = 1.0 - abs(u) / nw
            nl = s["nose_len"] * H
            along = smooth01((0.03 * H - v) / (0.06 * H)) * smooth01((v + nl) / (0.04 * H))
            tip = 0.45 + 0.55 * smooth01((0.03 * H - v) / nl)
            disp += k * along * tip * s["nose"]
        disp -= _g(u / (0.15 * H), (v + 0.39 * H) / (0.014 * H)) * s["mouth"]
        disp += _g(u / (0.13 * H), (v + 0.52 * H) / (0.05 * H)) * s["chin"]
        p += front * disp * H * facing

def split_faces(mesh, keep):
    # the polygons keep(poly) chooses taken out of mesh into a new mesh (their points copied: the seam has the same
    # points both sides, so with the same weights nothing opens); returns (new mesh, list of the old vertex index of
    # each new vertex)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    out = bmesh.new()
    index_of, back = {}, []
    for f in [f for f in bm.faces if keep(f)]:
        vs = []
        for v in f.verts:
            if v.index not in index_of:
                index_of[v.index] = out.verts.new(v.co)
                back.append(v.index)
            vs.append(index_of[v.index])
        out.faces.new(vs)
    gone = [f for f in bm.faces if keep(f)]
    bmesh.ops.delete(bm, geom=gone, context="FACES_ONLY")
    loose = [v for v in bm.verts if not v.link_faces]
    # (the old mesh keeps its points, even loose ones: the weights are by index; loose points draw nothing)
    bm.to_mesh(mesh)
    bm.free()
    me = bpy.data.meshes.new("Face")
    out.to_mesh(me)
    out.free()
    return me, back

def lock(points, widths, out_of, depth=0.5, sides=5):
    # one lock of hair: a tapered band along points, widths[k] across, depth times that through, its broad side
    # facing out_of(p) (away from the body)
    bm = bmesh.new()
    rings = []
    n = len(points)
    for k, p in enumerate(points):
        p = V(p)
        d = (V(points[min(k + 1, n - 1)]) - V(points[max(k - 1, 0)])).normalized()
        o = V(out_of(p))
        o = (o - d * o.dot(d)).normalized()
        sd = d.cross(o).normalized()
        w = widths[k]
        ring = []
        for s in range(sides):
            a = math.tau * s / sides
            ring.append(bm.verts.new(p + sd * math.cos(a) * w + o * math.sin(a) * w * depth))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for s in range(sides):
            t = (s + 1) % sides
            bm.faces.new((a[s], a[t], b[t], b[s]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def beard(head_c, around, outer, n, angle, mouth_y, side_y, mouth_half, length, bottom_cap=None, rnd=None,
          root_w=None, depth=0.5, curl_in=0.25, lie=0.02):
    # n locks rooted round the jaw from sideburn to sideburn (angle: half the arc, radians from his face's way); the
    # top an inverted U: up to side_y at the sides, down round the mouth to mouth_y within mouth_half of the middle.
    # around(y, a, r) and outer(y, a) are the script's own (a point at angle a and height y; the body's reach there).
    # length: the middle lock's; the others shorter. Returns (locks, paths): paths for the paint's marks.
    import random
    rnd = rnd or random.Random(5)
    locks, paths = [], []
    arc = 2 * angle / max(1, n - 1)
    for i in range(n):
        t = -1.0 + 2.0 * i / max(1, n - 1)
        a = t * angle
        m = abs(t)
        y0 = mouth_y + (side_y - mouth_y) * smooth01((m - mouth_half) / (1.0 - mouth_half)) if m > mouth_half else mouth_y
        L = length * (1.0 - 0.32 * m * m) * rnd.uniform(0.85, 1.12)
        pts = []
        r_prev = None
        for k in range(5):
            f = k / 4.0
            y = y0 - L * f
            if bottom_cap is not None:
                y = max(y, bottom_cap)
            ak = a * (1.0 - curl_in * f)
            r = outer(y, ak) + lie + 0.012 * math.sin(math.pi * f)
            if r_prev is not None:
                r = max(r, r_prev - 0.01)
            r_prev = r
            pts.append(around(y, ak, r))
        w0 = root_w or arc * outer(y0, a) * 0.85
        widths = [w0, w0 * 0.95, w0 * 0.85, w0 * 0.68, w0 * 0.48]
        centre = V((head_c.x, 0.0, head_c.z))
        locks.append(lock(pts, widths, lambda p: V((p.x - centre.x, 0.0, p.z - centre.z)), depth=depth))
        paths.append(pts)
    return locks, paths

def beard_marks(paths, stroke, part, ridge, gap, root_dark, width):
    # a light ridge down each lock, a dark stroke in each gap, the roots dark (Fable: a value step of 0.2)
    marks = []
    for k, pts in enumerate(paths):
        marks.append(stroke([tuple(p) for p in pts[1:]], width, ridge, part=part, depth=0.3, outline=False))
        if k + 1 < len(paths):
            mid = [tuple((a + b) * 0.5) for a, b in zip(pts, paths[k + 1])]
            marks.append(stroke(mid[1:], width * 0.8, gap, part=part, depth=0.3, outline=False))
    return marks
