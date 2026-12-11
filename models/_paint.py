# Each model's own painted texture, in the game's way (its things are painted, not flat colour: the user's,
# 2026-12-11, of the first worn vest: "a toy"): every part's colour, darkened where the shape closes in on itself
# (ambient occlusion), lit a little from above, its edges caught lighter, and a grain of its own over it (wool,
# wood, leather, metal...), all baked by Cycles into one picture, <name>_tex.png, on the model's own unwrapping.
# The game shows the picture as it is (the mod's material: the texture, white colour); the looks keep only each
# part's gloss, metal and glow.
import bpy, os, math
from mathutils import Vector

GRAIN = {
    # a part's grain by its material's name: (noise scale per model size, how strong, streaks along x)
    "wool": (90.0, 0.22, False), "felt": (90.0, 0.16, False), "tunic": (120.0, 0.14, False), "linen": (120.0, 0.14, False),
    "wood": (18.0, 0.30, True), "frame": (18.0, 0.30, True), "cork": (60.0, 0.30, False), "bucket": (18.0, 0.30, True),
    "leather": (45.0, 0.20, False), "belt": (45.0, 0.20, False), "trim": (45.0, 0.18, False), "pouch": (45.0, 0.20, False),
    "iron": (70.0, 0.16, False), "steel": (70.0, 0.12, False), "brass": (70.0, 0.10, False), "gold": (70.0, 0.08, False),
    "canvas": (110.0, 0.20, False), "fur": (170.0, 0.34, True), "clay": (40.0, 0.20, False), "glaze": (30.0, 0.10, False), "meat": (35.0, 0.30, False),
    "stone": (55.0, 0.26, False), "barnacle": (120.0, 0.20, False), "weed": (90.0, 0.20, True), "oil": (30.0, 0.08, False),
    "honey": (25.0, 0.06, False), "tar": (40.0, 0.10, False), "ash": (140.0, 0.30, False), "birch": (18.0, 0.26, True), "cloth": (110.0, 0.20, False),
    "rope": (150.0, 0.24, True), "net": (150.0, 0.24, True), "twine": (150.0, 0.24, True), "lacing": (150.0, 0.24, True),
}

def _grain(name):
    low = name.lower()
    for key, g in GRAIN.items():
        if key in low:
            return g
    return (50.0, 0.14, False)

def paint(out, name, size=256, up=(0.0, 0.0, 1.0)):
    sc = bpy.context.scene
    meshes = [o for o in sc.objects if o.type == "MESH"]
    if not meshes:
        return
    span = max((max(v.co[i] for o in meshes for v in o.data.vertices) - min(v.co[i] for o in meshes for v in o.data.vertices)) for i in range(3)) or 0.1
    # one unwrapping for them all, packed into one picture
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.035, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    # the picture's empty ground the model's own mean colour, not black: far off, the game draws a model with its
    # picture made small, and black between the pieces ran into their colours (the honey pot showed dark green, the
    # user saw)
    looks = [m.get("iov_look") for o in meshes for m in o.data.materials if m is not None and m.get("iov_look")]
    mean = [sum(l[i] for l in looks) / len(looks) for i in range(3)] if looks else [0.5, 0.5, 0.5]
    image = bpy.data.images.new(name + "_tex", size, size, alpha=False)
    image.generated_color = (*[c ** 2.2 for c in mean], 1.0)
    done = set()
    for o in meshes:
        for m in o.data.materials:
            if m is None or m.name in done:
                continue
            done.add(m.name)
            look = m.get("iov_look")
            base = list(look[:3]) if look else [0.6, 0.6, 0.6]
            glow = list(look[5:8]) if look and len(look) >= 8 else [0, 0, 0]
            scale, strength, streaks = _grain(m.name)
            nt = m.node_tree
            for n in list(nt.nodes):
                nt.nodes.remove(n)
            outn = nt.nodes.new("ShaderNodeOutputMaterial")
            emit = nt.nodes.new("ShaderNodeEmission")
            nt.links.new(emit.outputs[0], outn.inputs["Surface"])
            # (all in the picture's own colours, sRGB: the bake writes what it is given)
            ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
            ao.samples = 16
            ao.inputs["Distance"].default_value = span * 0.18
            geo = nt.nodes.new("ShaderNodeNewGeometry")
            coord = nt.nodes.new("ShaderNodeTexCoord")
            mapping = nt.nodes.new("ShaderNodeMapping")
            mapping.inputs["Scale"].default_value = (scale / span * (0.25 if streaks else 1.0), scale / span, scale / span)
            nt.links.new(coord.outputs["Object"], mapping.inputs["Vector"])
            noise = nt.nodes.new("ShaderNodeTexNoise")
            noise.inputs["Detail"].default_value = 6.0
            nt.links.new(mapping.outputs[0], noise.inputs["Vector"])
            # shade = 0.48 + 0.52*ao, a little lit from above, edges caught, the grain over it
            def math_node(op, a=None, b=None, va=None, vb=None):
                n = nt.nodes.new("ShaderNodeMath")
                n.operation = op
                if a is not None:
                    nt.links.new(a, n.inputs[0])
                else:
                    n.inputs[0].default_value = va
                if b is not None:
                    nt.links.new(b, n.inputs[1])
                else:
                    n.inputs[1].default_value = vb
                return n.outputs[0]
            occl = math_node("MULTIPLY_ADD", ao.outputs["AO"], None, vb=0.70)
            occl.node.inputs[2].default_value = 0.30
            updot = nt.nodes.new("ShaderNodeVectorMath")
            updot.operation = "DOT_PRODUCT"
            nt.links.new(geo.outputs["Normal"], updot.inputs[0])
            updot.inputs[1].default_value = up
            lift = math_node("MULTIPLY_ADD", updot.outputs["Value"], None, vb=0.16)
            lift.node.inputs[2].default_value = 0.94
            edge = math_node("SUBTRACT", geo.outputs["Pointiness"], None, vb=0.5)
            edge = math_node("MULTIPLY", edge, None, vb=2.2)
            edge = math_node("MAXIMUM", edge, None, vb=0.0)
            edge = math_node("MULTIPLY_ADD", edge, None, vb=0.70)
            edge.node.inputs[2].default_value = 1.0
            grain = math_node("SUBTRACT", noise.outputs["Fac"], None, vb=0.5)
            grain = math_node("MULTIPLY_ADD", grain, None, vb=strength * 3)
            grain.node.inputs[2].default_value = 1.0
            shade = math_node("MULTIPLY", occl, lift)
            shade = math_node("MULTIPLY", shade, edge)
            shade = math_node("MULTIPLY", shade, grain)
            if streaks:
                # wood and rope: bands along the grain, as painted planks and strands have
                wave = nt.nodes.new("ShaderNodeTexWave")
                wave.wave_type = "BANDS"
                wave.bands_direction = "X"
                wave.inputs["Scale"].default_value = 6.0
                wave.inputs["Distortion"].default_value = 6.0
                wave.inputs["Detail"].default_value = 3.0
                nt.links.new(mapping.outputs[0], wave.inputs["Vector"])
                bands = math_node("MULTIPLY_ADD", wave.outputs["Fac"], None, vb=0.30)
                bands.node.inputs[2].default_value = 0.82
                shade = math_node("MULTIPLY", shade, bands)
            # and darker low down, as worn things get (the lower a point, the dirtier)
            low = nt.nodes.new("ShaderNodeVectorMath")
            low.operation = "DOT_PRODUCT"
            nt.links.new(coord.outputs["Object"], low.inputs[0])
            low.inputs[1].default_value = tuple(c / span for c in up)
            dirt = math_node("MULTIPLY_ADD", low.outputs["Value"], None, vb=0.25)
            dirt.node.inputs[2].default_value = 0.88
            dirt = math_node("MINIMUM", dirt, None, vb=1.05)
            dirt = math_node("MAXIMUM", dirt, None, vb=0.70)
            shade = math_node("MULTIPLY", shade, dirt)
            rgb = nt.nodes.new("ShaderNodeRGB")
            rgb.outputs[0].default_value = (*[c ** 2.2 for c in base], 1.0)  # (the bake works in linear light; the picture is saved in sRGB)
            mix = nt.nodes.new("ShaderNodeVectorMath")
            mix.operation = "SCALE"
            nt.links.new(rgb.outputs[0], mix.inputs[0])
            nt.links.new(shade, mix.inputs["Scale"])
            nt.links.new(mix.outputs[0], emit.inputs["Color"])
            tex = nt.nodes.new("ShaderNodeTexImage")
            tex.image = image
            nt.nodes.active = tex
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24
    sc.render.bake.margin = max(4, size // 64)  # (wide enough that no piece's colour bleeds into its neighbour's: white specks on the vest)
    sc.view_settings.view_transform = "Standard"
    bpy.ops.object.bake(type="EMIT")
    image.filepath_raw = os.path.join(out, name + "_tex.png")
    image.file_format = "PNG"
    image.save()
    print("IoV painted:", name, size)
