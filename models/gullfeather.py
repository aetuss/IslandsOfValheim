# The Gull Feather: a long white wing feather, grey-black at its tip, its quill bare at the root, lying a little
# curved, with a notch or two in its vane as a real one has.
#   blender --background --factory-startup --python models/gullfeather.py -- <out folder>
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from _iov import *
import bmesh
from mathutils import Vector

out = begin()

L = 0.15      # half its length (along x)
H = 0.0011    # half the vane's thickness

def width_top(x):
    t = (x + 0.10) / (L + 0.10)  # 0 at the vane's root, 1 at the tip
    return 0.013 + 0.022 * math.sin(min(1.0, t * 1.25) * math.pi / 2) * (1.0 - max(0.0, t - 0.75) / 0.25 * 0.85)

def width_bottom(x):
    return width_top(x) * 0.55

def vane(x0, x1, steps, notches):
    # the vane between x0 and x1 as a flat slab: its outline, top edge from root to tip and back along the bottom
    top = []
    for s in range(steps + 1):
        x = x0 + (x1 - x0) * s / steps
        w = width_top(x)
        for nx in notches:
            if abs(x - nx) < 0.006:
                w *= 0.55
        top.append((x, w))
    bottom = [(x0 + (x1 - x0) * s / steps, -width_bottom(x0 + (x1 - x0) * s / steps)) for s in range(steps, -1, -1)]
    outline = top + bottom
    if x1 >= L - 1e-6:
        outline = top[:-1] + [(L + 0.006, 0.0)] + bottom[1:]
    bm = bmesh.new()
    up = [bm.verts.new((x, y, H)) for x, y in outline]
    down = [bm.verts.new((x, y, -H)) for x, y in outline]
    bm.faces.new(up)
    bm.faces.new(list(reversed(down)))
    m = len(outline)
    for i in range(m):
        j = (i + 1) % m
        bm.faces.new((up[i], down[i], down[j], up[j]))
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm

def bend(bm):
    # a gentle curve along it, and up at both ends as it lies
    for v in bm.verts:
        t = v.co.x / L
        v.co.y += 0.012 * t * t
        v.co.z += 0.008 * t * t + 0.004
    return bm

link("Vane", bend(vane(-0.10, 0.075, 12, (-0.02, 0.035))), material("IoV_FeatherWhite", (0.78, 0.78, 0.76), 0.9), smooth=False)
link("Tip", bend(vane(0.075, L, 5, ())), material("IoV_FeatherTip", (0.22, 0.23, 0.25), 0.85), smooth=False)
shaft = [(x, 0.0, 0.0) for x in (-L, -0.12, -0.10, -0.04, 0.03, 0.09, L - 0.01)]
quill = tube(shaft, 0.0032, 6)
for v in quill.verts:
    t = (v.co.x + L) / (2 * L)
    k = 1.0 - 0.6 * t
    v.co.y *= k
    v.co.z *= k
link("Quill", bend(quill), material("IoV_FeatherQuill", (0.86, 0.82, 0.70), 0.7), smooth=False)

# its barbs painted, slanting out from the quill, and the grey creeping in towards the tip (Fable's review: too
# white, too clean)
marks = []
for k in range(16):
    x = -0.095 + 0.0105 * k
    for sgn in (1, -1):
        w = width_top(x) if sgn > 0 else width_bottom(x)
        t0, t1 = x / L, (x + 0.016) / L
        marks.append(stroke([(x, 0.012 * t0 * t0, 0.008 * t0 * t0 + 0.004 + H), (x + 0.016, sgn * w * 0.9 + 0.012 * t1 * t1, 0.008 * t1 * t1 + 0.004 + H)],
                            0.0018, (0.60, 0.60, 0.60), part="FeatherWhite"))
marks.append(patch((0.07, 0.01, 0.01), 0.04, (0.48, 0.48, 0.50), 0.6, part="FeatherWhite"))
marks.append(patch((-0.06, 0.0, 0.01), 0.03, (0.66, 0.62, 0.54), 0.4, part="FeatherWhite"))
export(out, "gullfeather", icon_from=(0.30, -0.45, 0.85), icon_roll=-35.0, length=0.38, marks=marks, texture=256)  # (beside the game's feathers: Fable's scale chart)
pictures(out, "gullfeather", (0.0, 0.0, 0.01), 0.12)
