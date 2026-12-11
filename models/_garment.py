# Worn things (a vest, trousers) made on the player's own body: our own shapes, measured round the game's body and
# bound to its bones, so they bend with it. The game's skeleton comes from the mod's rig dump (RigDump.cs, with
# DebugLog on: BepInEx/config/IoV_rig), kept outside the repository (it is the game's): IOV_RIG, or
# %USERPROFILE%\vhm\rig. Nothing of the game's mesh goes into ours: the body is only measured (how far out it
# reaches round a height, round a bone) and looked up for the nearest bones' weights.
#
# Space: the player prefab's own (Unity's axes: metres, y up, +z the face's way, +x the player's left... as the
# dump has it). Written for the mod as the body mesh's own space (its bind poses work there).
import os, sys, math
from mathutils import Matrix, Vector, kdtree
from mathutils.bvhtree import BVHTree
from mathutils import geometry

RIG = os.environ.get("IOV_RIG") or os.path.join(os.path.expanduser("~"), "vhm", "rig")

def _tree():
    nodes = {}
    for line in open(os.path.join(RIG, "player_tree.txt"), encoding="utf-8"):
        if not line.startswith("node "):
            continue
        parts = [p.strip() for p in line[5:].split("|")]
        nodes[parts[0]] = ([float(x) for x in parts[1].split()], [float(x) for x in parts[2].split()], [float(x) for x in parts[3].split()])
    return nodes

def _local(nodes, path):
    pos, eul, scl = nodes[path]
    r = Matrix.Rotation(math.radians(eul[1]), 4, 'Y') @ Matrix.Rotation(math.radians(eul[0]), 4, 'X') @ Matrix.Rotation(math.radians(eul[2]), 4, 'Z')
    return Matrix.Translation(pos) @ r @ Matrix.Diagonal((scl[0], scl[1], scl[2], 1.0))

def _world(nodes, path):
    parts = path.split("/")
    m = Matrix.Identity(4)
    for i in range(2, len(parts) + 1):
        m = m @ _local(nodes, "/".join(parts[:i]))
    return m

class Body:
    # the game's body in the player's space: its points, each point's weights, the bones' places and names
    def __init__(self):
        nodes = _tree()
        self.to_root = _world(nodes, "Player/Visual/body")
        self.to_mesh = self.to_root.inverted()
        self.points, self.weights, self.bones, self.at, self.faces, self._bvh, self._polys = [], [], [], {}, [], {}, {}
        self.parent, self.bind = [], []
        for line in open(os.path.join(RIG, "player_body.txt"), encoding="utf-8"):
            f = line.split()
            if not f:
                continue
            if f[0] == "v":
                self.points.append(self.to_root @ Vector((float(f[1]), float(f[2]), float(f[3]))))
            elif f[0] == "f":
                self.faces.append((int(f[1]), int(f[2]), int(f[3])))
            elif f[0] == "w":
                self.weights.append([(int(f[1]), float(f[2])), (int(f[3]), float(f[4])), (int(f[5]), float(f[6])), (int(f[7]), float(f[8]))])
            elif f[0] == "bone":
                name = f[2]
                self.bones.append(name)
                self.parent.append(f[4] if len(f) > 4 and f[3] == "parent" else "-")
                if "bind" in f:
                    k = f.index("bind")
                    v = [float(x) for x in f[k + 1:k + 17]]
                    # (written column by column: m[row, col] at col * 4 + row)
                    self.bind.append(Matrix([[v[c * 4 + r] for c in range(4)] for r in range(4)]))
                if "at" in f:
                    k = f.index("at")
                    self.at[name] = Vector((float(f[k + 1]), float(f[k + 2]), float(f[k + 3])))
        self.tree = kdtree.KDTree(len(self.points))
        for i, p in enumerate(self.points):
            self.tree.insert(p, i)
        self.tree.balance()

    def bone(self, i):
        return self.weights[i][0][0]  # (the point's strongest bone: the dump writes them strongest first)

    def surface(self, bones):
        # the body's surface made of the triangles of those bones' points only (its torso without the arms, an arm)
        key = frozenset(bones)
        if key not in self._bvh:
            polys = [f for f in self.faces if all(self.bone(i) in key for i in f)]
            self._polys[key] = polys
            self._bvh[key] = BVHTree.FromPolygons([tuple(p) for p in self.points], polys)
        return self._bvh[key]

    def outermost(self, origin, direction, bones, far=1.0):
        # how far from origin, along direction, the body's outermost surface is (0: none)
        d = direction.normalized()
        hit = self.surface(bones).ray_cast(origin + d * far, -d, far)
        return (far - hit[3]) if hit[0] is not None else 0.0

    def limb_surface(self, include, exclude):
        # a limb's whole skin: every triangle touching its bones' points, none touching the bones left out (the
        # other leg): measured from outside, nothing else is in the way
        key = ("limb", frozenset(include), frozenset(exclude))
        if key not in self._bvh:
            polys = [f for f in self.faces if any(self.bone(i) in include for i in f) and not any(self.bone(i) in exclude for i in f)]
            self._polys[key] = polys
            self._bvh[key] = BVHTree.FromPolygons([tuple(p) for p in self.points], polys)
        return self._bvh[key]

    def outermost_of(self, tree, origin, direction, far=0.3):
        d = direction.normalized()
        hit = tree.ray_cast(origin + d * far, -d, far)
        return (far - hit[3]) if hit[0] is not None else 0.0
    def from_inside(self, origin, direction, far=0.4):
        # from a point inside the body (a limb's bone), how far out its own surface is that way: the first of the
        # body's triangles met (all of them, whatever bone: a limb's skin is many bones' near its joints)
        tree = self.surface(set(range(len(self.bones))))
        hit = tree.ray_cast(origin, direction.normalized(), far)
        return hit[3] if hit[0] is not None else 0.0
    def reach(self, centre, height, angle, bones, band=0.035):
        # how far the body reaches from centre (x, z) at a height, round angle (0 = the face's way, +z)
        return self.outermost(Vector((centre[0], height, centre[1])), Vector((math.sin(angle), 0.0, math.cos(angle))), bones)

    def reach_round(self, a, b, t, angle, bones, band=0.03):
        # how far the body reaches from the line a..b (a limb's bone), at t along it, round angle
        axis = (b - a).normalized()
        here = a + (b - a) * t
        side = axis.cross(Vector((0, 0, 1)))
        if side.length < 1e-4:
            side = axis.cross(Vector((1, 0, 0)))
        side.normalize()
        up = side.cross(axis)
        r = self.outermost(here, side * math.sin(angle) + up * math.cos(angle), bones, far=0.5)
        return r, here, axis, side, up
    def weights_at(self, p, k=6, bones=None):
        # the weights the body has right under p: the nearest point on its surface, its triangle's three corners'
        # weights mixed as that point lies between them (so the garment bends exactly as the skin under it does;
        # the first vest mixed the nearest six points: its sleeves let the skin through when the arms moved, and
        # its pouch followed a hand, the user saw)
        # (bones: only the surface of those bones' points: a trouser leg's corner takes its own leg's weights,
        # never the other leg's, however near: a cuff's inner side once followed the other leg, a bar between them)
        everything = set(bones) if bones else set(range(len(self.bones)))
        tree = self.surface(everything)
        polys = self._polys[frozenset(everything)]
        if not polys:
            return self.weights_at(p, k)
        near, normal, index, dist = tree.find_nearest(p)
        if near is None:
            return [(0, 1.0), (0, 0.0), (0, 0.0), (0, 0.0)]
        a, b, c = (self.points[i] for i in polys[index])
        area = ((b - a).cross(c - a)).length or 1e-12
        wa = ((b - near).cross(c - near)).length / area
        wb = ((c - near).cross(a - near)).length / area
        wc = max(0.0, 1.0 - wa - wb)
        sums = {}
        for corner, cw in zip(polys[index], (wa, wb, wc)):
            for bone, bw in self.weights[corner]:
                if bw > 0:
                    sums[bone] = sums.get(bone, 0.0) + bw * cw
        best = sorted(sums.items(), key=lambda x: -x[1])[:4]
        total = sum(w for b, w in best) or 1.0
        best = [(b, w / total) for b, w in best]
        while len(best) < 4:
            best.append((0, 0.0))
        return best

    def posed(self, turns):
        # each bone's skinning matrix (the player's space, bind pose to a pose) for a pose: turns is {bone name:
        # rotation Matrix (3x3, the player's axes) about the bone's own joint}; children follow their parents
        world = [self.to_root @ b.inverted() for b in self.bind]  # (each bone's place in the bind pose)
        posed = []
        for i, name in enumerate(self.bones):
            pname = self.parent[i]
            if pname in self.bones:
                j = self.bones.index(pname)
                m = posed[j] @ (world[j].inverted() @ world[i])
            else:
                m = world[i].copy()
            if name in turns:
                joint = m.to_translation()
                m = Matrix.Translation(joint) @ turns[name].to_4x4() @ Matrix.Translation(-joint) @ m
            posed.append(m)
        return [posed[i] @ world[i].inverted() for i in range(len(self.bones))]

    @staticmethod
    def skin(p, weights, skins):
        return sum((skins[b] @ p * w for b, w in weights if w > 0), Vector((0, 0, 0)))
class Garment:
    # triangles by part, in the player's space, each turned to face outwards from a given middle line
    def __init__(self):
        self.parts = {}

    def tri(self, part, a, b, c, out_from):
        n = (b - a).cross(c - a)
        mid = (a + b + c) / 3
        if n.dot(mid - out_from(mid)) < 0:
            b, c = c, b
        self.parts.setdefault(part, []).append((a.copy(), b.copy(), c.copy()))

    def quad(self, part, a, b, c, d, out_from):
        self.tri(part, a, b, c, out_from)
        self.tri(part, a, c, d, out_from)

    def write(self, out, name, body, adjust=None):
        # <name>_skin.txt: "p Part", then each triangle's three corners: "v x y z  b0 w0 b1 w1 b2 w2 b3 w3"
        # (the body mesh's own space; bones by the body's order)
        lines = ["# skin of " + name + ": the body's bones " + " ".join(body.bones)]
        count = 0
        for part, tris in self.parts.items():
            lines.append("p " + part)
            for t in tris:
                for p in t:
                    m = body.to_mesh @ p
                    w = body.weights_at(p)
                    if adjust:
                        w = adjust(part, p, w)
                    lines.append("v %.7g %.7g %.7g  %d %.4f %d %.4f %d %.4f %d %.4f" % (m.x, m.y, m.z, w[0][0], w[0][1], w[1][0], w[1][1], w[2][0], w[2][1], w[3][0], w[3][1]))
                count += 1
        with open(os.path.join(out, name + "_skin.txt"), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")
        print("IoV skin triangles:", count)

    def write_objects(self, out, name, body, objects, adjust=None):
        # the skin from Blender objects laid in the player's space as they are (painted: each corner with its place
        # on the picture): "p Part", then each triangle's corners "v x y z  b0 w0 b1 w1 b2 w2 b3 w3  u v  nx ny nz"
        lines = ["# skin of " + name + ": the body's bones " + " ".join(body.bones)]
        count = 0
        for ob in objects:
            me = ob.data
            uv = me.uv_layers.active.data if me.uv_layers.active else None
            lines.append("p " + ob.name)
            cache = {}
            for poly in me.polygons:
                corners = list(poly.loop_indices)
                fan = [(corners[0], corners[k], corners[k + 1]) for k in range(1, len(corners) - 1)]
                for tri in fan:
                    for li in tri:
                        vi = me.loops[li].vertex_index
                        p = me.vertices[vi].co.copy()
                        if vi not in cache:
                            w = body.weights_at(p)
                            if adjust:
                                w = adjust(ob.name, p, w)
                            cache[vi] = w
                        w = cache[vi]
                        m = body.to_mesh @ p
                        u, v = (uv[li].uv[0], uv[li].uv[1]) if uv else (0.0, 0.0)
                        # its normal as shaded (smooth, hard at creases: _iov.smooth_shading), in the body mesh's space
                        n = (body.to_mesh.to_3x3() @ me.corner_normals[li].vector).normalized()
                        lines.append("v %.7g %.7g %.7g  %d %.4f %d %.4f %d %.4f %d %.4f  %.5f %.5f  %.4f %.4f %.4f" % (m.x, m.y, m.z, w[0][0], w[0][1], w[1][0], w[1][1], w[2][0], w[2][1], w[3][0], w[3][1], u, v, n.x, n.y, n.z))
                    count += 1
        with open(os.path.join(out, name + "_skin.txt"), "w", encoding="utf-8", newline="\n") as f:
            f.write("\n".join(lines) + "\n")
        print("IoV skin triangles:", count)
    def lay(self, materials, link, bmesh_mod, flat_turn):
        # the same shapes as Blender objects (one a part), for the thing on the ground and its icon, laid as
        # flat_turn says (a Matrix from the player's space to Blender's)
        for part, tris in self.parts.items():
            bm = bmesh_mod.new()
            for t in tris:
                vs = [bm.verts.new(flat_turn @ p) for p in t]
                try:
                    bm.faces.new(vs)
                except ValueError:
                    pass
            bmesh_mod.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
            link(part, bm, materials[part], smooth=False)

def lean_to(weights, bone, k):
    # weights moved by k (0..1) towards one bone alone; the four strongest kept
    sums = {}
    for b, w in weights:
        if w > 0:
            sums[b] = sums.get(b, 0.0) + w * (1 - k)
    sums[bone] = sums.get(bone, 0.0) + k
    best = sorted(sums.items(), key=lambda x: -x[1])[:4]
    total = sum(w for b, w in best) or 1.0
    best = [(b, w / total) for b, w in best]
    while len(best) < 4:
        best.append((0, 0.0))
    return best

def ring_loft(g, part, rings, out_from, closed=True):
    # quads between rings of points (each ring the same count), in order
    for r0, r1 in zip(rings, rings[1:]):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            g.quad(part, r0[i], r0[j], r1[j], r1[i], out_from)
