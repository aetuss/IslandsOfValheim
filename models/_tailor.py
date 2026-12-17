# The tailor's tools for worn things (the vest's, made general for the trousers and what comes after): rings round
# the torso at a height, rings round a limb's bone, cords and leather bands along a line, small blocks (buckles,
# rivets, pouches). All in the player's space; each triangle turned outwards from a given middle line.
import math
from mathutils import Vector

TORSO = {0, 1, 2, 3, 4, 7, 26, 45, 49}
ARMS = {8, 27}

def skirt(ring, centre_z, ys, out_by, start, end, count):
    # a skirt's rows (the tabs below a belt), hanging from the hips: at every angle each row at least as far out as the
    # one above it, then out_by(y) beyond. (Each row measured alone met, below the crotch, only the inner thigh near
    # the middle, 3 cm out where the rest was 15: the front tabs' inner edges fell in between the legs, an odd skirt
    # there on all three chests, the user's roadmap for 2.4.1, 2026-12-17.) ring: a Tailor's ring, or the vest's own.
    angles = [start + (end - start) * k / count for k in range(count + 1)]
    rows, last = [], None
    for y in ys:
        zc = centre_z(y)
        reach = [math.hypot(p.x, p.z - zc) for p in ring(y, 0.0, start=start, end=end, count=count)]
        if last is not None:
            reach = [max(r, l) for r, l in zip(reach, last)]
        last = reach
        o = out_by(y)
        rows.append([Vector((math.sin(a) * (r + o), y, zc + math.cos(a) * (r + o))) for a, r in zip(angles, reach)])
    return rows

class Tailor:
    def __init__(self, body, garment):
        self.body, self.g = body, garment
        self._zc = {}

    def centre_z(self, y, bones=TORSO):
        key = (round(y, 4), frozenset(bones))
        if key not in self._zc:
            zs = [p.z for i, p in enumerate(self.body.points) if abs(p.y - y) < 0.05 and self.body.bone(i) in bones]
            self._zc[key] = (min(zs) + max(zs)) / 2 if zs else -0.03
        return self._zc[key]

    def reach_at(self, y, a, bones=TORSO, x=0.0):
        zc = self.centre_z(y)
        torso = self.body.reach((x, zc), y, a, bones)
        near = self.body.reach((x, zc), y, a, set(bones) | ARMS)
        if torso <= 0:
            return near if 0 < near < 0.27 else 0.0
        return near if near <= torso + 0.05 else torso

    def ring(self, y, out_by, start=0.0, end=math.tau, count=16, bones=TORSO):
        # points round the body at a height from angle start to end (0: the face's way), out_by beyond it; ways
        # with no surface bridged between the nearest measured ones
        angles = [start + (end - start) * k / count for k in range(count + 1)]
        zc = self.centre_z(y)
        reach = [self.reach_at(y, a, bones) for a in angles]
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

    def from_spine(self, m):
        return Vector((0.0, m.y, self.centre_z(m.y)))

    def limb(self, top, bottom, bones, front=Vector((0, 0, 1)), far=0.5, inside=False, exclude=None):
        # (inside: measured out from the bone, the first skin met: a leg's, never the other leg's)
        # a limb's bone from joint top to joint bottom: a frame round it (ahead: the way of `front` across it) and
        # a function for a point round it at t along it, at an angle from ahead, extra beyond the body
        a, b = self.body.at[top], self.body.at[bottom]
        axis = (b - a).normalized()
        ahead = front - axis * front.dot(axis)
        ahead.normalize()
        side = axis.cross(ahead).normalized()
        body = self.body
        length = (b - a).length
        points = [p for i, p in enumerate(body.points) if body.bone(i) in bones]
        middles = {}
        def middle(t):
            # the limb's own middle at t: the mean of its points near there, across the bone (a thigh's bone runs
            # near its inner side: measured from it, the trousers went inside the leg, skin showing)
            key = round(t, 3)
            if key not in middles:
                at = a + (b - a) * t
                near = [p for p in points if abs((p - a).dot(axis) - t * length) < 0.035]
                if near:
                    c = sum(near, Vector()) / len(near)
                    middles[key] = at + (c - at) - axis * (c - at).dot(axis)
                else:
                    middles[key] = at
            return middles[key]
        def around(t, ang, extra, least=0.045):
            here = a + (b - a) * t
            d = ahead * math.cos(ang) + side * math.sin(ang)
            r = measure(here, d)
            return here + d * (max(r, least) + extra)
        skin = body.limb_surface(bones, exclude) if exclude else None
        def measure(here, d):
            # (exclude given: from outside, against this limb's own skin alone, the other leg left out)
            if skin is not None:
                return body.outermost_of(skin, here, d, far)
            return body.from_inside(here, d, far) if inside else body.outermost(here, d, bones, far=far)
        def from_axis(m):
            return a + axis * (m - a).dot(axis)
        def ring(t, n, extra, least=0.045):
            # a whole ring round the limb at t: each way measured, and any far off the ring's middling reach taken
            # back to it (a way that misses the skin came back far too long: a rolled cuff jutted out behind the
            # calf, and from behind the two cuffs met as a bar, the user saw)
            here = middle(t) if False else a + (b - a) * t
            ways = [ahead * math.cos(math.tau * k / n) + side * math.sin(math.tau * k / n) for k in range(n)]
            rs = [measure(here, d) for d in ways]
            good = sorted(r for r in rs if r > 0)
            mid = good[len(good) // 2] if good else least
            rs = [mid if (r <= 0 or r > mid * 1.35 or r < mid * 0.6) else r for r in rs]
            return [here + d * (max(r, least) + extra) for d, r in zip(ways, rs)]
        return around, from_axis, ring

    def trim(self, points, part, r=0.0085, sides=4):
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
                self.g.quad(part, ra[k], ra[j], rb[j], rb[k], axis_point)

    def block(self, part, centre, size):
        c = [centre + Vector((dx * size[0], dy * size[1], dz * size[2])) for dx in (-0.5, 0.5) for dy in (-0.5, 0.5) for dz in (-0.5, 0.5)]
        for f in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            self.g.quad(part, *[c[k] for k in f], lambda m, centre=centre: centre)

def lie_down(scene, bmesh_mod, Vector_):
    # a worn thing's Blender objects turned into the thing on the ground: both sides of its cloth drawn, its middle
    # at the origin, its lowest point on the ground
    meshes = [o for o in scene.objects if o.type == "MESH"]
    for ob in meshes:
        bm = bmesh_mod.new()
        bm.from_mesh(ob.data)
        inside = bmesh_mod.ops.duplicate(bm, geom=bm.faces[:])
        faces = [f for f in inside["geom"] if isinstance(f, bmesh_mod.types.BMFace)]
        bmesh_mod.ops.reverse_faces(bm, faces=faces)
        for f in faces:
            for v in f.verts:
                v.co -= f.normal * 0.0015
        bm.to_mesh(ob.data)
        bm.free()
    low_z = min(v.co.z for o in meshes for v in o.data.vertices)
    mid = sum((v.co for o in meshes for v in o.data.vertices), Vector_()) / sum(len(o.data.vertices) for o in meshes)
    for o in meshes:
        for v in o.data.vertices:
            v.co = Vector_((v.co.x - mid.x, v.co.y - mid.y, v.co.z - low_z))
