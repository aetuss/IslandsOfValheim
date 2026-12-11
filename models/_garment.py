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
        self.points, self.weights, self.bones, self.at, self.faces, self._bvh = [], [], [], {}, [], {}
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
            self._bvh[key] = BVHTree.FromPolygons([tuple(p) for p in self.points], polys)
        return self._bvh[key]

    def outermost(self, origin, direction, bones, far=1.0):
        # how far from origin, along direction, the body's outermost surface is (0: none)
        d = direction.normalized()
        hit = self.surface(bones).ray_cast(origin + d * far, -d, far)
        return (far - hit[3]) if hit[0] is not None else 0.0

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
    def weights_at(self, p, k=6):
        # the weights of the nearest body points, nearer ones counting more; the four strongest bones kept
        found = self.tree.find_n(p, k)
        sums = {}
        for (q, i, dist) in found:
            w = 1.0 / max(dist, 0.005) ** 2
            for b, bw in self.weights[i]:
                if bw > 0:
                    sums[b] = sums.get(b, 0.0) + bw * w
        best = sorted(sums.items(), key=lambda x: -x[1])[:4]
        total = sum(w for b, w in best) or 1.0
        best = [(b, w / total) for b, w in best]
        while len(best) < 4:
            best.append((0, 0.0))
        return best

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

    def write(self, out, name, body):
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
                    lines.append("v %.7g %.7g %.7g  %d %.4f %d %.4f %d %.4f %d %.4f" % (m.x, m.y, m.z, w[0][0], w[0][1], w[1][0], w[1][1], w[2][0], w[2][1], w[3][0], w[3][1]))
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

def ring_loft(g, part, rings, out_from, closed=True):
    # quads between rings of points (each ring the same count), in order
    for r0, r1 in zip(rings, rings[1:]):
        n = len(r0)
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            g.quad(part, r0[i], r0[j], r1[j], r1[i], out_from)
