# Shared helpers for the mod's own chests (the concepts of 2026-12-16, vhm\concepts\chest; the user chose all three,
# one for each kind of chest, 2026-12-17). Each: made standing, z up, metres, its foot's middle at 0, the front facing -y.
#   blender --background --factory-startup --python chest_a.py -- <out folder>
import os, sys, math, random
REPO_MODELS = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, REPO_MODELS)
from _iov import *
import bpy, bmesh
from mathutils import Vector, Matrix

# the accent every concept shares (the mod's mark on its chests): a faded sea blue-grey paint, under 5% of the surface
SEA_PAINT = (0.26, 0.35, 0.38)
SEA_LINE = (0.52, 0.49, 0.40)   # the knot's light line (faded linen, never white)
DARK_SEAM = (0.20, 0.14, 0.09)

def hull(points, bevel=0.0, jitter=0.0, seed=1, crease=20.0):
    # a convex block through the points, its flat faces kept whole, its edges a little bevelled (the paint catches
    # them as worn edges) and its corners a little uneven, as if cut by hand
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in points]
    res = bmesh.ops.convex_hull(bm, input=vs)
    junk = [g for g in res["geom_interior"] + res["geom_unused"] if isinstance(g, bmesh.types.BMVert)]
    if junk:
        bmesh.ops.delete(bm, geom=junk, context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(1.0), verts=bm.verts[:], edges=bm.edges[:])
    if jitter:
        r = random.Random(seed)
        for v in bm.verts:
            v.co += Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))) * jitter
    if bevel:
        sharp = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > math.radians(crease)]
        bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True, profile=0.5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def block(lo, hi, bevel=0.0, jitter=0.0, seed=1):
    (x0, y0, z0), (x1, y1, z1) = lo, hi
    return hull([(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)], bevel, jitter, seed)

def ribbon(points, width, thick, side=(1.0, 0.0, 0.0), out=None):
    # a flat band (an iron strap) along points, lying on the surface: side its width's way, out from the surface
    # (given, or across the way and side)
    bm = bmesh.new()
    sd = Vector(side).normalized()
    n = len(points)
    rings = []
    for k, p in enumerate(points):
        p = Vector(p)
        d = (Vector(points[min(k + 1, n - 1)]) - Vector(points[max(k - 1, 0)])).normalized()
        o = Vector(out[k]).normalized() if out else sd.cross(d).normalized()
        rings.append([bm.verts.new(p - sd * width / 2), bm.verts.new(p + sd * width / 2),
                      bm.verts.new(p + sd * width / 2 + o * thick), bm.verts.new(p - sd * width / 2 + o * thick)])
    for a, b in zip(rings, rings[1:]):
        for s in range(4):
            t = (s + 1) % 4
            bm.faces.new((a[s], a[t], b[t], b[s]))
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def disc(centre, normal, radius, thick, sides=10):
    # a round plate (a lock plate, a shield) lying on a surface, its back at centre, standing thick out along normal
    n = Vector(normal).normalized()
    bm = lathe([(0.0, 0.0), (radius, 0.0), (radius, thick * 0.6), (radius * 0.8, thick), (0.0, thick)], sides)
    rot = Vector((0, 0, 1)).rotation_difference(n).to_matrix()
    for v in bm.verts:
        v.co = Vector(centre) + rot @ v.co
    return bm

def ring(centre, normal, radius, thick, sides=10):
    n = Vector(normal).normalized()
    a = n.orthogonal().normalized()
    b = n.cross(a)
    pts = [tuple(Vector(centre) + (a * math.cos(TAU * i / sides) + b * math.sin(TAU * i / sides)) * radius) for i in range(sides)]
    return tube(pts, thick, 5, closed=True)

def moss(centre, w, d, h, seed=3, sides=10):
    # a low cushion of moss (slab, with its edge broken a little)
    bm = slab(centre, w, d, h, sides=sides, square=2.2)
    r = random.Random(seed)
    for v in bm.verts:
        v.co.x += r.uniform(-1, 1) * w * 0.06
        v.co.y += r.uniform(-1, 1) * d * 0.06
        v.co.z += r.uniform(0, 1) * h * 0.25
    return bm

def knot_band(p0, p1, up, height, lobes, base=SEA_PAINT, line=SEA_LINE, part="Wood", facing=None, depth=0.02):
    # the painted band: a fat stroke of the sea paint, and on it two lines crossing as a running knot, from p0 to
    # p1 (the band's middle line), up the band's height way
    p0, p1, up = Vector(p0), Vector(p1), Vector(up).normalized()
    marks = [stroke([tuple(p0), tuple(p1)], height, base, part=part, facing=facing, depth=depth)]
    n = lobes * 8
    for phase in (0.0, math.pi):
        pts = [tuple(p0 + (p1 - p0) * (i / n) + up * (height * 0.30) * math.sin(TAU * lobes * i / n + phase)) for i in range(n + 1)]
        marks.append(stroke(pts, height * 0.16, line, part=part, facing=facing, depth=depth, outline=False))
    for s in (-1, 1):
        marks.append(stroke([tuple(p0 + up * s * height * 0.44), tuple(p1 + up * s * height * 0.44)], height * 0.08, line, part=part, facing=facing, depth=depth, outline=False))
    return marks

GRAIN_DARK = (0.33, 0.22, 0.13)
GRAIN_LIGHT = (0.58, 0.43, 0.27)

def grain(surface, u0, u1, v0, v1, count, seed, part="Oak", facing=None, depth=0.015):
    # the wood's grain painted along its planks (the house painter's wood lines are sized for hand-held things and
    # run one way in space; on a metre-wide chest they came out as a plaid): streaks along u, surface(u, v) a point
    r = random.Random(seed)
    out = []
    for k in range(count):
        L = r.uniform(0.12, 0.45)
        ua = r.uniform(u0 - 0.1, u1 - 0.05)
        v = r.uniform(v0, v1)
        amp, ph = r.uniform(0.002, 0.008), r.uniform(0, TAU)
        pts = []
        for i in range(6):
            u = min(u1, max(u0, ua + L * i / 5))
            pts.append(tuple(surface(u, v + amp * math.sin(ph + i * 1.3))))
        light = r.random() < 0.3
        out.append(stroke(pts, r.uniform(0.003, 0.006), GRAIN_LIGHT if light else GRAIN_DARK, part=part, facing=facing, depth=depth, outline=False))
    return out

def finish(out, name, marks, size_hint=1.0):
    # the house's rules (one shading rule, pieces turned outwards), then the house's painted picture
    print("IoV model triangles:", triangles())
    print("IoV normals turned:", fix_normals())
    smooth_shading()
    # kept light: a Valheim tour may be running beside it (four threads)
    scene().render.threads_mode = "FIXED"
    scene().render.threads = 4
    import _paint
    # the painter's noise is sized to the model (span); a chest is five times a hand-held thing, so its blotches
    # and rust a third the size, its shade from closing in kept at the model's own reach; no wood lines (painted
    # as grain marks instead)
    orig = _paint._build
    def build(m, base, kind, span, upv, image, ao_span=None):
        return orig(m, base, "plain" if kind == "wood" else kind, span / 3.0, upv, image, ao_span or span)
    _paint._build = build
    _paint.paint(out, name, 1024, marks=marks)
    _paint._build = orig

# ---- the pictures: two views on Meadows grass, and its far silhouette ----
def _textured(name):
    img = bpy.data.images.get(name + "_tex")
    for m in bpy.data.materials:
        if not m.use_nodes or m.get("iov_look") is None:
            continue
        nt = m.node_tree
        for n in list(nt.nodes):
            nt.nodes.remove(n)
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.interpolation = "Closest"
        b = nt.nodes.new("ShaderNodeBsdfPrincipled")
        nt.links.new(tex.outputs["Color"], b.inputs["Base Color"])
        look = m["iov_look"]
        b.inputs["Roughness"].default_value = 1.0 - look[3]
        b.inputs["Metallic"].default_value = look[4]
        o = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(b.outputs[0], o.inputs["Surface"])

def _ground():
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=30.0)
    me = bpy.data.meshes.new("Ground")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("Ground", me)
    scene().collection.objects.link(ob)
    m = bpy.data.materials.new("GroundGrass")
    m.use_nodes = True
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 3.0
    noise.inputs["Detail"].default_value = 6.0
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color = (*srgb((0.30, 0.38, 0.16)), 1)
    ramp.color_ramp.elements[1].color = (*srgb((0.42, 0.50, 0.22)), 1)
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    nt.links.new(ramp.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 1.0
    me.materials.append(m)
    return ob

def _engine(sc):
    ids = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in ids else "BLENDER_EEVEE"
    try:
        sc.eevee.taa_render_samples = 32
    except Exception:
        pass

def shots(out, name, centre, size):
    sc = scene()
    meshes = [o for o in sc.objects if o.type == "MESH"]
    _textured(name)
    ground = _ground()
    world = bpy.data.worlds.new("sky")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (*srgb((0.62, 0.70, 0.80)), 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.9
    sc.world = world
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.6
    sun.data.color = (1.0, 0.95, 0.86)
    sun.data.angle = math.radians(4)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-35))
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 50
    sc.collection.objects.link(cam)
    sc.camera = cam
    _engine(sc)
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x = 900
    sc.render.resolution_y = 700
    sc.render.film_transparent = False
    c = Vector(centre)
    for i, (d, dist) in enumerate([((0.62, -0.80, 0.42), 3.3), ((-0.70, 0.62, 0.55), 3.6)]):
        dv = Vector(d).normalized()
        cam.location = c + dv * dist * size
        cam.rotation_euler = (-dv).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(out, "%s_view%d.png" % (name, i + 1))
        bpy.ops.render.render(write_still=True)
    # the far silhouette: flat black on a pale sky, as at about 30 m (Fable's boss method: silhouette first)
    ground.hide_render = True
    sil = bpy.data.materials.new("sil")
    sil.use_nodes = True
    nt = sil.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (0.02, 0.02, 0.025, 1)
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(em.outputs[0], o.inputs["Surface"])
    for ob in meshes:
        ob.data.materials.clear()
        ob.data.materials.append(sil)
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.80, 0.82, 0.84, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 1.0
    sc.render.resolution_x = 360
    sc.render.resolution_y = 240
    dv = Vector((0.55, -0.80, 0.18)).normalized()
    cam.location = c + dv * 4.2 * size
    cam.rotation_euler = (-dv).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, "%s_sil.png" % name)
    bpy.ops.render.render(write_still=True)
    print("IoV concept done:", name)
