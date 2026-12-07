import numpy as np, zlib, struct, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Members", "HJH", "Test", "FireElement", "Textures", "T_SodFlame.png")
T = 512


def write_png(path, rgba):
    h, w, _ = rgba.shape
    data = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def vnoise(rng, gx, gy, n=T):
    g = rng.random((gy + 2, gx + 2)).astype(np.float32)
    ys = np.linspace(0, gy, n, endpoint=False, dtype=np.float32)
    xs = np.linspace(0, gx, n, endpoint=False, dtype=np.float32)
    y0 = ys.astype(int); x0 = xs.astype(int)
    fy = ys - y0; fx = xs - x0
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    a = g[np.ix_(y0, x0)]; b = g[np.ix_(y0, x0 + 1)]
    c = g[np.ix_(y0 + 1, x0)]; d = g[np.ix_(y0 + 1, x0 + 1)]
    top = a + (b - a) * fx[None, :]
    bot = c + (d - c) * fx[None, :]
    return top + (bot - top) * fy[:, None]


def fbm(rng, gx, gy, octaves=5):
    out = np.zeros((T, T), np.float32); amp = 0.5; norm = 0
    for o in range(octaves):
        out += amp * vnoise(rng, gx * 2 ** o, gy * 2 ** o); norm += amp; amp *= 0.5
    return out / norm


def warp(img, dx, dy, strength):
    yy, xx = np.mgrid[0:T, 0:T].astype(np.float32)
    sx = np.clip((xx + (dx - 0.5) * strength).astype(int), 0, T - 1)
    sy = np.clip((yy + (dy - 0.5) * strength).astype(int), 0, T - 1)
    return img[sy, sx]


def tile(seed):
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:T, 0:T].astype(np.float32)
    px = (xx / T - 0.5) * 2
    py = (yy / T - 0.5) * 2
    wx = fbm(rng, 3, 3, 4); wy = fbm(rng, 3, 3, 4)
    qx = px + (wx - 0.5) * 0.9
    qy = py + (wy - 0.5) * 0.9
    r = np.sqrt(qx * qx + (qy * 0.92) ** 2)
    ang = np.arctan2(qy, qx)
    tongue = 0.5 + 0.5 * np.sin(ang * rng.integers(5, 8) + fbm(rng, 4, 4, 3) * 9.0)
    radius = 0.62 + 0.3 * tongue * (0.4 + 0.6 * fbm(rng, 4, 4, 3))
    n = fbm(rng, 6, 6, 5)
    density = (radius - r) * 2.2 + (n - 0.5) * 1.1
    density = np.clip(density, 0, 1)
    swirl = fbm(rng, 5, 9, 5)
    swirl = warp(swirl, wx, wy, 60)
    light = np.clip(density * 1.35 - 0.12 + (swirl - 0.5) * 0.7 - r * 0.25, 0, 1)
    rgb = np.dstack([light, light, light])
    rgb[..., 1] = light
    return np.dstack([rgb[..., 0] * 0 + light, light, light, density])


tiles = [tile(s) for s in (11, 29, 47, 83)]
sheet = np.zeros((T * 2, T * 2, 4), np.float32)
for i, t in enumerate(tiles):
    cx, cy = i % 2, i // 2
    sheet[cy * T:(cy + 1) * T, cx * T:(cx + 1) * T] = t
write_png(OUT, sheet)
print("wrote", OUT)
