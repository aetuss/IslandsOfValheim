# Our own wood pictures for the lighthouse (models/lighthouse.py writes them beside its masonry, lighthouse_tex.png):
#   lighthouse_wood_tex.png: timber, its grain along u (the way models/lighthouse.py's grain() lays it), boards' tones
#     changing softly across; 1024 px for 2 x 2 m (512 px a metre), seamless both ways, opaque;
#   lighthouse_shingle_tex.png: the roof's split-wood shingles, eight rows to the picture (0.25 m each, a row's foot at
#     the bottom of its band, v up the slope), staggered, each shingle its own tone, the grain down the slope.
# The game's wood pictures are 128 px atlases stretched over our parts: close by on the stair and the gallery they were
# coarse blocks (the lighthouse's check, 2026-12-18). Coloured to the game's own (the pole's planks, the dark wood's
# shingle half), so the tower reads the same from outside, only sharp.
import numpy as np


def _noise(rng, size, cell_u, cell_v, yy, xx):
    # smooth value noise, seamless, its lattice cells cell_u x cell_v pixels (long along the grain)
    nu, nv = size // cell_u, size // cell_v
    g = rng.random((nv + 1, nu + 1))
    g[-1, :] = g[0, :]
    g[:, -1] = g[:, 0]
    fy, fx = (yy / cell_v) % nv, (xx / cell_u) % nu  # (wrapped: a warped row may reach past the edge)
    y0, x0 = fy.astype(int), fx.astype(int)
    ty, tx = fy - y0, fx - x0
    ty, tx = ty * ty * (3 - 2 * ty), tx * tx * (3 - 2 * tx)
    a, b, c, d = g[y0, x0], g[y0, x0 + 1], g[y0 + 1, x0], g[y0 + 1, x0 + 1]
    return (a * (1 - tx) + b * tx) * (1 - ty) + (c * (1 - tx) + d * tx) * ty


def _save(name, path, col):
    import bpy
    size = col.shape[0]
    rgba = np.concatenate([np.clip(col, 0.0, 1.0), np.ones((size, size, 1))], axis=-1)
    img = bpy.data.images.new(name, size, size, alpha=True)
    img.pixels.foreach_set(rgba[::-1].astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    return path


def _match(col, mean):
    # the picture's mean made the game's picture's mean (its tone kept)
    m = col.reshape(-1, 3).mean(axis=0)
    return col * (np.array(mean) / m)[None, None, :]


def wood(path, size=1024, seed=11):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float64)
    # boards across (v), 0.16 to 0.3 m, each its own tone, soft edges between them (no hard seams: posts and rails
    # are cut from one board)
    bounds = [0]
    while bounds[-1] < size:
        bounds.append(bounds[-1] + int(rng.uniform(0.16, 0.30) * 512))
    bounds[-1] = size
    tone = np.ones(size)
    for a, b in zip(bounds, bounds[1:]):
        tone[a:b] = rng.uniform(0.88, 1.10)
    k = np.exp(-np.linspace(-2, 2, 25) ** 2)
    k /= k.sum()
    tone = np.convolve(np.concatenate([tone[-12:], tone, tone[:12]]), k, mode="valid")
    board = tone[yy.astype(int)]
    # the grain: fine streaks along u, bent a little by slow noise; long darker streaks; fine fibre
    warp = _noise(rng, size, 256, 64, yy, xx)
    streak = _noise(rng, size, 128, 4, yy + 18.0 * (warp - 0.5), xx)
    long_dark = _noise(rng, size, 512, 16, yy, xx)
    fibre = _noise(rng, size, 32, 2, yy, xx)
    blotch = _noise(rng, size, 128, 128, yy, xx)
    v = 0.78 + 0.26 * streak + 0.10 * fibre + 0.10 * blotch
    v -= 0.22 * np.clip((0.35 - long_dark) * 3.0, 0.0, 1.0)
    v = v * board
    base = np.array([1.0, 0.76, 0.46])
    col = base[None, None, :] * v[..., None]
    # a few knots: dark ovals, the grain bending round them
    for _ in range(5):
        cx, cy = rng.uniform(0, size), rng.uniform(0, size)
        dx = ((xx - cx + size / 2) % size - size / 2) / 26.0
        dy = ((yy - cy + size / 2) % size - size / 2) / 9.0
        r = np.sqrt(dx * dx + dy * dy)
        col *= (1.0 - 0.45 * np.exp(-r * r * 1.4))[..., None]
    return _save("lighthouse_wood_tex", path, _match(col, (0.36, 0.272, 0.165)))


def shingles(path, size=1024, rows=8, seed=23):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float64)
    rh = size // rows
    row = (yy // rh).astype(int)
    ly = yy - row * rh                       # within its row, 0 at the picture's row top (v up the slope: the image's top is up)
    foot_t = ly / rh                         # 0 at the row's top, 1 at its foot (the shingle's exposed end)
    col = np.zeros((size, size, 3))
    sid = np.zeros((size, size), dtype=int)
    jd = np.zeros((size, size))
    xs = np.arange(size)
    nid = 0
    for r in range(rows):
        start = rng.integers(0, size)
        edges = [start]
        while True:
            w = int(rng.uniform(0.12, 0.24) * 512)
            if edges[-1] + w >= start + size - int(0.10 * 512):
                break
            edges.append(edges[-1] + w)
        edges = np.array(edges)
        rel = (xs - start) % size + start
        d = np.min(np.abs(((rel[:, None] - np.concatenate([edges, [start + size]])[None, :]) + size / 2) % size - size / 2), axis=1)
        bid = np.searchsorted(edges, rel, side="right") - 1 + nid
        m = row == r
        jd[m] = np.broadcast_to(d, (size, size))[m]
        sid[m] = np.broadcast_to(bid, (size, size))[m]
        nid += len(edges)
    tone = rng.uniform(0.80, 1.20, 4096)[sid % 4096]
    grain = _noise(rng, size, 3, 96, yy, xx)
    fibre = _noise(rng, size, 2, 24, yy, xx)
    blotch = _noise(rng, size, 64, 64, yy, xx)
    v = tone * (0.80 + 0.22 * grain + 0.10 * fibre + 0.10 * blotch)
    # each shingle's foot a little lighter (weathered, in the light), its top in the shadow of the row above
    v *= 0.72 + 0.34 * foot_t
    # the gaps between shingles and the row's foot: dark
    gap = np.clip((jd - 2.0) / 3.0, 0.0, 1.0)
    foot = np.clip((rh - 1 - ly) / 4.0, 0.0, 1.0)
    v *= 0.35 + 0.65 * gap * foot
    base = np.array([1.0, 0.82, 0.57])
    col = base[None, None, :] * v[..., None]
    return _save("lighthouse_shingle_tex", path, _match(col, (0.162, 0.133, 0.092)))
