# What the mod's model scripts share (models/<name>.py import it; build-models.ps1 skips files starting with _).
# Valheim's look (the user's, 2026-12-11): few sides, thick shapes, matt, a little uneven as if made by hand;
# a few hundred to about a thousand triangles, as the game's own small things.
import bpy, bmesh, math, os, sys, random, colorsys
from mathutils import Vector, Matrix

TAU = math.tau

def begin():
    out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return out

def scene():
    return bpy.context.scene

def srgb(c):
    return tuple(x ** 2.2 for x in c)

def tame(colour, glowing=False):
    # the game's palette: dirty mid-values, nothing pure (Fable's review of the set, 2026-12-11: mint, lemon, pure
    # white and neon orange read as another game). Saturation at most 0.55, value between 0.12 and 0.82; a part with
    # a light of its own (runes, embers) may go to 0.75 and 0.95.
    h, s, v = colorsys.rgb_to_hsv(*colour)
    s = min(s, 0.75 if glowing else 0.55)
    v = max(0.12, min(v, 0.95 if glowing else 0.82))
    return colorsys.hsv_to_rgb(h, s, v)

# The shared materials (one wood, one leather... for every model: Fable's review), as (colour, roughness, metallic)
WOOD = ((0.50, 0.35, 0.21), 0.88, 0.0)
DARK_WOOD = ((0.36, 0.25, 0.16), 0.88, 0.0)
LEATHER = ((0.36, 0.24, 0.15), 0.82, 0.0)
DARK_LEATHER = ((0.24, 0.16, 0.10), 0.82, 0.0)
IRON = ((0.32, 0.31, 0.30), 0.55, 0.65)
BRONZE = ((0.62, 0.46, 0.26), 0.50, 0.75)
GOLD = ((0.76, 0.60, 0.30), 0.45, 0.80)
ROPE = ((0.56, 0.48, 0.34), 1.0, 0.0)
CLAY = ((0.52, 0.34, 0.22), 0.88, 0.0)
LINEN = ((0.62, 0.58, 0.49), 0.95, 0.0)
BONE = ((0.78, 0.73, 0.62), 0.75, 0.0)
WOOL_BLUE = ((0.22, 0.26, 0.32), 0.92, 0.0)

# ---- marks: small detail painted into the texture, not modelled (models/_paint.py paints them; Fable's review:
# salt cubes, rivets, rune sticks and thorns as tiny geometry shimmered and looked glued on). Positions in the
# model's own space, metres; part: a word of the material's name to keep the mark on; facing: only where the
# surface faces about that way; glow: the mark gives light (the glow map) ----
def dots(near, radius, count, size, colour, glow=None, part=None, facing=None, **more):
    return dict(kind="dots", near=near, radius=radius, count=count, size=size, colour=colour, glow=glow, part=part, facing=facing, **more)

def stroke(points, width, colour, glow=None, part=None, facing=None, **more):
    # (more: facing_min, how square to facing the surface must be, 0.35; depth, how far off the surface the
    # stroke may run, 0.012)
    return dict(kind="stroke", points=points, width=width, colour=colour, glow=glow, part=part, facing=facing, **more)

def patch(near, radius, colour, strength=0.7, part=None, facing=None, multiply=False, glow=None, **more):
    return dict(kind="patch", near=near, radius=radius, colour=colour, strength=strength, part=part, facing=facing, multiply=multiply, glow=glow, **more)

def band(axis, lo, hi, colour, strength=1.0, part=None, glow=None, facing=None, **more):
    return dict(kind="band", axis=axis, lo=lo, hi=hi, colour=colour, strength=strength, part=part, glow=glow, facing=facing, **more)

def glyph(origin, u, v, strokes, scale, width, colour, glow=None, part=None, facing=None):
    # strokes drawn in a flat square (-1..1 both ways) laid on the model: origin its middle, u and v its two ways
    o, u, v = Vector(origin), Vector(u).normalized(), Vector(v).normalized()
    return [stroke([tuple(o + u * x * scale + v * y * scale) for (x, y) in s], width, colour, glow, part, facing) for s in strokes]

# ---- a garment's look on the ground: folded or rolled, as the game's own drop a bundle (Fable's second review,
# 2026-12-12: our vest and trousers lay as body-sized hollow shells) ----
def slab(centre, w, d, h, sides=16, square=3.0, sag=0.0):
    # a soft folded layer: a rounded rectangle (a superellipse, square the more the larger), its top a little domed
    c = Vector(centre)
    bm = bmesh.new()
    def ring(z, k):
        out = []
        for i in range(sides):
            a = TAU * i / sides
            ca, sa = math.cos(a), math.sin(a)
            x = w / 2 * k * math.copysign(abs(ca) ** (2 / square), ca)
            y = d / 2 * k * math.copysign(abs(sa) ** (2 / square), sa)
            out.append(bm.verts.new(c + Vector((x, y, z - sag * (x / w) ** 2))))
        return out
    rings = [ring(0.0, 0.94), ring(h * 0.5, 1.0), ring(h, 0.93)]
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bottom = bm.verts.new(c + Vector((0, 0, 0.0)))
    top = bm.verts.new(c + Vector((0, 0, h * 1.08)))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((rings[0][j], rings[0][i], bottom))
        bm.faces.new((rings[-1][i], rings[-1][j], top))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def roll(centre, length, radius, sides=12, flat=0.82, taper=0.9):
    # a rolled thing lying along x: a cylinder a little flattened, its ends rounded in
    c = Vector(centre)
    prof = [(0.0, -length / 2), (radius * taper, -length / 2), (radius, -length / 2 + radius * 0.3), (radius, length / 2 - radius * 0.3), (radius * taper, length / 2), (0.0, length / 2)]
    bm = lathe(prof, sides)
    for v in bm.verts:
        x, y, z = v.co
        v.co = c + Vector((z, y, x * flat + radius * flat))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def turn_all(m, marks):
    # every part and every mark turned by the matrix m (a model made standing, laid down at the end)
    for ob in scene().objects:
        if ob.type == "MESH":
            ob.data.transform(m)
            ob.data.update()
    for mk in marks:
        for key in ("near",):
            if mk.get(key) is not None:
                mk[key] = tuple(m @ Vector(mk[key]))
        if mk.get("points") is not None:
            mk["points"] = [tuple(m @ Vector(p)) for p in mk["points"]]
        if mk.get("facing") is not None:
            mk["facing"] = tuple(m.to_3x3() @ Vector(mk["facing"]))
    return marks

def from_library(name, entry, glow=(0.0, 0.0, 0.0)):
    colour, roughness, metallic = entry
    return material(name, colour, roughness, metallic, glow)

def material(name, colour, roughness=0.9, metallic=0.0, glow=(0.0, 0.0, 0.0)):
    # colour as the game shows it (sRGB), kept in the game's palette (tame). The part's look in the game is this
    # material's: export writes it into <name>_looks.txt, which goes into the bundle, and the mod reads it there
    # (one place for a model's colours).
    colour = tame(colour, glowing=max(glow) > 0)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*srgb(colour), 1.0)
    b.inputs["Roughness"].default_value = roughness
    b.inputs["Metallic"].default_value = metallic
    m["iov_look"] = list(colour) + [1.0 - roughness, metallic] + list(glow)
    return m

def write_looks(out, name, looks=None, icon=None, size=None, length=None, fit=False, seat=None, held=False, stand=False):
    # One line a part: its name, then r g b (sRGB), gloss, metallic, glow r g b. From the parts' materials, or
    # given (part: (colour, gloss, metallic, glow)) for a script that makes its own. And "@icon x y z roll": where
    # the icon's eye is (Blender's axes, the way from the thing to the eye) and how far it leans (Unity draws the
    # icon, models/unity/IoVRender.cs, with the very materials the game uses; the mod skips the line).
    lines = []
    if looks:
        for part, (colour, gloss, metallic, glow) in looks.items():
            lines.append(" ".join([part] + ["%.4f" % x for x in list(colour) + [gloss, metallic] + list(glow)]))
    else:
        for ob in scene().objects:
            if ob.type != "MESH" or not ob.data.materials or "iov_look" not in ob.data.materials[0]:
                continue
            lines.append(" ".join([ob.name] + ["%.4f" % x for x in ob.data.materials[0]["iov_look"]]))
    if icon:
        lines.append("@icon " + " ".join("%.4f" % x for x in icon))
    if size:
        # its height in the game, in metres, for a model of another shape than the game's thing it dresses (the mod
        # then gives it a box of its own shape to rest on); without it, as tall as that thing
        lines.append("@size %.4f" % size)
    if length:
        # or its longest side, for a flat thing (a feather: its height is only its thickness)
        lines.append("@length %.4f" % length)
    if fit:
        # a hat: seated in its "attach" child where the game's hat was, its own size (the mod: Models.Dress)
        lines.append("@fit 1")
    if stand:
        # a hat that stands on the ground as worn, on a flat box under its bottom (the mod: Models.Dress; Fable's third
        # review: lying on its face the bicorne was a navy almond)
        lines.append("@stand 1")
    if held:
        # made as held, in the game's tool's "attach" space: put there as it is (the mod: Models.Dress)
        lines.append("@held 1")
    if seat:
        # where its bottom's middle goes in the hat's space (Unity's axes: y up, +z the face's way; metres)
        lines.append("@seat %.4f %.4f %.4f" % tuple(seat))
    with open(os.path.join(out, name + "_looks.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
def link(name, bm, mat, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    scene().collection.objects.link(ob)
    return ob

def lathe(profile, segments, twist=0.0, wobble=None, caps=True):
    # profile: (radius, height) bottom to top, turned round the up axis
    bm = bmesh.new()
    rings = []
    for (r, z) in profile:
        ring = []
        for i in range(segments):
            a = TAU * i / segments + twist * z
            rr = r * (wobble(a, z) if wobble else 1.0)
            ring.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), z)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for i in range(segments):
            j = (i + 1) % segments
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if caps:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def tube(points, radius, sides=4, closed=False):
    bm = bmesh.new()
    rings = []
    n = len(points)
    for k, p in enumerate(points):
        p = Vector(p)
        if closed:
            d = (Vector(points[(k + 1) % n]) - Vector(points[(k - 1) % n])).normalized()
        else:
            d = (Vector(points[min(k + 1, n - 1)]) - Vector(points[max(k - 1, 0)])).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4:
            u = d.cross(Vector((1, 0, 0)))
        u.normalize()
        v = d.cross(u)
        rings.append([bm.verts.new(p + (u * math.cos(TAU * s / sides) + v * math.sin(TAU * s / sides)) * radius) for s in range(sides)])
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for a, b in pairs:
        for s in range(sides):
            t = (s + 1) % sides
            bm.faces.new((a[s], a[t], b[t], b[s]))
    if not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def flat_tube(points, radii, normal=(0.0, 1.0, 0.0), sides=6, closed=False):
    # A tube along points lying in one plane (normal: the plane's), each ring its own radius; its rings keep
    # their turn along the way (tube's turn by the up axis twists where the way runs upright).
    bm = bmesh.new()
    rings = []
    n = len(points)
    up = Vector(normal).normalized()
    for k, p in enumerate(points):
        p = Vector(p)
        if closed:
            d = (Vector(points[(k + 1) % n]) - Vector(points[(k - 1) % n])).normalized()
        else:
            d = (Vector(points[min(k + 1, n - 1)]) - Vector(points[max(k - 1, 0)])).normalized()
        v = d.cross(up).normalized()
        r = radii[k] if isinstance(radii, (list, tuple)) else radii
        rings.append([bm.verts.new(p + (up * math.cos(TAU * s / sides + TAU / (2 * sides)) + v * math.sin(TAU * s / sides + TAU / (2 * sides))) * r) for s in range(sides)])
    pairs = list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else [])
    for a, b in pairs:
        for s in range(sides):
            t = (s + 1) % sides
            bm.faces.new((a[s], a[t], b[t], b[s]))
    if not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm
def box(centre, size, turn=0.0):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        x, y, z = v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]
        c, s = math.cos(turn), math.sin(turn)
        v.co = Vector((centre[0] + x * c - y * s, centre[1] + x * s + y * c, centre[2] + z))
    return bm

def merge(bms):
    out_bm = bmesh.new()
    for bm in bms:
        me = bpy.data.meshes.new("tmp")
        bm.to_mesh(me)
        bm.free()
        out_bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    return out_bm

def triangles():
    return sum(sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in scene().objects if ob.type == "MESH")

def fix_normals():
    # Every closed piece turned to face outwards (the game draws only a face's front: one turned inwards shows
    # unlit, the sky's blue; Blender's previews light both sides and hid it: the charm, 2026-12-11). Faces with no
    # area dropped. Returns how many pieces had to be turned.
    turned = 0
    for ob in scene().objects:
        if ob.type != "MESH":
            continue
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-7, edges=bm.edges[:])
        bm.faces.ensure_lookup_table()
        seen = set()
        for start in bm.faces:
            if start in seen:
                continue
            island, todo = [], [start]
            seen.add(start)
            while todo:
                f = todo.pop()
                island.append(f)
                for e in f.edges:
                    for g in e.link_faces:
                        if g not in seen:
                            seen.add(g)
                            todo.append(g)
            closed = all(len(e.link_faces) == 2 for f in island for e in f.edges)
            if not closed:
                continue
            centre = Vector((0, 0, 0))
            for f in island:
                centre += f.calc_center_median()
            centre /= len(island)
            volume = sum((f.calc_center_median() - centre).dot(f.normal) * f.calc_area() for f in island)
            if volume < 0:
                bmesh.ops.reverse_faces(bm, faces=island)
                turned += 1
        bm.to_mesh(ob.data)
        bm.free()
        ob.data.update()
    return turned

def smooth_shading(objects=None, angle=45.0):
    # one rule for every model: smooth, hard only at real creases (Fable's review: some models smooth, others cut like
    # gems, side by side they looked like different games)
    for ob in (objects if objects is not None else scene().objects):
        if ob.type != "MESH":
            continue
        for p in ob.data.polygons:
            p.use_smooth = True
        ob.data.set_sharp_from_angle(angle=math.radians(angle))

def export(out, name, icon_from=(0.40, -0.60, 0.36), icon_roll=-20.0, size=None, length=None, fit=False, seat=None, texture=128, painted=False, turn_outwards=True, marks=None, held=False, grain=1.0, density=1.0, stand=False, shine=False):
    print("IoV model triangles:", triangles())
    if turn_outwards:  # (not for a garment lying with both sides of its cloth drawn: its two sides make closed pieces)
        print("IoV normals: pieces turned outwards:", fix_normals())
    smooth_shading()  # (before the painting: its shading follows the normals)
    if not painted:
        # its painted texture (and the unwrapping it needs, which the fbx carries): _paint.py
        from _paint import paint
        paint(out, name, texture, marks=marks, grain=grain, density=density, shine=shine)
    write_looks(out, name, icon=list(icon_from) + [icon_roll], size=size, length=length, fit=fit, seat=seat, held=held, stand=stand)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", add_leaf_bones=False)  # (the normals themselves: smooth, hard at creases)

def export_icon_shape(out, name, objects):
    # A garment's icon drawn from its worn shape, not from its bundle on the ground (the user's, 2026-12-12: the
    # trousers and the cape showed in the inventory as two rolls, where the game's own show the garment): its worn
    # parts (the body's space: y up, +z its front) stood up in Blender's (z up, -y the front) and centred, written as
    # <name>_iconshape.fbx; Unity draws the icon from it (IoVRender.Icons), it goes in no bundle. The icon's view is
    # export's icon_from, seen against this shape.
    turn = Matrix.Rotation(math.radians(90.0), 4, "X")
    for ob in objects:
        ob.data.transform(turn)
        ob.data.update()
    lo = Vector((min(v.co[i] for ob in objects for v in ob.data.vertices) for i in range(3)))
    hi = Vector((max(v.co[i] for ob in objects for v in ob.data.vertices) for i in range(3)))
    middle = (lo + hi) / 2
    for ob in objects:
        ob.data.transform(Matrix.Translation(-middle))
        ob.data.update()
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objects:
        ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + "_iconshape.fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", add_leaf_bones=False)

def _look_at(cam, at, target, roll=0.0):
    cam.location = at
    e = (Vector(target) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    if roll:
        e.rotate_axis("Z", math.radians(roll))
    cam.rotation_euler = e

def pictures(out, name, centre, size):
    # One picture as the game draws faces: only their fronts, so anything turned the wrong way shows (for me to
    # look at). How it looks in the game, and its icon, Unity draws (models/unity/IoVRender.cs).
    sc = scene()
    k = size / 0.22
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.lens = 85
    cam = bpy.data.objects.new("Camera", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x = 480
    sc.render.resolution_y = 480
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.show_backface_culling = True
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    _look_at(cam, (0.55 * k, -0.75 * k, centre[2] + 0.40 * k), centre)
    sc.render.filepath = os.path.join(out, name + "_check.png")
    bpy.ops.render.render(write_still=True)
    print("IoV model done:", out)