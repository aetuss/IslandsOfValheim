# A boss's own body made on the game's creature's skeleton ("path 2", the user's choice, 2026-12-12: nothing of
# the game's creature seen). The skeleton comes from the mod's rig dump (src/RigDump.cs, DebugLog on:
# BepInEx/config/IoV_rig/<boss>.txt), kept outside the repository (it is the game's): IOV_RIG, or %USERPROFILE%\vhm\rig.
# The creature's own body (read back from the graphics card, as the dump has it) is only measured: how big it is,
# how sharp its picture is drawn, how its weights go; none of it goes into ours.
#
# Space: the creature prefab's own, without its scale (Unity's axes: metres, y up), as the garments' (_garment.py);
# written for the mod in the body mesh's own space (its bind poses work there): "<name>_skin.txt", each corner with
# four bones by the skin's own order, named on its first line (src/ModelsBody.cs maps them by name).
import os, math
from mathutils import Matrix, Vector, kdtree
from mathutils.bvhtree import BVHTree

RIG = os.environ.get("IOV_RIG") or os.path.join(os.path.expanduser("~"), "vhm", "rig")

def _local(pos, eul, scl):
    r = Matrix.Rotation(math.radians(eul[1]), 4, 'Y') @ Matrix.Rotation(math.radians(eul[0]), 4, 'X') @ Matrix.Rotation(math.radians(eul[2]), 4, 'Z')
    return Matrix.Translation(pos) @ r @ Matrix.Diagonal((scl[0], scl[1], scl[2], 1.0))

class Rig:
    def __init__(self, dump="IoV_Ketill", renderer="Cube.001"):
        self.nodes, self.order = {}, []
        self.bones, self.parent, self.bind, self.at = [], [], [], {}
        self.points, self.normals, self.uvs, self.faces, self.weights = [], [], [], [], []
        self.textures = []
        section = None
        for line in open(os.path.join(RIG, dump + ".txt"), encoding="utf-8"):
            f = line.split()
            if not f:
                continue
            if line.startswith("# "):
                if f[1] in ("tree", "rigid", "cloth", "creature", "materials"):
                    section = f[1]
                elif f[1] == "skinned":
                    section = "skin" if f[2] == renderer else "other"
                continue
            if f[0] == "node":
                parts = [p.strip() for p in line[5:].split("|")]
                self.nodes[parts[0]] = ([float(x) for x in parts[1].split()], [float(x) for x in parts[2].split()], [float(x) for x in parts[3].split()])
                self.order.append(parts[0])
            elif f[0] == "material" and section == "materials":
                self.textures.append(line.strip())
            elif section != "skin":
                continue
            elif f[0] == "bone":
                self.bones.append(f[2])
                self.parent.append(f[4] if f[3] == "parent" else "-")
                if "at" in f:
                    k = f.index("at")
                    self.at[f[2]] = Vector([float(x) for x in f[k + 1:k + 4]])
                k = f.index("bind")
                v = [float(x) for x in f[k + 1:k + 17]]
                self.bind.append(Matrix([[v[c * 4 + r] for c in range(4)] for r in range(4)]))  # (column by column)
            elif f[0] == "v":
                self.points.append(Vector([float(x) for x in f[1:4]]))
                if len(f) >= 8:
                    self.normals.append(Vector([float(x) for x in f[5:8]]))
            elif f[0] == "t":
                self.uvs.append((float(f[1]), float(f[2])))
            elif f[0] == "f":
                self.faces.append((int(f[1]), int(f[2]), int(f[3])))
            elif f[0] == "w":
                self.weights.append([(int(f[1 + 2 * k]), float(f[2 + 2 * k])) for k in range(4)])
        path = next(p for p in self.order if p.endswith("/" + renderer))
        self.to_root = self.world(path)
        self.to_mesh = self.to_root.inverted()
        self.points = [self.to_root @ p for p in self.points]  # (the creature's own body, measured only)
        self.normals = [(self.to_root.to_3x3() @ n).normalized() for n in self.normals]
        self.index = {n: i for i, n in enumerate(self.bones)}

    def world(self, path):
        # a node's place in the prefab's space (its own scale left out, as the dump's "at")
        parts = path.split("/")
        m = Matrix.Identity(4)
        for i in range(2, len(parts) + 1):
            m = m @ _local(*self.nodes["/".join(parts[:i])])
        return m

    def node(self, name):
        # a node's place by its last name (a bone's end, an attach point)
        path = next(p for p in self.order if p.split("/")[-1] == name)
        return self.world(path).to_translation()

    def bone_world(self, i):
        # a bone's place and turn in the bind pose (the prefab's space)
        return self.to_root @ self.bind[i].inverted()

    def has_body(self):
        return len(self.points) > 0 and len(self.faces) > 0

    # ---- the game's body, measured ----
    def height(self):
        return max(p.y for p in self.points) - min(p.y for p in self.points)

    def surface_area(self):
        return sum(((self.points[b] - self.points[a]).cross(self.points[c] - self.points[a])).length / 2 for a, b, c in self.faces)

    def uv_area(self):
        def area(a, b, c):
            (x1, y1), (x2, y2), (x3, y3) = self.uvs[a], self.uvs[b], self.uvs[c]
            return abs((x2 - x1) * (y3 - y1) - (x3 - x1) * (y2 - y1)) / 2
        return sum(area(*f) for f in self.faces) if self.uvs else 0.0

    def density(self, texture, scale=1.0):
        # texels per metre on its body, as the game shows it at this scale (one picture of texture x texture)
        a = self.surface_area() * scale * scale
        return math.sqrt(self.uv_area() * texture * texture / a) if a > 0 else 0.0

    def bone_of(self, i):
        return max(self.weights[i], key=lambda bw: bw[1])[0]

    def weights_near(self, p, bones=None):
        # the game's body's weights right under p (its nearest surface point's triangle, mixed as p lies on it),
        # only from the triangles whose corners lean on those bones (a chain: an arm's own, never the torso's)
        key = frozenset(bones) if bones else None
        if not hasattr(self, "_trees"):
            self._trees = {}
        if key not in self._trees:
            polys = [f for f in self.faces if key is None or all(self.bone_of(i) in key for i in f)]
            self._trees[key] = (BVHTree.FromPolygons([tuple(q) for q in self.points], polys), polys)
        tree, polys = self._trees[key]
        near, normal, index, dist = tree.find_nearest(p)
        if near is None:
            return None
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
        return norm4(sums)

def outwards(bm):
    # a closed part's every island facing out: Blender's recalc_face_normals took some cloths' insides for their outsides
    # (Ketill's mantle, 2026-12-22: the game drew only its far side)
    seen_ = set()
    turned = 0
    for f0 in list(bm.faces):
        if f0 in seen_:
            continue
        island, todo = [], [f0]
        seen_.add(f0)
        while todo:
            f = todo.pop()
            island.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen_:
                        seen_.add(g)
                        todo.append(g)
        vol = 0.0
        for f in island:
            vs = [v.co for v in f.verts]
            for k in range(1, len(vs) - 1):
                vol += vs[0].dot(vs[k].cross(vs[k + 1]))
        if vol < 0:
            turned += 1
            for f in island:
                f.normal_flip()
    return turned

def norm4(sums):
    best = sorted(sums.items(), key=lambda x: -x[1])[:4]
    best = [(b, w) for b, w in best if w > 0.004]
    total = sum(w for b, w in best) or 1.0
    best = [(b, w / total) for b, w in best]
    while len(best) < 4:
        best.append((0, 0.0))
    return best

def write_skin(out, name, rig, objects, weights_of, part_of=None, extra=()):
    # <name>_skin.txt: its bones by name on the first line; "p Part", then each triangle's corners
    # "v x y z  b0 w0 b1 w1 b2 w2 b3 w3  u v  nx ny nz" in the body mesh's space (weights_of(ob, vertex index) gives
    # the four (bone index, weight) of a corner). A part an object's material each (part_of(material): its name), or
    # the object's name.
    # extra: joints of its own the creature hasn't, (name, the bone it hangs on, its place); weighed by their indices
    # after the creature's; "b Name Parent x y z" lines, in the body mesh's space (src/ModelsBody.cs makes them)
    lines = ["# skin of " + name + ": the body's bones " + " ".join(list(rig.bones) + [e[0] for e in extra])]
    for n, up, at in extra:
        lines.append("b %s %s %.7g %.7g %.7g" % ((n, up) + tuple(rig.to_mesh @ at)))
    count = 0
    for ob in objects:
        me = ob.data
        uv = me.uv_layers.active.data if me.uv_layers.active else None
        slots = range(len(me.materials)) if part_of and len(me.materials) > 0 else [None]
        for slot in slots:
          lines.append("p " + (part_of(me.materials[slot]) if slot is not None else ob.name))
          for poly in me.polygons:
            if slot is not None and poly.material_index != slot:
                continue
            corners = list(poly.loop_indices)
            for tri in [(corners[0], corners[k], corners[k + 1]) for k in range(1, len(corners) - 1)]:
                for li in tri:
                    vi = me.loops[li].vertex_index
                    w = weights_of(ob, vi)
                    m = rig.to_mesh @ me.vertices[vi].co
                    u, v = (uv[li].uv[0], uv[li].uv[1]) if uv else (0.0, 0.0)
                    n = (rig.to_mesh.to_3x3() @ me.corner_normals[li].vector).normalized()
                    lines.append("v %.7g %.7g %.7g  %d %.4f %d %.4f %d %.4f %d %.4f  %.5f %.5f  %.4f %.4f %.4f" % (m.x, m.y, m.z, w[0][0], w[0][1], w[1][0], w[1][1], w[2][0], w[2][1], w[3][0], w[3][1], u, v, n.x, n.y, n.z))
                count += 1
    with open(os.path.join(out, name + "_skin.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print("IoV skin triangles:", count)
