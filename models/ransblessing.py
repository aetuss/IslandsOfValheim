# Rán's Blessing: a flask of sea glass in Rán's net, stoppered with a cork and a small spiral shell.
# Made in code (Blender's Python), so it can be made again and changed:
#   blender --background --factory-startup --python models/ransblessing.py -- <out folder>
# Writes ransblessing.fbx (the model, metres, Y up for Unity) and preview_*.png (renders to judge it by).
import bpy, bmesh, math, os, sys
from mathutils import Vector

out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(os.path.abspath(__file__))
os.makedirs(out, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
TAU = math.tau

def link(name, bm, material, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    me.materials.append(material)
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    return ob

def material(name, colour, roughness, alpha=1.0, transmission=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*colour, 1.0)
    b.inputs["Roughness"].default_value = roughness
    if transmission > 0:
        b.inputs["Transmission Weight"].default_value = transmission
        b.inputs["IOR"].default_value = 1.45
    if alpha < 1.0:
        b.inputs["Alpha"].default_value = alpha
    return m

# The body's outline, bottom to top: (radius, height) in metres. A round-bellied flask with a short neck and lip.
BODY = [(0.0, 0.0), (0.040, 0.0), (0.058, 0.012), (0.068, 0.040), (0.070, 0.075), (0.064, 0.112),
        (0.048, 0.142), (0.030, 0.160), (0.021, 0.172), (0.020, 0.205), (0.026, 0.210), (0.027, 0.216),
        (0.019, 0.218)]

def body_radius(z):
    for (r0, z0), (r1, z1) in zip(BODY, BODY[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0

def lathe(profile, segments, twist=0.0, wobble=None):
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
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def tube(points, radius, sides=6):
    # A cord along points: a ring of sides at each point, turned to the way the cord runs.
    bm = bmesh.new()
    rings = []
    for k, p in enumerate(points):
        p = Vector(p)
        d = (Vector(points[min(k + 1, len(points) - 1)]) - Vector(points[max(k - 1, 0)])).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4:
            u = d.cross(Vector((1, 0, 0)))
        u.normalize()
        v = d.cross(u)
        rings.append([bm.verts.new(p + (u * math.cos(TAU * s / sides) + v * math.sin(TAU * s / sides)) * radius) for s in range(sides)])
    for a, b in zip(rings, rings[1:]):
        for s in range(sides):
            t = (s + 1) % sides
            bm.faces.new((a[s], a[t], b[t], b[s]))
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

# Valheim's look (the user's, 2026-12-11): few sides, thick shapes, matt, a little uneven as if made by hand.
# About a thousand triangles in all, as the game's own small things.
glass = material("IoV_RanGlass", (0.20, 0.58, 0.52), 0.35, transmission=0.45)
liquid = material("IoV_RanLiquid", (0.03, 0.20, 0.26), 0.4)
cork = material("IoV_RanCork", (0.30, 0.19, 0.10), 0.95)
shell = material("IoV_RanShell", (0.80, 0.74, 0.62), 0.7)
rope = material("IoV_RanNet", (0.20, 0.13, 0.07), 1.0)

SIDES = 12
import random
rnd = random.Random(1711)
def by_hand(a, z):
    return 1.0 + rnd.uniform(-0.025, 0.025)

LOW_BODY = [(0.0, 0.0), (0.045, 0.0), (0.066, 0.020), (0.071, 0.065), (0.062, 0.115), (0.040, 0.148),
            (0.022, 0.168), (0.021, 0.200), (0.028, 0.207), (0.020, 0.213)]

# the flask
link("Flask", lathe(LOW_BODY, SIDES, wobble=by_hand), glass)

# what's in it: the sea's own blue, three parts full
link("Liquid", lathe([(0.0, 0.004), (0.041, 0.004), (0.060, 0.022), (0.064, 0.065), (0.056, 0.112), (0.0, 0.112)], SIDES), liquid)

# the cork, a little proud of the lip
link("Cork", lathe([(0.0, 0.198), (0.018, 0.198), (0.019, 0.224), (0.015, 0.230), (0.0, 0.230)], 8), cork, smooth=False)

# the shell on the cork: a cone wound in a spiral
whorl = lambda a, z: 1.0 + 0.14 * math.sin(3 * a - 140 * z)
SHELL = [(0.0, 0.228), (0.017, 0.229), (0.014, 0.241), (0.010, 0.253), (0.006, 0.263), (0.0, 0.272)]
link("Shell", lathe(SHELL, 8, twist=160.0, wobble=whorl), shell, smooth=False)

# Rán's net: three thick rings round the belly and cords crossing in big diamonds, square in section like a
# twisted rope seen from afar
net = []

for z, r in ((0.022, 0.068), (0.070, 0.074), (0.118, 0.066)):
    net.append(tube([(r * math.cos(TAU * i / SIDES), r * math.sin(TAU * i / SIDES), z) for i in range(SIDES + 1)], 0.0032, 4))
def low_radius(z):
    for (r0, z0), (r1, z1) in zip(LOW_BODY, LOW_BODY[1:]):
        if z0 <= z <= z1 and z1 > z0:
            return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
    return 0.0
for direction in (1, -1):
    for k in range(6):
        pts = []
        for s in range(7):
            z = 0.022 + (0.118 - 0.022) * s / 6
            a = TAU * k / 6 + direction * (z - 0.022) * 6.5
            r = low_radius(z) + 0.003
            pts.append((r * math.cos(a), r * math.sin(a), z))
        net.append(tube(pts, 0.0026, 4))
# and a cord tied round the neck, for carrying
net.append(tube([(0.0235 * math.cos(TAU * i / 8), 0.0235 * math.sin(TAU * i / 8), 0.184) for i in range(9)], 0.0032, 4))
link("Net", merge(net), rope, smooth=False)

tris = sum(sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in scene.objects if ob.type == "MESH")
print("IoV model triangles:", tris)

# ---- the model for Unity ----
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "ransblessing.fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE", add_leaf_bones=False)

# the parts' looks in the game, for the mod (it reads them from the bundle)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import write_looks
write_looks(out, "ransblessing", {
    "Flask": ((0.36, 0.72, 0.66), 0.55, 0.0, (0, 0, 0)),
    "Liquid": ((0.06, 0.30, 0.38), 0.40, 0.0, (0, 0, 0)),
    "Cork": ((0.48, 0.34, 0.20), 0.05, 0.0, (0, 0, 0)),
    "Shell": ((0.88, 0.82, 0.70), 0.20, 0.0, (0, 0, 0)),
    "Net": ((0.36, 0.26, 0.15), 0.0, 0.0, (0, 0, 0)),
})
# ---- previews ----
world = bpy.data.worlds.new("World")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.06, 0.07, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.6

def lamp(name, kind, energy, at, colour=(1, 1, 1)):
    data = bpy.data.lights.new(name, kind)
    data.energy = energy
    data.color = colour
    if kind == "AREA":
        data.size = 0.4
    ob = bpy.data.objects.new(name, data)
    ob.location = at
    ob.rotation_euler = (Vector((0, 0, 0.12)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(ob)

lamp("Key", "AREA", 40, (0.45, -0.5, 0.55))
lamp("Fill", "AREA", 12, (-0.55, -0.3, 0.25), (0.7, 0.85, 1.0))
lamp("Rim", "AREA", 25, (0.0, 0.6, 0.45), (0.8, 1.0, 0.95))

floor = bpy.data.meshes.new("Floor")
bm = bmesh.new()
bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=1.0)
bm.to_mesh(floor)
bm.free()
floor_ob = bpy.data.objects.new("Floor", floor)
floor.materials.append(material("Floor", (0.05, 0.05, 0.05), 0.7))
scene.collection.objects.link(floor_ob)

cam_data = bpy.data.cameras.new("Camera")
cam_data.lens = 85
cam = bpy.data.objects.new("Camera", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 48
scene.cycles.use_denoising = True
scene.render.resolution_x = 640
scene.render.resolution_y = 640
scene.view_settings.view_transform = "AgX"

for name, at in (("front", (0.55, -0.75, 0.30)), ("top", (0.25, -0.45, 0.70))):
    cam.location = at
    cam.rotation_euler = (Vector((0, 0, 0.12)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out, "preview_" + name + ".png")
    bpy.ops.render.render(write_still=True)

# ---- the inventory icon, in the game's way (the user's, 2026-12-11: the first was pale and small): the colours
# the flask has in the game (Models.RansBlessing), solid, lit from the upper left, a dark line round it, leaning
# a little and filling the square ----
def srgb(c):
    return tuple(x ** 2.2 for x in c)
for mat, colour, rough in ((glass, (0.24, 0.56, 0.52), 0.45), (liquid, (0.06, 0.30, 0.38), 0.5), (cork, (0.48, 0.34, 0.20), 0.95),
                           (shell, (0.88, 0.82, 0.70), 0.8), (rope, (0.30, 0.21, 0.12), 1.0)):
    b = mat.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*srgb(colour), 1.0)
    b.inputs["Roughness"].default_value = rough
    if "Transmission Weight" in b.inputs:
        b.inputs["Transmission Weight"].default_value = 0.0
for name in ("Key", "Fill", "Rim"):
    bpy.data.objects[name].hide_render = True
lamp("IconKey", "AREA", 32, (-0.35, -0.45, 0.65))
lamp("IconFill", "AREA", 10, (0.5, -0.4, 0.2), (0.85, 0.95, 1.0))
world.node_tree.nodes["Background"].inputs[1].default_value = 0.35
floor_ob.hide_render = True
scene.render.film_transparent = True
scene.render.resolution_x = 128
scene.render.resolution_y = 128
scene.cycles.samples = 64
scene.view_settings.view_transform = "Standard"
scene.view_settings.look = "None"
scene.render.use_freestyle = True
scene.render.line_thickness_mode = "ABSOLUTE"
scene.render.line_thickness = 1.3
lineset = bpy.context.view_layer.freestyle_settings.linesets[0] if bpy.context.view_layer.freestyle_settings.linesets else bpy.context.view_layer.freestyle_settings.linesets.new("Lines")
lineset.select_by_visibility = True
lineset.select_silhouette = True
lineset.select_border = True
lineset.select_crease = False
if lineset.linestyle is None:
    lineset.linestyle = bpy.data.linestyles.new("IoVLine")
lineset.linestyle.color = (0.04, 0.03, 0.02)
lineset.linestyle.thickness = 1.3
cam_data.type = "ORTHO"
cam_data.ortho_scale = 0.295
at = (0.40, -0.60, 0.36)
cam.location = at
look = (Vector((0, 0, 0.135)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
look.rotate_axis("Z", math.radians(-22))
cam.rotation_euler = look
scene.render.filepath = os.path.join(out, "ransblessing_icon.png")
bpy.ops.render.render(write_still=True)

print("IoV model done:", out)
