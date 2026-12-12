# Each model's own painted texture, in the game's way: small and crisp (the game's things have low pictures, shown
# pixel by pixel), and what makes them look made and used is in the picture, not in the shape (Fable's review of
# the set, 2026-12-11: "the texture carries nothing"). Baked by Cycles into <name>_tex.png on the model's own
# unwrapping (big pieces, all at one density), each part's colour times:
#   - its shade where the shape closes in (ambient occlusion) and its worn edges caught lighter (occlusion from
#     inside: the convex edges);
#   - big blotches of lighter and darker, and a fine grain;
#   - a little light from above, and dirtier low down;
#   - what its material shows: wood its grain lines, cloth its weave and stains, leather its scuffs, metal its rust
#     in the hollows, clay its runs, stone its cracks;
#   - and its shade a little cool, its light a little warm.
# The game shows the picture as it is (the mod's material: the texture, white colour); the looks keep only each
# part's gloss, metal and glow.
import bpy, os, math
from mathutils import Vector

# a part's kind by the words in its material's name (the first that fits)
KINDS = [
    ("wood", ("wood", "frame", "bucket", "birch", "cork", "spatula", "dipper", "plug", "trencher", "lid")),
    ("metal", ("iron", "steel", "brass", "gold", "bronze", "nails", "studs", "buckle", "silver", "band")),
    ("rope", ("rope", "net", "twine", "lacing", "cord", "stitch", "oakum", "braid", "quill")),
    ("leather", ("leather", "belt", "trim", "pouch", "strap", "patch", "cap", "wax")),
    ("cloth", ("wool", "felt", "tunic", "linen", "canvas", "cloth", "rolled", "tabs", "sleeve", "cockade", "button")),
    ("clay", ("clay", "glaze", "jug")),
    ("stone", ("stone", "shell", "bone", "barnacle", "shard", "piece", "salt")),
    ("fur", ("fur", "feather", "weed", "herbs")),
]
GRAIN = {"wood": (22.0, 0.10), "metal": (60.0, 0.06), "rope": (140.0, 0.12), "leather": (50.0, 0.08), "cloth": (120.0, 0.07),
         "clay": (40.0, 0.08), "stone": (60.0, 0.10), "fur": (150.0, 0.16), "plain": (50.0, 0.06)}

def kind_of(name):
    low = name.lower()
    for kind, words in KINDS:
        if any(w in low for w in words):
            return kind
    return "plain"

def paint(out, name, size=128, up=(0.0, 0.0, 1.0), marks=None, grain=1.0):
    sc = bpy.context.scene
    meshes = [o for o in sc.objects if o.type == "MESH"]
    if not meshes:
        return
    span = max((max(v.co[i] for o in meshes for v in o.data.vertices) - min(v.co[i] for o in meshes for v in o.data.vertices)) for i in range(3)) or 0.1
    # its faces joined where they meet (a garment's are each made apart, _garment.py: each was its own little piece
    # of the picture, a dot of flat colour, and a seam or the fur's strands had no room to be painted)
    import bmesh
    for o in meshes:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bm.to_mesh(o.data)
        bm.free()
        o.data.update()
    # one unwrapping for them all: big pieces (a wide angle), each at the same density, packed into one picture
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    sc.tool_settings.use_uv_select_sync = True  # (the unwrapping's pieces chosen with the mesh: after a turn out of edit mode they
    # were not, and the packing left them in a corner)
    # (a part made with its own unwrapping keeps it, iov_keep_uv: a cape's cloth is one piece, so that its points
    # where faces meet are one point each for the game's cloth, models/seafarercape.py; it's only packed in)
    for o in meshes:
        keep = bool(o.get("iov_keep_uv")) and len(o.data.uv_layers) > 0
        for p in o.data.polygons:
            p.select = not keep
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(72), island_margin=0.06, scale_to_bounds=False)
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.average_islands_scale()
    # (wide gaps between the pieces, each piece's colour spread into its half of the gap: far off the game draws
    # the picture made small, and narrow gaps let the trousers' pale stitches run into their canvas, the user saw)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.06)
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in meshes:
        if o.data.uv_layers.active:
            us = [d.uv for d in o.data.uv_layers.active.data]
            print("IoV unwrap:", o.name, "u %.2f..%.2f v %.2f..%.2f" % (min(u.x for u in us), max(u.x for u in us), min(u.y for u in us), max(u.y for u in us)), "layers", len(o.data.uv_layers))
    # the picture's empty ground the model's own mean colour, not black (far off the game draws the picture made
    # small, and black between the pieces ran into their colours)
    looks = [m.get("iov_look") for o in meshes for m in o.data.materials if m is not None and m.get("iov_look")]
    mean = [sum(l[i] for l in looks) / len(looks) for i in range(3)] if looks else [0.5, 0.5, 0.5]
    image = bpy.data.images.new(name + "_tex", size, size, alpha=False)
    image.generated_color = (*[c ** 2.2 for c in mean], 1.0)
    upv = Vector(up)
    mats = []
    for o in meshes:
        for m in o.data.materials:
            if m is not None and m not in mats:
                mats.append(m)
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.render.bake.margin = max(3, size // 32)
    sc.view_settings.view_transform = "Standard"
    # where each of the picture's pixels lies on the model, which way it faces and which part it is (the marks are
    # painted by these, and the glow map's parts found)
    lo = Vector([min(v.co[i] for o in meshes for v in o.data.vertices) for i in range(3)])
    where = _data_pass(sc, mats, size, "where", lambda nt, geo, m: _scaled_position(nt, geo, lo, span))
    facing = _data_pass(sc, mats, size, "facing", lambda nt, geo, m: _half_normal(nt, geo))
    which = _data_pass(sc, mats, size, "which", lambda nt, geo, m: _part_id(nt, mats.index(m)))
    for m in mats:
        look = m.get("iov_look")
        base = list(look[:3]) if look else [0.6, 0.6, 0.6]
        _build(m, base, kind_of(m.name), span, upv, image)
    sc.cycles.samples = 32
    bpy.ops.object.bake(type="EMIT")
    glow = _marks_and_glow(image, where, facing, which, mats, lo, span, marks or [], size, grain)
    image.filepath_raw = os.path.join(out, name + "_tex.png")
    image.file_format = "PNG"
    image.save()
    if glow is not None:
        glow.filepath_raw = os.path.join(out, name + "_glow.png")
        glow.file_format = "PNG"
        glow.save()
    print("IoV painted:", name, size, "marks", len(marks or []), "glow map" if glow is not None else "no glow")
    if os.environ.get("IOV_LOOK"):
        _look(os.environ["IOV_LOOK"], name, mats, image, glow, meshes, span)

# ---- the data passes: one float picture each, baked on the same unwrapping ----
def _data_pass(sc, mats, size, what, make):
    img = bpy.data.images.new("iov_" + what, size, size, alpha=False, float_buffer=True)
    img.colorspace_settings.name = "Non-Color"
    for m in mats:
        nt = m.node_tree
        for n in list(nt.nodes):
            nt.nodes.remove(n)
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(make(nt, geo, m), emit.inputs["Color"])
        outn = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(emit.outputs[0], outn.inputs["Surface"])
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = img
        tex.interpolation = "Closest"
        nt.nodes.active = tex
    sc.cycles.samples = 1
    bpy.ops.object.bake(type="EMIT")
    return img

def _scaled_position(nt, geo, lo, span):
    sub = nt.nodes.new("ShaderNodeVectorMath")
    sub.operation = "SUBTRACT"
    nt.links.new(geo.outputs["Position"], sub.inputs[0])
    sub.inputs[1].default_value = tuple(lo)
    sc = nt.nodes.new("ShaderNodeVectorMath")
    sc.operation = "SCALE"
    nt.links.new(sub.outputs[0], sc.inputs[0])
    sc.inputs["Scale"].default_value = 1.0 / span
    return sc.outputs[0]

def _half_normal(nt, geo):
    ma = nt.nodes.new("ShaderNodeVectorMath")
    ma.operation = "MULTIPLY_ADD"
    nt.links.new(geo.outputs["Normal"], ma.inputs[0])
    ma.inputs[1].default_value = (0.5, 0.5, 0.5)
    ma.inputs[2].default_value = (0.5, 0.5, 0.5)
    return ma.outputs[0]

def _part_id(nt, index):
    rgb = nt.nodes.new("ShaderNodeRGB")
    rgb.outputs[0].default_value = ((index + 1) / 64.0, 0.0, 0.0, 1.0)
    return rgb.outputs[0]

def _pixels(img, size):
    import numpy as np
    a = np.empty(size * size * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(size * size, 4)

# ---- the marks: what was tiny geometry (salt, rivets, rune strokes, embers: Fable's review) painted in ----
def _marks_and_glow(image, where, facing, which, mats, lo, span, marks, size, grain=1.0):
    import numpy as np
    colour = _pixels(image, size)
    pos = _pixels(where, size)[:, :3] * span + np.array(lo)
    nrm = _pixels(facing, size)[:, :3] * 2.0 - 1.0
    part = np.rint(_pixels(which, size)[:, 0] * 64.0).astype(int) - 1
    glow = np.zeros((size * size, 3), dtype=np.float32)
    any_glow = False
    for i, m in enumerate(mats):
        look = m.get("iov_look")
        if look and max(look[5:8]) > 0:
            glow[part == i] = look[5:8]
            any_glow = True
    rng = np.random.default_rng(7)
    lit = colour[:, :3].mean(axis=1) / np.clip(_part_mean(colour, part), 0.05, None)
    # one texel's size on the model (a stroke is at least 2.5 texels wide, with a dark texel round it)
    grid_pos = pos.reshape(size, size, 3)
    grid_part = part.reshape(size, size)
    step = np.linalg.norm(grid_pos[:, 1:] - grid_pos[:, :-1], axis=2)
    same = (grid_part[:, 1:] == grid_part[:, :-1]) & (grid_part[:, 1:] >= 0) & (step < span * 0.05) & (step > 0)
    texel = float(np.median(step[same])) if same.any() else span / size
    for mk in marks:
        sel = np.ones(size * size, dtype=bool)
        if mk.get("part"):
            names = [i for i, m in enumerate(mats) if mk["part"].lower() in m.name.lower()]
            sel = np.isin(part, names)
        if mk.get("facing") is not None:
            f = np.array(mk["facing"], dtype=np.float32)
            f /= np.linalg.norm(f)
            sel &= nrm @ f > mk.get("facing_min", 0.35)
        hit = np.zeros(size * size, dtype=np.float32)  # (0 none .. 1 full)
        kind = mk["kind"]
        if kind == "dots":
            near = np.array(mk["near"])
            cand = np.where(sel & (np.linalg.norm(pos - near, axis=1) < mk["radius"]))[0]
            if len(cand):
                for c in rng.choice(cand, size=min(mk["count"], len(cand)), replace=False):
                    d = np.linalg.norm(pos - pos[c], axis=1)
                    hit = np.maximum(hit, (d < mk["size"] * rng.uniform(0.7, 1.3)).astype(np.float32))
        elif kind == "stroke":
            # its width measured along the surface (across it, the stroke may be up to depth off the surface: its
            # points needn't lie exactly on a wobbled or curved shape)
            pts = [np.array(p) for p in mk["points"]]
            d = np.full(size * size, 1e9, dtype=np.float32)
            depth = mk.get("depth", 0.012)
            for a, b in zip(pts, pts[1:]):
                ab = b - a
                t = np.clip(((pos - a) @ ab) / max(ab @ ab, 1e-12), 0.0, 1.0)
                off = pos - (a + t[:, None] * ab)
                across = np.abs(np.sum(off * nrm, axis=1))
                along = np.linalg.norm(off - np.sum(off * nrm, axis=1)[:, None] * nrm, axis=1)
                d = np.minimum(d, np.where(across < depth, along, 1e9))
            w = max(mk["width"], texel * 2.5) * 0.5
            hit = (d < w).astype(np.float32)
            if mk.get("outline", True) and mk.get("colour") is not None and not mk.get("multiply"):
                # a dark texel round it, as a line cut or painted in (Fable's second review: thin aliased lines)
                rim = ((d >= w) & (d < w + texel * 1.1) & sel).astype(np.float32)
                dark = np.array(mk["colour"]) * 0.42
                colour[:, :3] = colour[:, :3] * (1 - rim[:, None]) + dark[None, :] * rim[:, None]
        elif kind == "patch":
            near = np.array(mk["near"])
            d = np.linalg.norm(pos - near, axis=1) / mk["radius"]
            k = 2.2 / mk["radius"]  # (its edge wavy at its own size, not the model's: small patches came out chequered)
            rough = 1.0 + 0.30 * np.sin(pos[:, 0] * k) * np.sin(pos[:, 1] * k * 0.9 + 1.3) * np.sin(pos[:, 2] * k * 1.1 + 0.7)
            hit = np.clip((1.0 - d * rough) * 2.5, 0.0, 1.0) * mk.get("strength", 0.7)
        elif kind == "band":
            # a band round the model: where the pixels' height along axis lies between lo and hi
            ax = np.array(mk["axis"], dtype=np.float32)
            h = pos @ (ax / np.linalg.norm(ax))
            hit = ((h > mk["lo"]) & (h < mk["hi"])).astype(np.float32) * mk.get("strength", 1.0)
        hit *= sel
        if not hit.any():
            print("IoV mark painted nowhere:", kind, mk.get("part"), "(its part's pixels: %d)" % int(sel.sum()),
                  ("nearest %.4f" % float(np.min(np.linalg.norm(pos[sel] - np.array(mk["points"][0]), axis=1)))) if kind == "stroke" and sel.any() else "")
            continue
        if mk.get("colour") is not None:
            from _iov import tame
            c = np.array(tame(mk["colour"], glowing=mk.get("glow") is not None))
            if mk.get("multiply"):
                c = colour[:, :3] * np.array(mk["colour"])[None, :]
                colour[:, :3] = colour[:, :3] * (1 - hit[:, None]) + c * hit[:, None]
            else:
                # the mark's colour with the picture's own light and shade kept in it (each pixel's value against
                # its part's mean, as the bake gave it)
                shade = np.clip(lit, 0.55, 1.35)[:, None] if mk.get("shaded", True) else 1.0
                colour[:, :3] = colour[:, :3] * (1 - hit[:, None]) + np.clip(c[None, :] * shade, 0, 1) * hit[:, None]
        if mk.get("glow") is not None:
            glow = glow * (1 - hit[:, None]) + np.array(mk["glow"])[None, :] * hit[:, None]
            any_glow = True
    # the paint's grain in the picture itself, as the game's own: hard clusters of 2-4 texels lighter and darker,
    # and a speck per texel (Fable's second review: ours read airbrushed, the game's is crisp texel noise)
    noise_rng = np.random.default_rng(11)
    def blocks(n):
        b = noise_rng.random((size // n + 2, size // n + 2))
        oy, ox = noise_rng.integers(0, n, 2)
        return np.repeat(np.repeat(b, n, 0), n, 1)[oy:oy + size, ox:ox + size].reshape(-1)
    cluster = 0.82 + 0.36 * (0.5 * blocks(3) + 0.5 * blocks(2))
    speck = 0.93 + 0.14 * noise_rng.random(size * size)
    onmodel = (part >= 0).astype(np.float32)
    k = 1.0 + (cluster * speck - 1.0) * onmodel * grain  # (grain: less of it on worn cloth, seen close: at full it read as a chequerboard)
    colour[:, :3] = np.clip(colour[:, :3] * k[:, None], 0.0, 1.0)
    # the gaps between the pieces filled with their nearest piece's colour, spread outwards pixel by pixel (they
    # were black: the bake clears the picture, and far off the game draws it made small, where black ran into
    # the pieces' colours and made them dark, the user's pictures of the flask and the honey pot)
    filled = part >= 0
    print("IoV paint: %.0f%% of the picture on the model" % (100.0 * filled.mean()))
    grid = colour.reshape(size, size, 4)
    have = filled.reshape(size, size)
    for _ in range(size):
        if have.all():
            break
        acc = np.zeros_like(grid)
        cnt = np.zeros((size, size), dtype=np.float32)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            sh = np.roll(grid, (dy, dx), axis=(0, 1))
            hv = np.roll(have, (dy, dx), axis=(0, 1)).astype(np.float32)
            acc += sh * hv[:, :, None]
            cnt += hv
        new = (~have) & (cnt > 0)
        grid[new] = acc[new] / cnt[new][:, None]
        have = have | new
    grid[:, :, 3] = 1.0
    colour = grid.reshape(size * size, 4)
    image.pixels.foreach_set(colour.reshape(-1))
    image.update()
    if not any_glow:
        return None
    g = bpy.data.images.new(image.name.replace("_tex", "_glow"), size, size, alpha=False)
    flat = np.ones((size * size, 4), dtype=np.float32)
    flat[:, :3] = np.clip(glow, 0.0, 1.0)
    g.pixels.foreach_set(flat.reshape(-1))
    g.update()
    return g

def _part_mean(colour, part):
    # each pixel's part's mean value (so a mark keeps the light and shade the bake gave that spot)
    import numpy as np
    v = colour[:, :3].mean(axis=1)
    out = np.ones_like(v)
    for p in np.unique(part):
        sel = part == p
        out[sel] = v[sel].mean()
    return out

# ---- with IOV_LOOK=<folder>: the model drawn with its picture, to look at before Unity (two views) ----
def _look(folder, name, mats, image, glow, meshes, span):
    sc = bpy.context.scene
    for m in mats:
        nt = m.node_tree
        for n in list(nt.nodes):
            nt.nodes.remove(n)
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = image
        tex.interpolation = "Closest"
        b = nt.nodes.new("ShaderNodeBsdfPrincipled")
        nt.links.new(tex.outputs["Color"], b.inputs["Base Color"])
        look = m.get("iov_look")
        if look:
            b.inputs["Roughness"].default_value = 1.0 - look[3]
            b.inputs["Metallic"].default_value = look[4]
        if glow is not None:
            gt = nt.nodes.new("ShaderNodeTexImage")
            gt.image = glow
            gt.interpolation = "Closest"
            nt.links.new(gt.outputs["Color"], b.inputs["Emission Color"])
            b.inputs["Emission Strength"].default_value = 2.0
        o = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(b.outputs[0], o.inputs["Surface"])
    lo = Vector([min((ob.matrix_world @ v.co)[i] for ob in meshes for v in ob.data.vertices) for i in range(3)])
    hi = Vector([max((ob.matrix_world @ v.co)[i] for ob in meshes for v in ob.data.vertices) for i in range(3)])
    centre = (lo + hi) / 2
    world = bpy.data.worlds.new("look")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.60, 0.68, 1.0)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.55
    sc.world = world
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.2
    sun.rotation_euler = (math.radians(45), 0, math.radians(35))
    sc.collection.objects.link(sun)
    cam = bpy.data.objects.new("lookcam", bpy.data.cameras.new("lookcam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = span * 1.35
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    sc.render.resolution_x = 420
    sc.render.resolution_y = 420
    sc.render.film_transparent = False
    sc.view_settings.view_transform = "Standard"
    for i, d in enumerate([(0.55, -0.75, 0.45), (-0.6, 0.7, 0.35), (0.05, -0.15, 1.0)]):
        dv = Vector(d).normalized()
        cam.location = centre + dv * span * 3
        cam.rotation_euler = (-dv).to_track_quat("-Z", "Z" if abs(dv.z) > 0.95 else "Y").to_euler()
        sc.render.filepath = os.path.join(folder, "%s_look%d.png" % (name, i))
        bpy.ops.render.render(write_still=True)

def _build(m, base, kind, span, upv, image):
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    N = nt.nodes.new
    L = nt.links.new

    def math(op, a, b=None, c=None):
        # a, b, c: sockets or numbers
        n = N("ShaderNodeMath")
        n.operation = op
        for i, x in enumerate((a, b, c)):
            if x is None:
                continue
            if isinstance(x, (int, float)):
                n.inputs[i].default_value = x
            else:
                L(x, n.inputs[i])
        return n.outputs[0]

    def mul_add(x, k, add):
        return math("MULTIPLY_ADD", x, k, add)

    def clamp(x, lo, hi):
        return math("MINIMUM", math("MAXIMUM", x, lo), hi)

    coord = N("ShaderNodeTexCoord")
    geo = N("ShaderNodeNewGeometry")

    def scaled(k):
        mp = N("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (k / span, k / span, k / span)
        L(coord.outputs["Object"], mp.inputs["Vector"])
        return mp.outputs[0]

    def noise(k, detail=4.0):
        n = N("ShaderNodeTexNoise")
        n.inputs["Detail"].default_value = detail
        L(scaled(k), n.inputs["Vector"])
        return n.outputs["Fac"]

    def voronoi(k, feature="F1"):
        n = N("ShaderNodeTexVoronoi")
        n.feature = feature
        L(scaled(k), n.inputs["Vector"])
        return n.outputs["Distance"]

    def wave(k, direction="X", distortion=4.0):
        n = N("ShaderNodeTexWave")
        n.wave_type = "BANDS"
        n.bands_direction = direction
        n.inputs["Scale"].default_value = 1.0
        n.inputs["Distortion"].default_value = distortion
        n.inputs["Detail"].default_value = 2.0
        L(scaled(k), n.inputs["Vector"])
        return n.outputs["Fac"]

    # the shade where the shape closes in, and its worn edges (occlusion from inside: the convex edges)
    ao = N("ShaderNodeAmbientOcclusion")
    ao.samples = 16
    ao.inputs["Distance"].default_value = span * 0.15
    occl = mul_add(ao.outputs["AO"], 0.50, 0.50)  # (lighter in its hollows than it was: dark things went black in the game, Fable's second review)
    ao_in = N("ShaderNodeAmbientOcclusion")
    ao_in.samples = 16
    ao_in.inside = True
    ao_in.inputs["Distance"].default_value = span * 0.035
    convex = math("SUBTRACT", 1.0, ao_in.outputs["AO"])
    edge = mul_add(clamp(math("MULTIPLY", convex, 1.6), 0.0, 1.0), 0.45, 1.0)
    # big blotches and a fine grain
    blotch = clamp(mul_add(math("SUBTRACT", noise(2.5, 2.0), 0.5), 0.36, 1.0), 0.85, 1.15)  # (softer: the hard clusters are painted in the picture itself, _marks_and_glow)
    gk, gs = GRAIN[kind]
    grain = mul_add(math("SUBTRACT", noise(gk, 6.0), 0.5), gs * 2, 1.0)
    # light from above, dirtier low down
    updot = N("ShaderNodeVectorMath")
    updot.operation = "DOT_PRODUCT"
    L(geo.outputs["Normal"], updot.inputs[0])
    updot.inputs[1].default_value = tuple(upv)
    lift = mul_add(updot.outputs["Value"], 0.14, 0.94)
    low = N("ShaderNodeVectorMath")
    low.operation = "DOT_PRODUCT"
    L(coord.outputs["Object"], low.inputs[0])
    low.inputs[1].default_value = tuple(c / span for c in upv)
    dirt = clamp(mul_add(low.outputs["Value"], 0.35, 0.90), 0.76, 1.05)
    shade = math("MULTIPLY", math("MULTIPLY", occl, edge), math("MULTIPLY", blotch, grain))
    shade = math("MULTIPLY", shade, math("MULTIPLY", lift, dirt))

    # what its material shows
    rust = None
    if kind == "wood":
        lines = math("GREATER_THAN", wave(7.0, "X", 5.0), 0.82)
        shade = math("MULTIPLY", shade, mul_add(lines, -0.38, 1.0))
        shade = math("MULTIPLY", shade, mul_add(wave(3.0, "X", 8.0), 0.20, 0.90))
    elif kind == "cloth":
        weave = math("MULTIPLY", wave(90.0, "X", 0.0), wave(90.0, "Y", 0.0))
        shade = math("MULTIPLY", shade, mul_add(weave, 0.10, 0.93))
        stains = math("LESS_THAN", voronoi(5.0), 0.16)
        shade = math("MULTIPLY", shade, mul_add(stains, -0.16, 1.0))
    elif kind == "leather":
        scuffs = math("LESS_THAN", voronoi(14.0), 0.10)
        shade = math("MULTIPLY", shade, mul_add(scuffs, 0.16, 1.0))
        shade = math("MULTIPLY", shade, mul_add(ao.outputs["AO"], 0.25, 0.75))
    elif kind == "metal":
        rust = clamp(math("MULTIPLY", math("MULTIPLY", noise(8.0, 3.0), math("SUBTRACT", 1.0, ao.outputs["AO"])), 2.2), 0.0, 0.75)
        dents = math("LESS_THAN", voronoi(16.0), 0.12)
        shade = math("MULTIPLY", shade, mul_add(dents, -0.12, 1.0))
    elif kind == "clay":
        runs = wave(6.0, "Z", 3.0)
        shade = math("MULTIPLY", shade, mul_add(runs, 0.16, 0.92))
    elif kind == "stone":
        cracks = math("LESS_THAN", voronoi(7.0, "DISTANCE_TO_EDGE"), 0.035)
        shade = math("MULTIPLY", shade, mul_add(cracks, -0.30, 1.0))
    elif kind == "fur" or kind == "rope":
        strands = wave(40.0, "X", 2.0)
        shade = math("MULTIPLY", shade, mul_add(strands, 0.22, 0.86))

    rgb = N("ShaderNodeRGB")
    rgb.outputs[0].default_value = (*[c ** 2.2 for c in base], 1.0)  # (the bake works in linear light; the picture is saved in sRGB)
    colour = rgb.outputs[0]
    if rust is not None:
        r = N("ShaderNodeMix")
        r.data_type = "RGBA"
        L(rust, r.inputs[0])
        L(colour, r.inputs[6])  # (the colour A and B: the mix node's float and vector ones come first)
        r.inputs[7].default_value = (0.20, 0.07, 0.025, 1.0)
        colour = r.outputs[2]
    lit = N("ShaderNodeVectorMath")
    lit.operation = "SCALE"
    L(colour, lit.inputs[0])
    L(shade, lit.inputs["Scale"])
    # the shade a little cool, the light a little warm
    cool = N("ShaderNodeVectorMath")
    cool.operation = "MULTIPLY"
    L(lit.outputs[0], cool.inputs[0])
    cool.inputs[1].default_value = (0.88, 0.94, 1.08)
    warm = N("ShaderNodeVectorMath")
    warm.operation = "MULTIPLY"
    L(lit.outputs[0], warm.inputs[0])
    warm.inputs[1].default_value = (1.06, 1.00, 0.90)
    temp = N("ShaderNodeMix")
    temp.data_type = "RGBA"
    L(clamp(mul_add(shade, 1.6, -0.6), 0.0, 1.0), temp.inputs[0])
    L(cool.outputs[0], temp.inputs[6])
    L(warm.outputs[0], temp.inputs[7])
    emit = N("ShaderNodeEmission")
    L(temp.outputs[2], emit.inputs["Color"])
    outn = N("ShaderNodeOutputMaterial")
    L(emit.outputs[0], outn.inputs["Surface"])
    tex = N("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = "Closest"
    nt.nodes.active = tex
