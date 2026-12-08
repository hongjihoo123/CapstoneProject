import numpy as np, zlib, struct, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Members", "HJH", "Test", "FireElement", "Textures")
os.makedirs(OUT, exist_ok=True)


def write_png(path, rgba):
    h, w, _ = rgba.shape
    data = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
    raw = b"".join(b"\x00" + data[y].tobytes() for y in range(h))

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0))
                + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def save(name, rgb, alpha):
    rgb = np.asarray(rgb, np.float32)
    alpha = np.clip(np.asarray(alpha, np.float32), 0, 1)
    write_png(os.path.join(OUT, name + ".png"), np.dstack([rgb, alpha]))
    print("wrote", name)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def vnoise(x, y, period, seed):
    g = np.random.default_rng(seed).random((period, period)).astype(np.float32)
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int)
    xf, yf = x - xi, y - yi
    u, v = xf * xf * (3 - 2 * xf), yf * yf * (3 - 2 * yf)
    a = g[yi % period, xi % period]
    b = g[yi % period, (xi + 1) % period]
    c = g[(yi + 1) % period, xi % period]
    d = g[(yi + 1) % period, (xi + 1) % period]
    return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v


def fbm(x, y, base=4, octaves=5, seed=0):
    out, amp, total = 0, 1.0, 0
    for o in range(octaves):
        p = base * 2 ** o
        out = out + amp * vnoise(x * p, y * p, p, seed + o)
        total += amp
        amp *= 0.5
    return out / total


STOPS = [0.0, 0.2, 0.42, 0.65, 0.88, 1.0]
RAMP = np.array([
    (0.18, 0.02, 0.0),
    (0.72, 0.10, 0.01),
    (1.0, 0.28, 0.03),
    (1.0, 0.50, 0.06),
    (1.0, 0.75, 0.22),
    (1.0, 0.93, 0.60),
], np.float32)


def heat_color(i):
    i = np.clip(i, 0, 1)
    return np.stack([np.interp(i, STOPS, RAMP[:, c]) for c in range(3)], -1).astype(np.float32)


def grid(n):
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    return (x + 0.5) / n * 2 - 1, 1 - (y + 0.5) / n * 2


def soften(rgb, alpha, passes):
    pre = np.dstack([rgb * alpha[..., None], alpha])
    k = np.array([1, 2, 1], np.float32) / 4
    for _ in range(passes):
        for ax in (0, 1):
            pad = np.pad(pre, [(1, 1) if a == ax else (0, 0) for a in range(3)], mode="edge")
            sl = lambda s: tuple(slice(s, s + pre.shape[a]) if a == ax else slice(None) for a in range(3))
            pre = pad[sl(0)] * k[0] + pad[sl(1)] * k[1] + pad[sl(2)] * k[2]
    a2 = pre[..., 3]
    return np.where(a2[..., None] > 1e-4, pre[..., :3] / np.maximum(a2[..., None], 1e-4), 0).astype(np.float32), a2


def flame_frame(n, t, seed):
    xs, yc = grid(n)
    xs = xs * 0.72
    ys = (yc + 1) / 2 * 0.78
    u = (xs + 1) / 2
    v = (ys * 0.9 - t * 2.0) % 1.0
    wx = fbm(u, (v + 0.37) % 1.0, 3, 3, seed + 50) - 0.5
    cx = (fbm(u * 0.3 + 0.35, (v * 0.5 + 0.2) % 1.0, 2, 3, seed + 90) - 0.5) * 1.2 * ys
    uu = np.clip(u + wx * 0.55 * ys, 0, 0.999)
    n1 = fbm(uu, v, 4, 5, seed)
    n2 = fbm(uu, (v * 1.7 + 0.5) % 1.0, 6, 4, seed + 20)
    g = np.random.default_rng(seed)
    prof = np.zeros_like(xs)
    for k, (hk, off, wk) in enumerate(((1.0, 0.0, 0.34), (0.72, -0.3, 0.26), (0.6, 0.32, 0.24))):
        ph = g.uniform(0, 1)
        sway = 0.22 * np.sin(2 * np.pi * (t * (1 + k % 2) + ph)) * ys
        ck = off + sway + cx * 0.7
        wid = wk * np.clip(1 - ys / hk, 0, 1) ** 0.55 + 0.02
        lobe = np.clip(1 - np.abs(xs - ck - wx * 0.3 * ys) / wid, 0, 1) ** 1.1
        lobe *= np.clip(1 - ys / hk, 0, 1) ** 0.8
        prof = np.maximum(prof, lobe)
    base = prof * (1 + 0.45 * np.exp(-ys * 6))
    inten = base * 1.25 - (n1 * 0.9 + n2 * 0.55) * (0.32 + 1.0 * ys)
    inten = np.clip(inten * 0.95, 0, 1)
    inten *= smooth(0.0, 0.05, ys)
    alpha = smooth(0.02, 0.7, inten) ** 1.2
    return soften(heat_color(inten), alpha, 4)


def ball_frame(n, t, seed):
    xs, ys = grid(n)
    u, v = (xs + 1) / 2, (ys + 1) / 2
    r = np.hypot(xs, ys)
    sh = (t * 0.6) % 1.0
    nse = fbm(u, (v + sh) % 1.0, 4, 5, seed) - 0.5
    nse2 = fbm((u + sh) % 1.0, v, 7, 4, seed + 30) - 0.5
    R = 0.3 + 0.7 * (1 - (1 - t) ** 2.2)
    edge = R * (1 + 1.1 * nse + 0.45 * nse2)
    body = np.clip((edge - r) / (0.42 * R + 0.04), 0, 1)
    heat = 1.0 - 0.82 * t ** 0.75
    core = np.clip(1 - r / (R * 0.65 + 0.02), 0, 1) ** 1.6
    inten = (body * (0.38 + 0.62 * core) + core * 0.35) * heat * 1.3
    inten -= np.clip(nse + 0.2, 0, 1) * t ** 1.2 * 0.5 * body
    inten = np.clip(inten, 0, 1)
    alpha = smooth(0.03, 0.4, inten) * (1 - smooth(0.78, 1.0, t))
    return soften(heat_color(inten), alpha, 4)


def flipbook(name, fn, seed, frames=8, cell=128, loop=False):
    n = cell * frames
    rgb = np.zeros((n, n, 3), np.float32)
    a = np.zeros((n, n), np.float32)
    total = frames * frames
    for k in range(total):
        t = k / (total if loop else total - 1)
        r, al = fn(cell, t, seed)
        iy, ix = divmod(k, frames)
        rgb[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = r
        a[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = al
    save(name, rgb, a)


def smoke_sheet(cell=256):
    n = cell * 2
    rgb = np.zeros((n, n, 3), np.float32)
    a = np.zeros((n, n), np.float32)
    for k in range(4):
        xs, ys = grid(cell)
        u, v = (xs + 1) / 2, (ys + 1) / 2
        r = np.hypot(xs, ys)
        nse = fbm(u, v, 3, 5, 200 + k * 7) - 0.5
        dens = smooth(0.95, 0.15, r * (1 + nse * 1.1))
        tone = 0.5 + 0.5 * smooth(-0.6, 0.8, ys * 0.8 - xs * 0.3)
        col = np.stack([0.12 + 0.2 * tone, 0.10 + 0.17 * tone, 0.09 + 0.14 * tone], -1)
        iy, ix = divmod(k, 2)
        rgb[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = col
        a[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = dens * 0.9
    save("T_FireSmoke", rgb, a)


def dot(n=128):
    xs, ys = grid(n)
    r = np.hypot(xs, ys)
    i = np.exp(-(r / 0.38) ** 2 * 2.2)
    save("T_FireEmber", heat_color(i * 1.05), np.clip(np.exp(-(r / 0.6) ** 2 * 2.4) * 1.2, 0, 1))


def streak(n=256):
    xs, ys = grid(n)
    i = np.exp(-((xs / 0.85) ** 2 * 2.2 + (ys / 0.11) ** 2 * 2.0))
    save("T_FireStreak", heat_color(i * 1.05), np.clip(i * 1.3, 0, 1))


def core(n=256):
    xs, ys = grid(n)
    r = np.hypot(xs, ys)
    i = np.exp(-r * r * 3.0)
    save("T_FireCore", heat_color(i * 0.95 + 0.05), smooth(1.0, 0.0, r) ** 1.5)


def ring_soft(n=512):
    xs, ys = grid(n)
    r = np.hypot(xs, ys)
    ang = (np.arctan2(ys, xs) / (2 * np.pi)) % 1.0
    nse = fbm(ang, r * 0.25, 8, 3, 77)
    d = np.abs(r - 0.82 - (nse - 0.5) * 0.06)
    i = np.exp(-(d / 0.045) ** 2) * (0.55 + 0.9 * nse) + np.exp(-(d / 0.16) ** 2) * 0.3
    i = np.clip(i, 0, 1)
    save("T_FireRingSoft", heat_color(i), smooth(0.02, 0.5, i) * smooth(1.0, 0.92, r))


def scorch(n=512):
    xs, ys = grid(n)
    r = np.hypot(xs, ys)
    th = np.arctan2(ys, xs)
    u, v = (xs + 1) / 2, (ys + 1) / 2
    wob = fbm((th / (2 * np.pi)) % 1.0, r * 0.3, 8, 3, 5)
    edge = 0.8 + (wob - 0.5) * 0.3
    ash = np.clip(smooth(edge, edge - 0.18, r) * 0.9, 0, 1)
    ridge = 1 - np.abs(2 * fbm(u, v, 5, 4, 31) - 1)
    crack = smooth(0.90, 0.97, ridge) * smooth(0.82, 0.25, r)
    glow = smooth(0.80, 0.96, ridge) * smooth(0.78, 0.2, r) * 0.6
    rgb = np.zeros((n, n, 3), np.float32) + np.array((0.03, 0.025, 0.02), np.float32)
    rgb = rgb * (1 - glow[..., None]) + np.array((0.9, 0.22, 0.03), np.float32) * glow[..., None]
    rgb = rgb * (1 - crack[..., None]) + np.array((1.0, 0.55, 0.1), np.float32) * crack[..., None]
    a = np.clip(np.maximum(ash * 0.8, np.maximum(crack, glow) * ash), 0, 1)
    save("T_FireScorch", rgb, a)


def chunk_sheet(cell=128):
    n = cell * 2
    rgb = np.zeros((n, n, 3), np.float32)
    a = np.zeros((n, n), np.float32)
    for k in range(4):
        xs, ys = grid(cell)
        g = np.random.default_rng(90 + k)
        cnt = int(g.integers(6, 9))
        ang = (np.arange(cnt) + g.uniform(-0.25, 0.25, cnt)) / cnt * 2 * np.pi
        rad = g.uniform(0.42, 0.86, cnt)
        th = np.arctan2(ys, xs) % (2 * np.pi)
        R = np.interp(th.ravel(), np.concatenate([ang - 2 * np.pi, ang, ang + 2 * np.pi]), np.concatenate([rad, rad, rad])).reshape(th.shape)
        inside = (R - np.hypot(xs, ys)) * 0.8
        dark = np.clip(inside / (2 / cell) + 0.5, 0, 1)
        lit = np.clip(1 - inside / 0.09, 0, 1) * smooth(-0.2, 0.6, xs * 0.7 - ys * 0.7) * dark
        col = np.array((0.12, 0.07, 0.05), np.float32) * (1 - lit[..., None]) + np.array((1.0, 0.45, 0.1), np.float32) * lit[..., None]
        iy, ix = divmod(k, 2)
        rgb[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = col
        a[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = dark
    save("T_FireChunk", rgb, a)


flipbook("T_FireFlipA", flame_frame, 11, loop=True)
flipbook("T_FireFlipB", flame_frame, 47, loop=True)
flipbook("T_FireBall", ball_frame, 5)
smoke_sheet()
dot()
streak()
core()
ring_soft()
scorch()
chunk_sheet()


def toon_puff_cell(cell, k):
    xs, ys = grid(cell)
    g = np.random.default_rng(300 + k * 13)
    h = np.zeros_like(xs)
    blobs = [(0.0, -0.05, 0.5)]
    for i in range(7):
        a = i / 7 * 2 * np.pi + g.uniform(-0.35, 0.35)
        d = g.uniform(0.25, 0.45)
        blobs.append((np.cos(a) * d, np.sin(a) * d * 0.85, g.uniform(0.22, 0.36)))
    for bx, by, br in blobs:
        r2 = (xs - bx) ** 2 + (ys - by) ** 2
        h = np.maximum(h, np.sqrt(np.clip(br * br - r2, 0, None)))
    u, v = (xs + 1) / 2, (ys + 1) / 2
    nse = fbm(u, v, 5, 4, 500 + k)
    gy, gx = np.gradient(h)
    nz = np.full_like(h, 2.0 / cell)
    norm = np.sqrt(gx * gx + gy * gy + nz * nz)
    lx, ly, lz = -0.45, -0.55, 0.7
    light = np.clip((-gx * lx - gy * ly + nz * lz) / norm, 0, 1)
    hn = h / max(h.max(), 1e-4)
    light = np.clip(light * 0.75 + hn * 0.35, 0, 1)
    dens = np.clip(hn * 0.8 + (nse - 0.5) * 0.45 + 0.12, 0, 1) * (h > 0)
    rgb = np.stack([np.zeros_like(h), light, np.zeros_like(h)], -1)
    return rgb, np.clip(dens * 1.4, 0, 1)


def toon_flip(name, seed):
    frames, cell = 8, 128
    n = frames * cell
    rgb = np.zeros((n, n, 3), np.float32)
    a = np.zeros((n, n), np.float32)
    for k in range(frames * frames):
        t = k / (frames * frames)
        xs, yc = grid(cell)
        ys = (yc + 1) / 2
        u = (xs + 1) / 2
        v = (ys * 0.8 - t * 2.0) % 1.0
        wx = fbm(u, (v + 0.37) % 1.0, 3, 3, seed + 50) - 0.5
        uu = np.clip(u + wx * 0.35 * ys, 0, 0.999)
        n1 = fbm(uu, v, 3, 4, seed)
        sway = 0.12 * np.sin(2 * np.pi * (t * 2 + 0.3)) * ys
        w = 0.75 * np.clip(1 - ys / 0.95, 0, 1) ** 0.75 + 0.02
        prof = np.clip(1 - np.abs(xs - sway - wx * 0.45 * ys) / w, 0, 1) ** 0.6
        dens = np.clip(prof * (1.2 - ys * 0.55) - n1 * (0.2 + 0.85 * ys), 0, 1) * smooth(0.0, 0.04, ys)
        light = np.clip(prof ** 1.6 * (0.95 - ys * 0.75), 0, 1)
        iy, ix = divmod(k, frames)
        rgb[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = np.stack([np.zeros_like(light), light, np.zeros_like(light)], -1)
        a[iy * cell:(iy + 1) * cell, ix * cell:(ix + 1) * cell] = np.clip(dens * 1.5, 0, 1)
    save(name, rgb, a)


sheet_rgb = np.zeros((512, 512, 3), np.float32)
sheet_a = np.zeros((512, 512), np.float32)
for _k in range(4):
    _r, _al = toon_puff_cell(256, _k)
    _iy, _ix = divmod(_k, 2)
    sheet_rgb[_iy * 256:(_iy + 1) * 256, _ix * 256:(_ix + 1) * 256] = _r
    sheet_a[_iy * 256:(_iy + 1) * 256, _ix * 256:(_ix + 1) * 256] = _al
save("T_ToonPuff", sheet_rgb, sheet_a)
toon_flip("T_ToonFlame", 23)


def swirl_cell(cell, k):
    xs, ys = grid(cell)
    g = np.random.default_rng(700 + k * 31)
    r = np.hypot(xs, ys)
    th = np.arctan2(ys, xs) % (2 * np.pi)
    out_i = np.zeros_like(xs)
    out_a = np.zeros_like(xs)
    strokes = [(0.64, 3.4, 0.21), (0.46, 2.4, 0.14)] if k % 2 == 0 else [(0.68, 3.8, 0.2), (0.4, 2.1, 0.13), (0.58, 1.6, 0.1)]
    for j, (r0, span, wmax) in enumerate(strokes):
        start = g.uniform(0, 2 * np.pi)
        s = ((th - start) % (2 * np.pi)) / span
        on = s <= 1.0
        sc = np.clip(s, 0, 1)
        prof = np.where(on, np.sin(np.pi * sc ** 0.55) ** 0.9, 0)
        rr = r0 + 0.08 * sc
        w = wmax * prof + 1e-4
        lick = (fbm((sc * 1.7) % 1.0, 0.3, 5, 3, 900 + k + j) - 0.5) * w * 0.9
        d = np.abs(r - rr - lick) / w
        fiber = fbm((sc * 0.9) % 1.0, np.clip((r - rr) / (w * 2.2) * 0.5 + 0.5, 0, 0.999), 6, 3, 800 + k * 7 + j)
        core = np.clip(1 - d, 0, 1)
        inten = core ** 1.3 * (0.55 + 0.6 * fiber) * (0.45 + 0.75 * (1 - sc))
        glow = np.exp(-(d / 2.2) ** 2) * prof * 0.35
        out_i = np.maximum(out_i, np.clip(inten, 0, 1))
        out_a = np.maximum(out_a, np.clip(core ** 0.9 * (0.7 + 0.4 * fiber) + glow, 0, 1))
    return heat_color(out_i * 1.1), np.clip(out_a, 0, 1)


_sw = np.zeros((1024, 1024, 3), np.float32)
_sa = np.zeros((1024, 1024), np.float32)
for _k in range(4):
    _r, _al = swirl_cell(512, _k)
    _iy, _ix = divmod(_k, 2)
    _sw[_iy * 512:(_iy + 1) * 512, _ix * 512:(_ix + 1) * 512] = _r
    _sa[_iy * 512:(_iy + 1) * 512, _ix * 512:(_ix + 1) * 512] = _al
save("T_FireSwirl", _sw, _sa)
