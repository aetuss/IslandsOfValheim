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
    s = dict(brow=0.05, socket=0.035, nose=0.10, nose_w=0.075, cheek=0.025, hollow=0.02, chin=0.025, mouth=0.012, nose_len=0.30,
             eye_u=0.17, frown=0.0, taper=0.0, wing=0.0, fold=0.0, lip=0.0, bag=0.0)
    # (eye_u: the sockets' middles off the middle; frown: how far the brow drops to the nose; taper: the nose narrow at its root, broad at its tip; wing: the nostrils; fold: the
    # lines from the nose to the mouth's corners; lip: a lip over and under the mouth's line; bag: under the eyes. All
    # none unless a face asks: 2026-12-22, the user wanted better faces)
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
        dip = s["frown"] * H * max(0.0, 1.0 - abs(u) / (0.24 * H))
        disp += _g(u / (0.34 * H), (v + dip - 0.075 * H) / (0.035 * H)) * s["brow"]
        for sd in (-1, 1):
            disp -= _g((u - sd * s["eye_u"] * H) / (0.085 * H), (v + 0.005 * H) / (0.05 * H)) * s["socket"]
            disp += _g((u - sd * s["eye_u"] * H) / (0.07 * H), (v + 0.075 * H) / (0.016 * H)) * s["bag"]
            disp += _g((u - sd * 0.075 * H) / (0.028 * H), (v + (s["nose_len"] - 0.03) * H) / (0.03 * H)) * s["wing"]
            if s["fold"]:
                k_ = max(0.0, min(1.0, (-v / H - 0.24) / 0.17))  # (from beside the nostril down and out past the corner)
                disp -= _g((u - sd * (0.10 + 0.07 * k_) * H) / (0.018 * H), max(0.0, abs(v + 0.325 * H) - 0.085 * H) / (0.03 * H)) * s["fold"]
            disp += _g((u - sd * 0.25 * H) / (0.07 * H), (v + 0.11 * H) / (0.045 * H)) * s["cheek"]
            disp -= _g((u - sd * 0.22 * H) / (0.07 * H), (v + 0.30 * H) / (0.07 * H)) * s["hollow"]
        nw = s["nose_w"] * H * (1.0 + s["taper"] * (min(1.0, max(0.0, -v / H / s["nose_len"])) - 0.6))
        if abs(u) < nw:
            k = 1.0 - abs(u) / nw
            nl = s["nose_len"] * H
            along = smooth01((0.03 * H - v) / (0.06 * H)) * smooth01((v + nl) / (0.04 * H))
            tip = 0.45 + 0.55 * smooth01((0.03 * H - v) / nl)
            disp += k * along * tip * s["nose"]
        disp -= _g(u / (0.15 * H), (v + 0.39 * H) / (0.014 * H)) * s["mouth"]
        disp += (_g(u / (0.10 * H), (v + 0.362 * H) / (0.018 * H)) * 0.8 + _g(u / (0.085 * H), (v + 0.424 * H) / (0.022 * H))) * s["lip"]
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

# ---- 2026-12-22, the user's "better faces, better beards": brows and lids as real shapes (painted, they were a dark
# mask over the eyes), and a beard in layers of tapering locks lying on the face (the first's locks were planks: as wide
# at the end as at the root, standing off the cheeks, cut off level) ----
def brows(surf, front, eye_x, eye_y, half, lift, slope, thick, rnd, n=3):
    # each brow one long swept lock from by the nose out, thick there and a point at its end, with n shorter tufts lying
    # over it: surf(x, y) the face's z there, front the way it faces along z (1 or -1), half the brow's half length, lift
    # over the eye at its inner end, slope up outwards
    out = []
    for s in (-1, 1):
        def at(q, off, up=0.0):
            x = s * (eye_x - half + 2 * half * q)
            y = eye_y + lift + slope * (q if q < 0.68 else 0.68 - (q - 0.68) * 1.6) + up
            return V((x, y, surf(x, y) + front * off))
        out.append(lock([at(-0.04, -thick * 0.2), at(0.12, thick * 0.12), at(0.36, thick * 0.18), at(0.62, thick * 0.14), at(0.84, thick * 0.05), at(1.08, 0.0)],
                        [thick * 0.45, thick * 0.95, thick, thick * 0.8, thick * 0.5, thick * 0.06], lambda p: V((0.0, 0.0, front)), depth=0.8, sides=6))
        for k in range(n):  # (n 0: one clean lock; where tufts lie in one another their shade is baked black)
            t = 0.02 + 0.62 * k / max(1.0, n - 1.0)
            ln = 0.34 * rnd.uniform(0.9, 1.2)
            out.append(lock([at(t, thick * 0.1), at(t + ln * 0.5, thick * 0.62, thick * 0.2), at(t + ln, thick * 0.35, thick * rnd.uniform(0.35, 0.8))],
                            [thick * 0.25, thick * 0.55, thick * 0.05], lambda p: V((0.0, 0.0, front)), depth=0.7))
    return out
def lids(centre, radii, tilt, front, upper=0.12, lower=-0.55, grow=1.16):
    # an eye's lids: a shell a little bigger than the eye, open between lower and upper (shares of its half height),
    # turned by tilt (its outer corner up or down)
    from mathutils import Matrix
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1.0)
    for v in bm.verts:  # (its edges drawn level: a clean slit)
        for edge in (upper, lower):
            if abs(v.co.y - edge) < 0.11:
                v.co.y = edge
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if lower < f.calc_center_median().y < upper or f.calc_center_median().z * front < -0.2], context="FACES")
    for v in bm.verts:
        v.co = V((v.co.x * radii[0] * grow, v.co.y * radii[1] * grow, v.co.z * radii[2] * grow))
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(tilt, 3, "Z"))
    bmesh.ops.translate(bm, vec=centre, verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def full_beard(on, push, front, angle, mouth_y, side_y, mouth_half, chin_y, length, rnd, width, layers=None, tight=0.45, forward=0.02):
    # a beard in layers, the lowest first: (how many, where they root (0 the beard's upper edge, 1 the jaw), how long, how
    # far they lie off the face, how wide). on(y, a): the face's surface there; push(p, gap): p kept gap off the body.
    # Each lock leaves the face lying on it, falls, draws in to the middle and ends in a point; the middle ones the
    # longest: the whole a tapering, ragged beard. Returns the locks, and every third apart (a lighter lock of hair).
    layers = layers or ((13, 0.80, 1.0, 0.003, 1.25), (14, 0.40, 0.78, 0.007, 1.05), (15, 0.0, 0.46, 0.010, 0.85))
    dark, light = [], []
    zc = on(chin_y, 0.0).z + front * forward
    n_all = 0
    for n, low, long_, lie, wide in layers:
        for i in range(n):
            t = -1.0 + 2.0 * (i + rnd.uniform(-0.22, 0.22)) / (n - 1)
            t = max(-1.0, min(1.0, t))
            m, a = abs(t), t * angle
            top = mouth_y + (side_y - mouth_y) * smooth01((m - mouth_half) / (1.0 - mouth_half)) if m > mouth_half else mouth_y
            y0 = top + (chin_y - top) * low if top > chin_y else top
            w = width * wide * rnd.uniform(0.85, 1.15)
            p0 = on(y0, a)
            p0 -= V((p0.x, 0.0, p0.z)).normalized() * w * 0.45  # (rooted in the skin: on it, their ends were fingertips)
            y1 = min(chin_y - length * long_ * (1.0 - 0.72 * m ** 1.4), y0 - length * 0.3) + length * rnd.uniform(-0.08, 0.08)
            x1 = p0.x * tight + rnd.uniform(-0.25, 0.25) * width
            z1 = p0.z + (zc - p0.z) * (0.85 - 0.45 * m)
            pts = []
            for k in range(7):
                f = k / 6.0
                p = V((p0.x + (x1 - p0.x) * f ** 1.4, p0.y + (y1 - p0.y) * f, p0.z + (z1 - p0.z) * f ** 0.8))
                p.x += width * 0.32 * math.sin(f * 5.0 + i * 2.1) * f
                p.z += front * width * 0.25 * math.sin(f * 4.0 + i * 1.3) * f
                pts.append(push(p, lie) if k else p)
            lk = lock(pts, [w * 0.12, w * 0.85, w, w * 0.9, w * 0.68, w * 0.38, w * 0.05], lambda p: V((p.x, 0.0, p.z)), depth=0.5)
            (light if n_all % 3 == 1 else dark).append(lk)
            n_all += 1
    return dark, light

def moustache(on, push, y, angles, drop, width, rnd, strands=3):
    # strands from under the nose out over the lip and down past the mouth's corners, each ending in a point
    out = []
    for s in (-1, 1):
        for k in range(strands):
            q = k / max(1.0, strands - 1.0)
            pts = []
            for f in (0.0, 0.25, 0.5, 0.75, 1.0):
                a = s * (angles[0] + (angles[1] * (0.8 + 0.3 * q) - angles[0]) * f ** 0.8)
                yy = y + width * 0.7 * (0.5 - q) - drop * (0.55 + 0.45 * q) * f ** 2.0
                pts.append(push(on(yy, a), width * (0.25 + 0.5 * math.sin(math.pi * min(1.0, f + 0.2)))))
            w = width * rnd.uniform(0.9, 1.1)
            out.append(lock(pts, [w * 0.45, w, w * 0.95, w * 0.65, w * 0.06], lambda p: V((p.x, 0.0, p.z)), depth=0.6))
    return out
