# What the two Valhalla armour sets share (the Einherjar's and the Raven's, Brokkr's goods: the user's, 2026-12-13):
# the head measured in the hat's space for a helmet, a proof picture as worn on the game's body, and the cape on the
# game's cape cloth made as the Seafarer's is (models/seafarercape.py), its length, width and hem its own.
import os, math
import bpy, bmesh
from mathutils import Vector, Matrix
from _iov import material, link, scene
from _garment import _tree, _world

# ---- the head, in the hat's space (Helmet_attach: y up, +z the face's way, metres; Blender's axes for a hat are
# x, y = -z, z = y: models/brimharpoon.py, models/captainhat.py) ----
def head_points(body):
    nodes = _tree()
    path = [k for k in nodes if k.endswith("/Helmet_attach")][0]
    inv = _world(nodes, path).inverted()
    head = [inv @ p for i, p in enumerate(body.points) if body.bone(i) in (5, 6)]
    rest = [inv @ p for i, p in enumerate(body.points) if body.bone(i) not in (5, 6)]
    # (in Blender's axes for the hat)
    flip = lambda p: Vector((p.x, -p.z, p.y))
    return [flip(p) for p in head], [flip(p) for p in rest]

def reach(points, z, angle, band=0.012, spread=0.35, sy=1.0):
    # how far out from the up axis the points reach at height z towards angle (0: the face's way, -y), within a band
    # of heights and a spread of angles; y measured squeezed by sy (an oval)
    d = Vector((math.sin(angle), -math.cos(angle)))
    best = 0.0
    for p in points:
        if abs(p.z - z) > band:
            continue
        q = Vector((p.x, p.y / sy))
        if q.length < 1e-6:
            continue
        if q.normalized().dot(d) < math.cos(spread):
            continue
        best = max(best, q.dot(d))
    return best

def seat_of(objects):
    # the hat's seat: where its bottom's middle goes in the hat's space (Unity's axes), as it was made there
    vs = [o.matrix_world @ v.co for o in objects for v in o.data.vertices]
    lo = Vector((min(v[i] for v in vs) for i in range(3)))
    hi = Vector((max(v[i] for v in vs) for i in range(3)))
    return ((lo.x + hi.x) / 2, lo.z, -(lo.y + hi.y) / 2)

# ---- which leg a point of a pair of trousers belongs to: by the leg it was made round, not by which side of the
# middle it lies (a boot's inner back reached 3 mm past the middle, took the other leg's weights, and a sheet of
# leather stretched between the legs in a stride, the 2026-12-14 tour) ----
class LegSides:
    def __init__(self, g):
        self.g, self.side, self.before = g, {}, {}

    @staticmethod
    def key(p):
        return (round(p.x, 4), round(p.y, 4), round(p.z, 4))

    def start(self):
        self.before = {part: len(tris) for part, tris in self.g.parts.items()}

    def done(self, left):
        for part, tris in self.g.parts.items():
            for tri in tris[self.before.get(part, 0):]:
                for p in tri:
                    self.side[self.key(p)] = left

    def left(self, p):
        # True for the left leg's, False for the right's, None if it was made round neither (the seat); found by the
        # nearest point made (the mesh's points are single floats: a rounded key could miss)
        if not hasattr(self, "_tree"):
            from mathutils import kdtree
            keys = list(self.side.keys())
            self._keys = keys
            self._tree = kdtree.KDTree(len(keys))
            for i, k in enumerate(keys):
                self._tree.insert(k, i)
            self._tree.balance()
        if not self._keys:
            return None
        co, i, d = self._tree.find(p)
        return self.side[self._keys[i]] if d < 2e-4 else None

# ---- a cape on the game's cape cloth (as models/seafarercape.py: one layer, one piece, hung behind the shoulders
# where the game's cape is held; Models.WearCape) ----
CAPE_TORSO = {0, 1, 2, 3, 4, 7, 26}

class Cape:
    # (as wide as the game's cape and hardly flaring: its cloth holds the top from the neck to the shoulder blades,
    # 25 cm either side, and lets the rest hang to the calves as wide. Ours flared to 46 cm a side at the hem: the
    # cloth gathered the spare width into folds that showed their inside, and stood off the back, the user saw,
    # 2026-12-17; the game's measured from the rig dump, CapeLinen's selection)
    # (ten rows to a cape, as the Seafarer's: further apart than the cloth's reduction distance, 0.077 of the cape's
    # height (MagicaCloth's VirtualMesh.Reduction: simpleDistance times the mesh's longest side), so the cloth joins its
    # points only across, never down as well. What tore the 2.4.1 build's capes in two was elsewhere: the cloth dropped
    # the parts of them far from the game's cape's points, Models.Surrounded)
    def __init__(self, body, top=1.72, hem=0.66, rows=10, cols=8, width=(0.27, 0.13), hem_of=None, puff=None, folds=0.018, clear=0.0):
        # hem_of(u): the hem's height across (u -1 the right .. 1 the left), for a ragged one; puff(t): how much further
        # off the back at t down it (a fur mantle's top standing out); clear: metres more off the back, for a cape worn
        # over armour that stands out from the body (the Valhalla sets' scales and plates, the user saw them through it)
        self.body, self.top, self.hem, self.rows, self.cols = body, top, hem, rows, cols
        self.width, self.hem_of, self.puff, self.folds, self.clear = width, hem_of, puff, folds, clear
        self.grid = [[self.point(r, c) for c in range(cols + 1)] for r in range(rows + 1)]

    def back_of(self, x, y):
        # (the cloth hangs straight down from what stands out above it and beside it, the buttocks: never into the gap
        # between the legs, where nothing is met; it dipped there, its middle a hand's breadth into the body, and the
        # chest's back tab stood 15 cm through it, the user saw, 2026-12-14)
        zs = []
        for dx in (-0.05, 0.0, 0.05):
            for dy in (0.0, 0.08, 0.16):
                r = self.body.outermost(Vector((x + dx, y + dy, 0.0)), Vector((0.0, 0.0, -1.0)), CAPE_TORSO | {8, 27, 45, 49}, far=0.6)
                if r > 0:
                    zs.append(-r)
        return min(zs) if zs else -0.10

    def point(self, r, c):
        t = r / self.rows
        u = c / self.cols * 2.0 - 1.0
        x = u * (self.width[0] + self.width[1] * t ** 0.8)
        y_top = self.top - 0.17 * u * u
        hem = self.hem_of(u) if self.hem_of else self.hem
        y = y_top + (hem - y_top) * t
        z = self.back_of(x, y) - 0.035 - self.clear - 0.07 * t
        z -= self.folds * math.sin(u * 4.5 * math.pi / 2) * t
        if self.puff:
            z -= self.puff(t)
        return Vector((x, y, z))

    def lay(self, g, part):
        outward = lambda m: m + Vector((0.0, 0.0, 0.3))
        for r in range(self.rows):
            for c in range(self.cols):
                g.quad(part, self.grid[r][c], self.grid[r][c + 1], self.grid[r + 1][c + 1], self.grid[r + 1][c], outward)

    def unwrap(self, objects):
        # one piece, flat as it hangs, seen from behind: each point one place on the picture (the game joins the
        # triangles' corners into one cloth by place and picture)
        lo = min(min(p.y for p in row) for row in self.grid)
        for o in objects:
            uv = o.data.uv_layers.new(name="UVMap")
            for loop in o.data.loops:
                p = o.data.vertices[loop.vertex_index].co
                uv.data[loop.index].uv = ((p.x + 0.5) / 1.0, (p.y - lo + 0.05) / (self.top - lo + 0.1))
            o["iov_keep_uv"] = True

    @staticmethod
    def weights(part, p, w):
        # all of it on the upper back's bones: the cloth moves the rest, as the game's cape
        return [(4, 0.5), (3, 0.5), (0, 0.0), (0, 0.0)] if p.y > 1.55 else [(3, 0.7), (2, 0.3), (0, 0.0), (0, 0.0)]

def look_rotation(at, target, up):
    # a camera at t looking at 	arget, its picture's up towards up (the body's space has y up, Blender's z:
    # to_track_quat's up is always Blender's own, and the side views came out lying down)
    z = (Vector(at) - Vector(target)).normalized()
    x = Vector(up).cross(z).normalized()
    y = z.cross(x)
    return Matrix((x, y, z)).transposed().to_euler()

# ---- a proof as worn (local only, IOV_PROOF): the game's body from the rig dump, with the garment, from about ----
def proof(body, name, hide, views, ortho, size=(600, 900), extra=None):
    folder = os.environ.get("IOV_PROOF")
    if not folder:
        return
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in body.points]
    for f in body.faces:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    skin_mat = material("IoV_ProofSkin", (0.72, 0.52, 0.42), 0.9)
    skin_mat.diffuse_color = (0.55, 0.36, 0.27, 1.0)
    link("ProofBody", bm, skin_mat, smooth=True)
    for o in hide:
        o.hide_render = True
    sc = scene()
    cam = bpy.data.objects.new("ProofCam", bpy.data.cameras.new("ProofCam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = ortho
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x, sc.render.resolution_y = size
    for nm, at, target in views:
        cam.location = at
        cam.rotation_euler = look_rotation(at, target, (0.0, 1.0, 0.0))
        sc.render.filepath = os.path.join(folder, name + "_" + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.data.objects["ProofBody"])
    bpy.data.objects.remove(cam)
    for o in hide:
        o.hide_render = False

def proof_hat(name, objects, head, ortho=0.6):
    # a helmet on the head (the head's points as a cloud of little cubes: the rig dump's body is in the player's
    # space, the hat in its own), from the front, the side, behind and three-quarters
    folder = os.environ.get("IOV_PROOF")
    if not folder:
        return
    bm = bmesh.new()
    for p in head:
        bmesh.ops.create_cube(bm, size=0.006, matrix=Matrix.Translation(p))
    skin_mat = material("IoV_ProofSkin", (0.72, 0.52, 0.42), 0.9)
    link("ProofHead", bm, skin_mat, smooth=False)
    sc = scene()
    cam = bpy.data.objects.new("ProofCam", bpy.data.cameras.new("ProofCam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = ortho
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "TEXTURE"
    sc.display.shading.show_backface_culling = True
    sc.render.resolution_x = sc.render.resolution_y = 600
    for nm, at in (("front", (0, -2, 0.02)), ("side", (2, 0, 0.02)), ("back", (0, 2, 0.02)), ("three", (1.3, -1.5, 0.7))):
        cam.location = at
        cam.rotation_euler = look_rotation(at, (0.0, 0.0, 0.0), (0.0, 0.0, 1.0))
        sc.render.filepath = os.path.join(folder, name + "_" + nm + ".png")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(bpy.data.objects["ProofHead"])
    bpy.data.objects.remove(cam)
