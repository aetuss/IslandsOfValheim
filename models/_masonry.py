# Our own masonry picture for the lighthouse's inside (models/lighthouse.py writes it as lighthouse_tex.png): dressed
# stone blocks in courses with mortar joints, 1024 px for 2 x 2 m (512 px a metre), seamless both ways, opaque.
# The game's stone pictures are 128 px and cut where their alpha is low: close by on the stair they were coarse blocks
# and torn black holes (the user's tries, 2026-12-18). Coloured to sit with the game's grey Meadows stone outside.
import numpy as np

def rubble(path, size=1024, cells=9, seed=31, mean=(0.523, 0.505, 0.473)):
    # the outside's dry stone (lighthouse_stone_tex.png): rounded field stones of mixed size packed close, dark gaps
    # between, each stone domed (lighter in its middle) and its own tone; 1024 px for 2 x 2 m, seamless, opaque; its mean
    # the game's grey Meadows stone's (the part of its picture the tower used), so from afar it reads as approved, sharp
    # close by (2026-12-18, the user: the outside stone pixelated up close)
    import bpy
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float64)
    step = size / cells
    pts = []
    for i in range(cells):
        for j in range(cells):
            pts.append(((i + rng.uniform(0.15, 0.85)) * step, (j + rng.uniform(0.15, 0.85)) * step))
    f1 = np.full((size, size), 1e9)
    f2 = np.full((size, size), 1e9)
    sid = np.zeros((size, size), dtype=int)
    for k, (px, py) in enumerate(pts):
        dx = np.abs(xx - px)
        dy = np.abs(yy - py)
        dx = np.minimum(dx, size - dx)
        dy = np.minimum(dy, size - dy)
        d = np.sqrt(dx * dx + dy * dy * 1.25)   # (a little wider than tall, as laid stones are)
        closer = d < f1
        f2 = np.where(closer, f1, np.minimum(f2, d))
        sid = np.where(closer, k, sid)
        f1 = np.where(closer, d, f1)
    edge = f2 - f1
    n = size // 32
    g = rng.random((n + 1, n + 1)); g[-1, :] = g[0, :]; g[:, -1] = g[:, 0]
    fy, fx = (yy / 32) % n, (xx / 32) % n
    y0, x0 = fy.astype(int), fx.astype(int)
    ty, tx = fy - y0, fx - x0
    mid = (g[y0, x0] * (1 - tx) + g[y0, x0 + 1] * tx) * (1 - ty) + (g[y0 + 1, x0] * (1 - tx) + g[y0 + 1, x0 + 1] * tx) * ty
    m = size // 8
    h = rng.random((m + 1, m + 1)); h[-1, :] = h[0, :]; h[:, -1] = h[0:, 0]
    fy8, fx8 = (yy / 8) % m, (xx / 8) % m
    a0, b0 = fy8.astype(int), fx8.astype(int)
    sy, sx = fy8 - a0, fx8 - b0
    blot = (h[a0, b0] * (1 - sx) + h[a0, b0 + 1] * sx) * (1 - sy) + (h[a0 + 1, b0] * (1 - sx) + h[a0 + 1, b0 + 1] * sx) * sy
    fine = rng.random((size, size))
    fine = (fine + np.roll(fine, 1, 0) + np.roll(fine, 1, 1) + np.roll(np.roll(fine, 1, 0), 1, 1)) / 4
    tone = rng.uniform(0.78, 1.20, len(pts))[sid]
    warm = rng.uniform(-0.04, 0.04, len(pts))[sid]
    rough = edge + 9.0 * (blot - 0.5) + 6.0 * (mid - 0.5)   # (the stones' edges uneven, the gaps wider and narrower)
    dome = np.clip(rough / (step * 0.42), 0.0, 1.0) ** 0.6
    v = tone * (0.50 + 0.50 * dome) * (0.74 + 0.30 * mid + 0.22 * (blot - 0.5) + 0.16 * (fine - 0.5))
    gap = np.clip((rough - 3.0) / 5.0, 0.0, 1.0)
    v = v * (0.38 + 0.62 * gap)
    col = np.stack([v * (1 + warm), v, v * (1 - warm)], axis=-1)
    col = col * (np.array(mean) / col.reshape(-1, 3).mean(axis=0))[None, None, :]
    rgba = np.concatenate([np.clip(col, 0.0, 1.0), np.ones((size, size, 1))], axis=-1)
    img = bpy.data.images.new("lighthouse_stone_tex", size, size, alpha=True)
    img.pixels.foreach_set(rgba[::-1].astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    return path


def masonry(path, size=1024, courses=8, seed=7):
    import bpy
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float64)

    def noise(cell):
        # smooth value noise, seamless: the lattice wraps at the picture's edge
        n = size // cell
        g = rng.random((n + 1, n + 1))
        g[-1, :] = g[0, :]
        g[:, -1] = g[:, 0]
        fy, fx = yy / cell, xx / cell
        y0, x0 = fy.astype(int), fx.astype(int)
        ty, tx = fy - y0, fx - x0
        ty, tx = ty * ty * (3 - 2 * ty), tx * tx * (3 - 2 * tx)
        a, b, c, d = g[y0, x0], g[y0, x0 + 1], g[y0 + 1, x0], g[y0 + 1, x0 + 1]
        return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty

    big, mid, fine = noise(128), noise(32), noise(8)
    ch = size // courses
    course = (yy // ch).astype(int)
    ly = yy - course * ch
    # each course's joints: blocks 0.35 to 0.7 m long, the course started anywhere (wrapping round)
    joint_d = np.zeros((size, size))
    block_id = np.zeros((size, size), dtype=int)
    tone = rng.uniform(0.86, 1.12, 4096)
    warm = rng.uniform(-0.035, 0.035, 4096)
    xs = np.arange(size)
    nid = 0
    for c in range(courses):
        start = rng.integers(0, size)
        edges = [start]
        while True:
            w = rng.integers(int(0.35 * size / 2), int(0.70 * size / 2))
            if edges[-1] + w >= start + size - int(0.30 * size / 2):
                break
            edges.append(edges[-1] + w)
        edges = np.array(edges)
        # distance from each column to the nearest joint (round the wrap), and which block it is in
        rel = (xs - start) % size + start
        d = np.min(np.abs(((rel[:, None] - np.concatenate([edges, [start + size]])[None, :]) + size / 2) % size - size / 2), axis=1)
        bid = np.searchsorted(edges, rel, side="right") - 1 + nid
        rows = course == c
        joint_d[rows] = np.broadcast_to(d, (size, size))[rows]
        block_id[rows] = np.broadcast_to(bid, (size, size))[rows]
        nid += len(edges)
    edge = np.minimum(joint_d, np.minimum(ly, ch - 1 - ly))
    ragged = edge - 2.2 * (mid - 0.5) - 1.2 * (fine - 0.5)   # (joints a little uneven, the stones' corners worn)
    stone = np.array([0.47, 0.46, 0.43])
    t = tone[block_id % 4096][..., None]
    wv = warm[block_id % 4096][..., None]
    col = stone[None, None, :] * t * (0.80 + 0.22 * big[..., None] + 0.20 * mid[..., None] + 0.12 * fine[..., None])
    col = col + np.stack([wv[..., 0], wv[..., 0] * 0.4, -wv[..., 0]], axis=-1)
    bevel = np.clip(ragged / 14.0, 0.0, 1.0)[..., None]
    col = col * (0.70 + 0.30 * bevel)                         # (darker into the joint: each stone reads as a block)
    mortar = np.array([0.27, 0.26, 0.24])[None, None, :] * (0.85 + 0.25 * fine[..., None])
    m = (ragged < 4.0)[..., None]
    col = np.where(m, mortar, col)
    col = np.clip(col, 0.0, 1.0)
    rgba = np.concatenate([col, np.ones((size, size, 1))], axis=-1)
    img = bpy.data.images.new("lighthouse_tex", size, size, alpha=True)
    img.pixels.foreach_set(rgba[::-1].astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    return path
