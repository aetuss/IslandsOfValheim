# What the mod's model scripts share (models/<name>.py import it; build-models.ps1 skips files starting with _).
# Valheim's look (the user's, 2026-12-11): few sides, thick shapes, matt, a little uneven as if made by hand;
# a few hundred to about a thousand triangles, as the game's own small things.
import bpy, bmesh, math, os, sys, random
from mathutils import Vector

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

def material(name, colour, roughness=0.9, metallic=0.0):
    # colour as the game shows it (sRGB, as Models.Look in the mod)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*srgb(colour), 1.0)
    b.inputs["Roughness"].default_value = roughness
    b.inputs["Metallic"].default_value = metallic
    return m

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

def export(out, name):
    print("IoV model triangles:", triangles())
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", add_leaf_bones=False)

def _lamp(name, energy, at, target, colour=(1, 1, 1)):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = colour
    data.size = 0.4
    ob = bpy.data.objects.new(name, data)
    ob.location = at
    ob.rotation_euler = (Vector(target) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    scene().collection.objects.link(ob)
    return ob

def _look_at(cam, at, target, roll=0.0):
    cam.location = at
    e = (Vector(target) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    if roll:
        e.rotate_axis("Z", math.radians(roll))
    cam.rotation_euler = e

def pictures(out, name, centre, size, icon_from=(0.40, -0.60, 0.36), icon_roll=-22.0, icon_scale=None):
    # Two previews (on a dark floor) and the inventory icon in the game's way: solid colours, lit from the upper
    # left, a dark line round it, leaning a little, filling the square. centre: the model's middle; size: its height.
    sc = scene()
    world = bpy.data.worlds.new("World")
    sc.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.06, 0.07, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.5
    k = size / 0.22
    lamps = [_lamp("Key", 40 * k * k, (0.45 * k, -0.5 * k, 0.55 * k), centre), _lamp("Fill", 12 * k * k, (-0.55 * k, -0.3 * k, 0.25 * k), centre, (0.7, 0.85, 1.0)),
             _lamp("Rim", 25 * k * k, (0.0, 0.6 * k, 0.45 * k), centre, (0.8, 1.0, 0.95))]
    floor = bpy.data.meshes.new("Floor")
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=2.0)
    bm.to_mesh(floor)
    bm.free()
    floor_ob = bpy.data.objects.new("Floor", floor)
    floor.materials.append(material("Floor", (0.12, 0.12, 0.12), 0.8))
    sc.collection.objects.link(floor_ob)
    cam_data = bpy.data.cameras.new("Camera")
    cam_data.lens = 85
    cam = bpy.data.objects.new("Camera", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 48
    sc.cycles.use_denoising = True
    sc.render.resolution_x = 640
    sc.render.resolution_y = 640
    sc.view_settings.view_transform = "Standard"
    for view, at in (("front", (0.55 * k, -0.75 * k, centre[2] + 0.18 * k)), ("top", (0.25 * k, -0.45 * k, centre[2] + 0.58 * k))):
        _look_at(cam, at, centre)
        sc.render.filepath = os.path.join(out, name + "_preview_" + view + ".png")
        bpy.ops.render.render(write_still=True)

    for ob in lamps:
        ob.hide_render = True
    _lamp("IconKey", 32 * k * k, (-0.35 * k, -0.45 * k, 0.65 * k), centre)
    _lamp("IconFill", 10 * k * k, (0.5 * k, -0.4 * k, 0.2 * k), centre, (0.85, 0.95, 1.0))
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.35
    floor_ob.hide_render = True
    sc.render.film_transparent = True
    sc.render.resolution_x = 128
    sc.render.resolution_y = 128
    sc.cycles.samples = 64
    sc.render.use_freestyle = True
    sc.render.line_thickness_mode = "ABSOLUTE"
    sc.render.line_thickness = 1.3
    fs = bpy.context.view_layer.freestyle_settings
    lineset = fs.linesets[0] if fs.linesets else fs.linesets.new("Lines")
    lineset.select_by_visibility = True
    lineset.select_silhouette = True
    lineset.select_border = True
    lineset.select_crease = False
    if lineset.linestyle is None:
        lineset.linestyle = bpy.data.linestyles.new("IoVLine")
    lineset.linestyle.color = (0.04, 0.03, 0.02)
    lineset.linestyle.thickness = 1.3
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = icon_scale if icon_scale else size * 1.35
    _look_at(cam, (centre[0] + icon_from[0] * k, centre[1] + icon_from[1] * k, centre[2] + icon_from[2] * k), centre, icon_roll)
    sc.render.filepath = os.path.join(out, name + "_icon.png")
    bpy.ops.render.render(write_still=True)
    print("IoV model done:", out)
