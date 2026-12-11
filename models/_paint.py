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

def paint(out, name, size=128, up=(0.0, 0.0, 1.0)):
    sc = bpy.context.scene
    meshes = [o for o in sc.objects if o.type == "MESH"]
    if not meshes:
        return
    span = max((max(v.co[i] for o in meshes for v in o.data.vertices) - min(v.co[i] for o in meshes for v in o.data.vertices)) for i in range(3)) or 0.1
    # one unwrapping for them all: big pieces (a wide angle), each at the same density, packed into one picture
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    sc.tool_settings.use_uv_select_sync = True  # (the unwrapping's pieces chosen with the mesh: after a turn out of edit mode they
    # were not, and the packing left them in a corner)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(72), island_margin=0.06, scale_to_bounds=False)
    bpy.ops.uv.average_islands_scale()
    # (wide gaps between the pieces, each piece's colour spread into its half of the gap: far off the game draws
    # the picture made small, and narrow gaps let the trousers' pale stitches run into their canvas, the user saw)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.06)
    bpy.ops.object.mode_set(mode="OBJECT")
    # the picture's empty ground the model's own mean colour, not black (far off the game draws the picture made
    # small, and black between the pieces ran into their colours)
    looks = [m.get("iov_look") for o in meshes for m in o.data.materials if m is not None and m.get("iov_look")]
    mean = [sum(l[i] for l in looks) / len(looks) for i in range(3)] if looks else [0.5, 0.5, 0.5]
    image = bpy.data.images.new(name + "_tex", size, size, alpha=False)
    image.generated_color = (*[c ** 2.2 for c in mean], 1.0)
    upv = Vector(up)
    done = set()
    for o in meshes:
        for m in o.data.materials:
            if m is None or m.name in done:
                continue
            done.add(m.name)
            look = m.get("iov_look")
            base = list(look[:3]) if look else [0.6, 0.6, 0.6]
            _build(m, base, kind_of(m.name), span, upv, image)
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 32
    sc.render.bake.margin = max(3, size // 32)
    sc.view_settings.view_transform = "Standard"
    bpy.ops.object.bake(type="EMIT")
    image.filepath_raw = os.path.join(out, name + "_tex.png")
    image.file_format = "PNG"
    image.save()
    print("IoV painted:", name, size)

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
    occl = mul_add(ao.outputs["AO"], 0.60, 0.40)
    ao_in = N("ShaderNodeAmbientOcclusion")
    ao_in.samples = 16
    ao_in.inside = True
    ao_in.inputs["Distance"].default_value = span * 0.035
    convex = math("SUBTRACT", 1.0, ao_in.outputs["AO"])
    edge = mul_add(clamp(math("MULTIPLY", convex, 1.6), 0.0, 1.0), 0.45, 1.0)
    # big blotches and a fine grain
    blotch = clamp(mul_add(math("SUBTRACT", noise(2.5, 2.0), 0.5), 0.60, 1.0), 0.72, 1.28)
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
    dirt = clamp(mul_add(low.outputs["Value"], 0.45, 0.86), 0.62, 1.05)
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
