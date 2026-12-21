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

# what shines as metal on armour (its metal map): the metal kind, and mail (painted plain, rings too fine to rust)
def bare_metal(name):
    return kind_of(name) == "metal" or "mail" in name.lower()

DENSITY = 300.0  # texels a metre, for every model (about the hardtack's and the meat's: Fable's third review); a picture
# at least 128 (a fragment's 64 came out in blocks, seen close and as an icon)

def paint(out, name, size=128, up=(0.0, 0.0, 1.0), marks=None, grain=1.0, density=1.0, grains=None, densities=None, grain_cap=None, shine=False):
    # (shine: armour's metal map too, <name>_metal.png, where it is bare metal: the game draws it on its armour's own
    # material, which shines there as the game's armour does, src/ModelsWorn.cs; the user saw ours dull, 2026-12-14)
    # (densities: a part's own times the density, by a word of its object's name: a boss's face at 2.5, so it has
    # room for a face, Fable's sixth review; grain_cap: the paint's patches no bigger than so many metres along and
    # across, for a creature, whose few texels a metre made them camouflage blotches a quarter metre wide)
    # (density: times the one DENSITY, for a thing whose drawing is what it is: the maps, at twice it, their ink and
    # runes at the one density were blots)
    size_cap = 1024
    sc = bpy.context.scene
    meshes = [o for o in sc.objects if o.type == "MESH" and o.name != "Col" and not o.name.startswith("Col_") and not o.name.endswith("_col")]  # (a part named Col, Col_* or *_col is never drawn: no picture for it)
    if not meshes:
        return
    # its size: its biggest part's (a garment's worn parts and its bundle on the ground are made metres apart; the whole
    # scene's size, 4 m and more, made its shade from closing in reach half a metre and darkened the trousers' legs
    # where they face each other in black shards, Fable's fourth review)
    def extent(objs):
        if not objs or not any(len(o.data.vertices) for o in objs):
            return 0.0
        return max((max(v.co[i] for o in objs for v in o.data.vertices) - min(v.co[i] for o in objs for v in o.data.vertices)) for i in range(3))
    whole = extent(meshes)
    span = max(extent([o]) for o in meshes) if whole > 2.0 else whole
    span = span or 0.1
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
    if densities:
        bpy.ops.object.mode_set(mode="OBJECT")
        for o in meshes:
            f_ = [v for w, v in densities.items() if w.lower() in o.name.lower()]
            if f_ and o.data.uv_layers.active:
                for d in o.data.uv_layers.active.data:
                    d.uv = d.uv * f_[0]
                print("IoV density of", o.name, "times", f_[0])
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
    # One density for every model (Fable's third review: the maps' texels far finer than the hardtack's, the vest's
    # fur collar far coarser): the picture's size from how big the model is and how much of the picture it covers,
    # DENSITY texels a metre, in steps of 32 (the size given only a cap). The gaps between the pieces two or three
    # texels, not a share of each piece (with a garment's hundreds of pieces the old margin left its picture nearly
    # empty, the vest's pieces on 2% of it); the gaps are filled with their pieces' colours below. Packed again until
    # the gap's share of the picture fits the picture's size.
    def uv_area():
        a3, auv = 0.0, 0.0
        for o in meshes:
            uvl = o.data.uv_layers.active
            if uvl is None:
                continue
            for p in o.data.polygons:
                a3 += p.area
                uv = [uvl.data[li].uv for li in p.loop_indices]
                auv += 0.5 * abs(sum(uv[i].x * uv[(i + 1) % len(uv)].y - uv[(i + 1) % len(uv)].x * uv[i].y for i in range(len(uv))))
        return a3, auv
    area3 = sum(p.area for o in meshes for p in o.data.polygons)
    D = DENSITY * density
    margin = 2.5 / max(128, min(size_cap, D * math.sqrt(area3 / 0.5)))
    for attempt in range(5):
        bpy.ops.uv.pack_islands(rotate=True, margin_method="FRACTION", margin=margin)
        bpy.ops.object.mode_set(mode="OBJECT")
        area3, areauv = uv_area()
        size = int(max(128, min(size_cap, round(D * math.sqrt(area3 / max(areauv, 1e-6)) / 32.0) * 32)))
        want = 2.5 / size
        if abs(want - margin) / margin < 0.2 or attempt == 4:
            break
        margin = math.sqrt(margin * want)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
    print("IoV density: %s %.0f cm2, on %.0f%% of a %d picture: %.0f texels a metre" % (name, area3 * 1e4, areauv * 100, size, size * math.sqrt(areauv / area3)))
    for o in meshes:
        if o.data.uv_layers.active:
            us = [d.uv for d in o.data.uv_layers.active.data]
            print("IoV unwrap:", o.name, "u %.2f..%.2f v %.2f..%.2f" % (min(u.x for u in us), max(u.x for u in us), min(u.y for u in us), max(u.y for u in us)), "layers", len(o.data.uv_layers))
    # (a face cut off by itself and smaller than a pixel gets none, and showed as a black speck on Grímr's cheek: it takes
    # its neighbour's colour, a point in the middle of that one's piece of the picture)
    specks = sum(_specks(o, size) for o in meshes if o.data.uv_layers.active)
    if specks:
        print("IoV specks: %d faces smaller than a pixel take their neighbours' colour" % specks)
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
    sc.render.bake.margin = 4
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
        _build(m, base, kind_of(m.name), span, upv, image, m.get("iov_ao_span"))
    sc.cycles.samples = 32
    bpy.ops.object.bake(type="EMIT")
    if shine and any(bare_metal(m.name) for m in mats):
        _metal_map(out, name, sc, mats, size)
    glow = _marks_and_glow(image, where, facing, which, mats, lo, span, marks or [], size, grain, upv, grains, grain_cap)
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

# ---- the metal map: each part's "iov_metal" baked (bare metal white, rust and the rest black), all four channels ----
def _specks(o, size):
    # the pieces of the picture (faces whose corners meet in it) that no pixel's middle lies in
    me, uvs = o.data, o.data.uv_layers.active.data
    at = [{me.loops[li].vertex_index: uvs[li].uv.copy() for li in p.loop_indices} for p in me.polygons]
    def covers(p):
        c = [uvs[li].uv * size for li in p.loop_indices]
        lo_x, hi_x, lo_y, hi_y = min(q.x for q in c), max(q.x for q in c), min(q.y for q in c), max(q.y for q in c)
        if (hi_x - lo_x) * (hi_y - lo_y) > 40.0:
            return True
        for ix in range(int(math.floor(lo_x)), int(hi_x) + 1):
            for iy in range(int(math.floor(lo_y)), int(hi_y) + 1):
                x_, y_ = ix + 0.5, iy + 0.5
                side = [(b.x - a.x) * (y_ - a.y) - (b.y - a.y) * (x_ - a.x) for a, b in zip(c, c[1:] + c[:1])]
                if all(s >= 0 for s in side) or all(s <= 0 for s in side):
                    return True
        return False
    by_edge = {}
    for p in me.polygons:
        for k in p.edge_keys:
            by_edge.setdefault(k, []).append(p.index)
    root = list(range(len(me.polygons)))
    def find(i):
        while root[i] != i:
            root[i] = root[root[i]]
            i = root[i]
        return i
    for k, fs in by_edge.items():
        for q in fs[1:]:
            if all((at[q][v] - at[fs[0]][v]).length * size < 0.05 for v in k):
                root[find(q)] = find(fs[0])
    seen = set(find(p.index) for p in me.polygons if covers(p))
    bare = [p.index for p in me.polygons if find(p.index) not in seen]
    colour_at, left = {}, bare
    while left:
        later = []
        for i in left:
            p = me.polygons[i]
            for q in (q for k in p.edge_keys for q in by_edge[k] if q != i and me.polygons[q].material_index == p.material_index):
                if q in colour_at:
                    colour_at[i] = colour_at[q]
                elif find(q) in seen:
                    c = list(at[q].values())
                    colour_at[i] = sum(c[1:], c[0]) / len(c)
                if i in colour_at:
                    break
            else:
                later.append(i)
        if len(later) == len(left):
            break
        left = later
    for i, c in colour_at.items():
        for li in me.polygons[i].loop_indices:
            uvs[li].uv = c
    return len(colour_at)
def _metal_map(out, name, sc, mats, size):
    import numpy as np
    baked = bpy.data.images.new("iov_metal_bake", size, size, alpha=False, float_buffer=True)
    baked.colorspace_settings.name = "Non-Color"
    for m in mats:
        nt = m.node_tree
        outn = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
        nt.links.new(nt.nodes["iov_metal"].outputs[0], outn.inputs["Surface"])
        tex = nt.nodes.active
        tex.image = baked
    sc.cycles.samples = 16
    bpy.ops.object.bake(type="EMIT")
    v = np.clip(_pixels(baked, size)[:, 0], 0.0, 1.0)
    img = bpy.data.images.new(name + "_metal", size, size, alpha=True)
    img.colorspace_settings.name = "Non-Color"
    flat = np.repeat(v[:, None], 4, axis=1).astype(np.float32)
    img.pixels.foreach_set(flat.reshape(-1))
    img.update()
    img.filepath_raw = os.path.join(out, name + "_metal.png")
    img.file_format = "PNG"
    img.save()
    print("IoV metal map:", name, "bare metal on %.0f%% of it" % (100.0 * float((v > 0.5).mean())))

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
def _value_noise(p, cell, seed):
    # smooth noise in the model's own space, one value a cell (cell: per axis, so it can be long one way)
    import numpy as np
    q = p / np.asarray(cell)[None, :]
    i = np.floor(q).astype(np.int64)
    f = q - i
    f = f * f * (3 - 2 * f)
    table = np.random.default_rng(seed).random(4096).astype(np.float32)
    def h(dx, dy, dz):
        k = ((i[:, 0] + dx) * 73856093) ^ ((i[:, 1] + dy) * 19349663) ^ ((i[:, 2] + dz) * 83492791)
        return table[k & 4095]
    out = 0.0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * h(dx, dy, dz)
    return out

def _marks_and_glow(image, where, facing, which, mats, lo, span, marks, size, grain=1.0, up=(0.0, 0.0, 1.0), grains=None, grain_cap=None):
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
            w = max(mk["width"], texel * mk.get("min_texels", 2.5)) * 0.5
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
    # the paint's shapes in the picture itself, as the game's own are painted: patches some 4-8 texels across,
    # drawn out along the thing's grain (its longest way, or down a hanging cloth), in three hard steps of value,
    # a second smaller set over them a little, and a faint speck (Fable's third review: the hard clusters of 2-3
    # texels, the same every way, read as a television's static, not as paint)
    onmodel = (part >= 0).astype(np.float32)
    ext = pos[part >= 0].max(axis=0) - pos[part >= 0].min(axis=0) if (part >= 0).any() else np.ones(3)
    along = np.zeros(3)
    along[int(np.argmax(ext))] = 1.0
    if grain < 0.99:  # (a worn cloth: its grain hangs down it)
        along = np.abs(np.array(up, dtype=np.float64))
    cell = np.where(along > 0.5, texel * 14.0, texel * 5.5)
    if grain_cap:
        cell = np.minimum(cell, np.where(along > 0.5, grain_cap[0], grain_cap[1]))
    big = _value_noise(pos, cell, 3)
    small = _value_noise(pos, cell * 0.45, 5)
    steps = np.where(big < 0.36, 0.86, np.where(big < 0.64, 1.0, 1.11))
    steps = steps * np.where(small < 0.30, 0.95, np.where(small > 0.72, 1.04, 1.0))
    speck = 0.975 + 0.05 * np.random.default_rng(11).random(size * size)
    # (grains: a part's own, by a word of its material's name: Ketill's mantle near plain, Fable's fifth review)
    g = np.full(size * size, float(grain), dtype=np.float32)
    for word, value in (grains or {}).items():
        g[np.isin(part, [i for i, m in enumerate(mats) if word.lower() in m.name.lower()])] = value
    k = 1.0 + (steps * speck - 1.0) * onmodel * g  # (grain: less of it on worn cloth, seen close)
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

def _build(m, base, kind, span, upv, image, ao_span=None):
    # (ao_span: how far its shade from closing in reaches, for a small part on a big creature, its material's
    # iov_ao_span, metres: Kólga's maiden's face, a metre tall on a 33 m serpent, had its sockets and lips black)
    ao_span = ao_span or span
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
    ao.inputs["Distance"].default_value = ao_span * 0.15
    occl = mul_add(ao.outputs["AO"], 0.50, 0.50)  # (lighter in its hollows than it was: dark things went black in the game, Fable's second review)
    ao_in = N("ShaderNodeAmbientOcclusion")
    ao_in.samples = 16
    ao_in.inside = True
    ao_in.inputs["Distance"].default_value = ao_span * 0.035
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
    lift = mul_add(updot.outputs["Value"], 0.16, 0.92)  # (a broader light from above, dark below: Fable's third review)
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
        # (its grain's lines across x, unless its material says otherwise, iov_grain_dir: a boat's planks run along
        # x, and lines across them made its hull a woven grid, the rowboat's first sheet)
        gd = str(m.get("iov_grain_dir", "X"))
        lines = math("GREATER_THAN", wave(7.0, gd, 5.0), 0.82)
        shade = math("MULTIPLY", shade, mul_add(lines, -0.38, 1.0))
        shade = math("MULTIPLY", shade, mul_add(wave(3.0, gd, 8.0), 0.20, 0.90))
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
    # where it is bare metal, for its metal map (paint's shine): its metal white, its rust and every other kind black
    metal = N("ShaderNodeEmission")
    metal.name = "iov_metal"
    if rust is not None:
        L(clamp(mul_add(rust, -1.3, 1.0), 0.0, 1.0), metal.inputs["Color"])
    else:
        metal.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0) if bare_metal(m.name) else (0.0, 0.0, 0.0, 1.0)
    tex = N("ShaderNodeTexImage")
    tex.image = image
    tex.interpolation = "Closest"
    nt.nodes.active = tex
