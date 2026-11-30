import bpy, bmesh, math, random, os, sys
from mathutils import Vector, Matrix, noise

HERE = os.path.dirname(os.path.abspath(__file__))
random.seed(7)

SC = 300.0
CX = 600.0
GY = 1153.0
ELEV = math.radians(12.0)


def X(px):
    return (px - CX) / SC


def Z(py, d):
    return ((GY - py) / SC - d * math.sin(ELEV)) / math.cos(ELEV)


def P(px, py, d):
    return Vector((X(px), d, Z(py, d)))


def mirror_px(pts):
    return [((2 * CX - p[0]),) + tuple(p[1:]) for p in pts][::-1]


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

PARTS = []


def new_obj(name, verts, faces, kind, bevel=0.0, jitter=0.0, shade=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0:
        edges = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(28)]
        bmesh.ops.bevel(bm, geom=edges, offset=bevel, segments=1, profile=0.5, affect='EDGES', clamp_overlap=True)
    if jitter > 0:
        long_edges = [e for e in bm.edges if e.calc_length() > 0.16]
        if long_edges:
            bmesh.ops.subdivide_edges(bm, edges=long_edges, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        for v in bm.verts:
            n = noise.noise_vector(v.co * 7.3)
            v.co += n * jitter
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    scene.collection.objects.link(ob)
    ob["kind"] = kind
    if kind in ("glow", "water"):
        col = me.color_attributes.new("Col", 'FLOAT_COLOR', 'CORNER')
        zs = [v.co.z for v in me.vertices]
        lo, hi = min(zs), max(zs)
        for poly in me.polygons:
            s = shade if shade is not None else 1.0
            if s == "facet":
                n = poly.normal
                f = 0.38 + 0.5 * max(0.0, n.dot(Vector((-0.5, -0.65, 0.55)).normalized())) + random.uniform(-0.1, 0.16)
            for li in poly.loop_indices:
                v = me.vertices[me.loops[li].vertex_index].co
                t = (v.z - lo) / max(1e-4, hi - lo)
                if s == "facet":
                    val = f * (0.82 + 0.36 * t)
                else:
                    val = s
                col.data[li].color = (val, val, val, 1.0)
    PARTS.append(ob)
    return ob


def plate(name, pts, depth=0.0, thick=0.12, kind="stone", bevel=0.018, jitter=0.006, shade=None, taper=0.0):
    front = []
    for p in pts:
        d = p[2] if len(p) > 2 else depth
        front.append(P(p[0], p[1], d))
    n = len(front)
    back = [v + Vector((0, thick, 0)) for v in front]
    if taper:
        c = sum(back, Vector()) / n
        back = [c + (v - c) * (1 - taper) for v in back]
    faces = [list(range(n)), list(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append([i, i + n, j + n, j])
    return new_obj(name, front + back, faces, kind, bevel, jitter, shade)


def both(name, pts, **kw):
    plate(name + "_L", pts, **kw)
    plate(name + "_R", mirror_px(pts), **kw)


def offsets(path, widths, closed=False):
    left, right = [], []
    n = len(path)
    for i in range(n):
        p = Vector((path[i][0], path[i][1]))
        dirs = []
        if i > 0 or closed:
            dirs.append((p - Vector((path[i - 1][0], path[i - 1][1]))).normalized())
        if i < n - 1 or closed:
            q = path[(i + 1) % n]
            dirs.append((Vector((q[0], q[1])) - p).normalized())
        normals = [Vector((-t.y, t.x)) for t in dirs]
        m = sum(normals, Vector((0, 0))).normalized()
        k = max(0.5, m.dot(normals[0]))
        w = widths[i] if isinstance(widths, (list, tuple)) else widths
        left.append(p + m * (w * 0.5 / k))
        right.append(p - m * (w * 0.5 / k))
    return left, right


def ribbon(name, path, width, depth=0.0, thick=0.06, kind="gold", bevel=0.008, jitter=0.0, closed=False, gap=0.0, shade=None):
    left, right = offsets(path, width, closed)
    n = len(path)
    segs = n if closed else n - 1
    for i in range(segs):
        j = (i + 1) % n
        di = path[i][2] if len(path[i]) > 2 else depth
        dj = path[j][2] if len(path[j]) > 2 else depth
        a, b, c, d = left[i], left[j], right[j], right[i]
        if gap > 0:
            a, b = a.lerp(b, gap), b.lerp(a, gap)
            d, c = d.lerp(c, gap), c.lerp(d, gap)
        front = [P(a.x, a.y, di), P(b.x, b.y, dj), P(c.x, c.y, dj), P(d.x, d.y, di)]
        back = [v + Vector((0, thick, 0)) for v in front]
        faces = [[0, 1, 2, 3], [7, 6, 5, 4], [0, 4, 5, 1], [1, 5, 6, 2], [2, 6, 7, 3], [3, 7, 4, 0]]
        new_obj(f"{name}_{i}", front + back, faces, kind, bevel if gap > 0 else bevel * 0.6, jitter, shade)


def ribbon_both(name, path, width, **kw):
    ribbon(name + "_L", path, width, **kw)
    m = [((2 * CX - p[0]),) + tuple(p[1:]) for p in path]
    ribbon(name + "_R", m, width, **kw)


def frame_of(t):
    up = Vector((0, 0, 1)) if abs(t.z) < 0.95 else Vector((0, 1, 0))
    a = t.cross(up).normalized()
    b = a.cross(t).normalized()
    return a, b


def tube(name, pts, radii, sides=6, kind="stone", bevel=0.012, jitter=0.004, shade=None, twist=0.0):
    n = len(pts)
    verts, faces = [], []
    prev_a = None
    for i in range(n):
        t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        if prev_a is None:
            a, b = frame_of(t)
        else:
            a = (prev_a - t * prev_a.dot(t)).normalized()
            b = a.cross(t).normalized()
        prev_a = a
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        for s in range(sides):
            ang = 2 * math.pi * (s + 0.5) / sides + twist
            verts.append(pts[i] + (a * math.cos(ang) + b * math.sin(ang)) * r)
    for i in range(n - 1):
        for s in range(sides):
            t = (s + 1) % sides
            faces.append([i * sides + s, i * sides + t, (i + 1) * sides + t, (i + 1) * sides + s])
    faces.append(list(range(sides))[::-1])
    faces.append([(n - 1) * sides + s for s in range(sides)])
    return new_obj(name, verts, faces, kind, bevel, jitter, shade)


def prism(name, outline, z0, z1, kind="stone", top_scale=1.0, bevel=0.022, jitter=0.007, shade=None):
    n = len(outline)
    c = Vector((sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n))
    verts = [Vector((p[0], p[1], z0)) for p in outline]
    for p in outline:
        q = c + (Vector(p) - c) * top_scale
        verts.append(Vector((q.x, q.y, z1)))
    faces = [list(range(n))[::-1], list(range(n, 2 * n))]
    for i in range(n):
        j = (i + 1) % n
        faces.append([i, j, j + n, i + n])
    return new_obj(name, verts, faces, kind, bevel, jitter, shade)


def ngon(rx, ry, n, cx=0.0, cy=0.0, rot=0.0, wob=0.0):
    out = []
    for i in range(n):
        a = rot + 2 * math.pi * i / n
        k = 1.0 + random.uniform(-wob, wob)
        out.append((cx + rx * k * math.cos(a), cy + ry * k * math.sin(a)))
    return out


def block(name, center, size, yaw=0.0, kind="stone", top_scale=0.92, bevel=0.02, jitter=0.006):
    cx, cy, cz = center
    sx, sy, sz = size
    ca, sa = math.cos(yaw), math.sin(yaw)
    pts = []
    for (u, v) in [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)]:
        x, y = u * sx, v * sy
        pts.append((cx + x * ca - y * sa, cy + x * sa + y * ca))
    return prism(name, pts, cz - sz / 2, cz + sz / 2, kind, top_scale, bevel, jitter)


def crystal(name, base, tip, radius, sides=6, mid=0.62, low=0.0, rot=0.3):
    base, tip = Vector(base), Vector(tip)
    axis = tip - base
    a, b = frame_of(axis.normalized())
    verts = []
    rings = [(low, 0.74), (mid, 1.0)] if low > 0 else [(0.0, 0.7), (mid, 1.0)]
    for t, k in rings:
        for s in range(sides):
            ang = rot + 2 * math.pi * s / sides
            r = radius * k * random.uniform(0.86, 1.1)
            verts.append(base + axis * t + (a * math.cos(ang) + b * math.sin(ang)) * r)
    verts.append(tip)
    faces = []
    for s in range(sides):
        t = (s + 1) % sides
        faces.append([s, t, sides + t, sides + s])
        faces.append([sides + s, sides + t, 2 * sides])
    if low > 0:
        verts.append(base)
        bi = len(verts) - 1
        for s in range(sides):
            faces.append([(s + 1) % sides, s, bi])
    else:
        faces.append(list(range(sides))[::-1])
    return new_obj(name, verts, faces, "glow", 0.0, 0.0, "facet")


# ---------------- base ----------------
def base_ring():
    outer = [(-1.58, -0.38), (-1.22, -0.98), (-0.62, -1.18), (0.62, -1.18), (1.22, -0.98), (1.58, -0.38),
             (1.50, 0.42), (1.05, 0.98), (0.40, 1.16), (-0.40, 1.16), (-1.05, 0.98), (-1.50, 0.42)]
    prism("base_slab", [(x * 0.95, y * 0.95) for x, y in outer], 0.0, 0.17, "dark", 0.97)
    for i in range(len(outer)):
        a, b = Vector(outer[i]), Vector(outer[(i + 1) % len(outer)])
        if i == 2:
            continue
        count = 2 if (b - a).length > 0.75 else 1
        for k in range(count):
            p0 = a.lerp(b, k / count + 0.012)
            p1 = a.lerp(b, (k + 1) / count - 0.012)
            q = [p0, p1, p1 * 0.76, p0 * 0.76]
            h = random.uniform(0.24, 0.34)
            prism(f"rim_{i}_{k}", [(v.x, v.y) for v in q], 0.0, h, "stone", 0.94, 0.03, 0.012)
    prism("tier2", ngon(1.16, 0.88, 12, rot=math.pi / 12), 0.15, 0.40, "stone", 0.95)
    prism("under_basin", ngon(0.72, 0.62, 10, rot=math.pi / 10), 0.38, 0.74, "dark", 0.96)
    for i in range(10):
        a = -math.pi / 2 + 2 * math.pi * (i + 0.5) / 10
        block(f"under_rib_{i}", (0.74 * math.cos(a), 0.63 * math.sin(a), 0.55), (0.1, 0.16, 0.40), a + math.pi / 2, "stone", 0.8)
    prism("under_lip", ngon(0.86, 0.74, 12, rot=math.pi / 12), 0.66, 0.74, "stone", 1.04)
    prism("basin", ngon(0.93, 0.80, 14, rot=math.pi / 14), 0.76, 0.90, "stone", 1.03)
    prism("basin_gold", ngon(0.90, 0.775, 14, rot=math.pi / 14), 0.745, 0.775, "gold", 1.0, 0.006, 0.0)
    prism("basin_glow", ngon(0.77, 0.66, 14, rot=math.pi / 14), 0.895, 0.915, "water", 1.0, 0.0, 0.0, 0.75)
    prism("inner_step1", ngon(0.66, 0.54, 10, rot=math.pi / 10), 0.90, 0.99, "stone", 0.95)
    prism("inner_step2", ngon(0.55, 0.45, 10, rot=math.pi / 10), 0.98, 1.07, "dark", 0.92)


def stairs():
    n = 5
    for i in range(n):
        y0 = -1.42 + i * 0.10
        h = 0.085 * (i + 1)
        w = 0.47 - i * 0.022
        prism(f"step_{i}", [(-w, y0), (w, y0), (w, -0.80), (-w, -0.80)], max(0, h - 0.10), h, "stone", 0.99, 0.016, 0.004)
    both("stair_rail", [(300, 1203, -1.36), (348, 1232, -1.52), (412, 1224, -1.50), (484, 1078, -1.10), (508, 1046, -1.00),
                        (470, 1036, -0.98), (438, 1072, -1.04), (342, 1162, -1.22)], thick=0.30, kind="stone", bevel=0.035, jitter=0.01)
    ribbon_both("stair_rail_ridge", [(366, 1222, -1.55), (404, 1196, -1.51), (482, 1058, -1.10)], [10, 18, 12], thick=0.05, kind="stone", bevel=0.012)


def emblem():
    d = -1.04
    c = (583, 990)

    def disc(name, r, depth, thick, kind, sides=16, shade=None, bevel=0.012):
        pts = [(c[0] + r * math.cos(2 * math.pi * i / sides), c[1] + r * math.sin(2 * math.pi * i / sides)) for i in range(sides)]
        plate(name, pts, depth=depth, thick=thick, kind=kind, bevel=bevel, jitter=0.0, shade=shade)

    disc("emb_back", 66, d + 0.03, 0.14, "stone")
    disc("emb_gold", 59, d, 0.09, "gold")
    disc("emb_face", 45, d - 0.012, 0.05, "inlay")

    def leaf(name, bx, by, ang, ln, wd):
        a = math.radians(ang)
        ux, uy = math.sin(a), -math.cos(a)
        vx, vy = -uy, ux
        pts = []
        for t, w in [(0, 0), (0.25, 0.8), (0.55, 1.0), (0.8, 0.62), (1, 0), (0.8, -0.62), (0.55, -1.0), (0.25, -0.8)]:
            pts.append((bx + ux * ln * t + vx * wd * w, by + uy * ln * t + vy * wd * w))
        plate(name, pts, depth=d - 0.035, thick=0.025, kind="glow", bevel=0.0, jitter=0.0, shade=1.0)

    leaf("leaf_c", 583, 1006, 0, 50, 11)
    leaf("leaf_l", 579, 1010, -48, 36, 9)
    leaf("leaf_r", 587, 1010, 48, 36, 9)
    leaf("leaf_bl", 579, 1019, -88, 26, 7)
    leaf("leaf_br", 587, 1019, 88, 26, 7)
    plate("leaf_stem", [(580, 1002), (586, 1002), (586, 1028), (580, 1028)], depth=d - 0.035, thick=0.025, kind="glow", bevel=0.0, jitter=0.0, shade=1.0)

    def sym(name, pts, dd, thick):
        plate(name + "_L", [(x - 17, y) for x, y in pts], depth=dd, thick=thick, kind="gold", bevel=0.01, jitter=0.0)
        plate(name + "_R", [(2 * c[0] - x + 17, y) for x, y in pts][::-1], depth=dd, thick=thick, kind="gold", bevel=0.01, jitter=0.0)

    sym("wing_up", [(470, 995), (518, 996), (548, 1028), (590, 1050), (590, 1068), (535, 1048), (505, 1018), (488, 1016)], d - 0.02, 0.1)
    sym("wing_dn", [(522, 1042), (548, 1050), (580, 1072), (580, 1112), (556, 1096), (550, 1072)], d - 0.01, 0.1)
    plate("emb_line_bg", [(560, 1050), (606, 1050), (600, 1120), (566, 1120)], depth=d + 0.02, thick=0.1, kind="gold", bevel=0.01, jitter=0.0)
    plate("emb_line", [(579, 1052), (587, 1052), (586, 1112), (580, 1112)], depth=d - 0.005, thick=0.04, kind="glow", bevel=0.0, jitter=0.0, shade=0.9)
    plate("emb_top", [(566, 933), (583, 920), (600, 933), (592, 944), (574, 944)], depth=d - 0.02, thick=0.1, kind="gold", bevel=0.008, jitter=0.0)


def posts_and_pools():
    for s in (-1, 1):
        block(f"post_{s}", (s * 0.97, -0.40, 0.62), (0.27, 0.30, 0.52), s * 0.35, "stone", 0.88, 0.03, 0.01)
        block(f"post_cap_{s}", (s * 0.97, -0.40, 0.90), (0.31, 0.34, 0.10), s * 0.35, "stone", 0.86)
        block(f"post_gold_{s}", (s * 0.97, -0.40, 0.835), (0.30, 0.33, 0.045), s * 0.35, "gold", 1.0, 0.008, 0.0)
        block(f"crys_bed_{s}", (s * 0.93, -0.06, 0.74), (0.46, 0.48, 0.34), s * 0.2, "stone", 0.82, 0.04, 0.015)
        block(f"side_rock_{s}", (s * 1.20, 0.10, 0.44), (0.34, 0.50, 0.42), -s * 0.15, "stone", 0.7, 0.04, 0.018)
        block(f"back_rock_{s}", (s * 0.95, 0.55, 0.48), (0.46, 0.40, 0.56), s * 0.5, "stone", 0.7, 0.045, 0.02)
        block(f"front_post_{s}", (s * 0.99, -1.13, 0.19), (0.13, 0.15, 0.42), s * 0.6, "gold", 0.8, 0.014, 0.0)
        block(f"front_post_cap_{s}", (s * 0.99, -1.13, 0.42), (0.31, 0.22, 0.075), s * 0.6, "gold", 0.82, 0.014, 0.0)
        pool = ngon(0.25, 0.21, 9, s * 0.86, -0.86, 0.2, 0.08)
        prism(f"pool_stone_{s}", [((x - s * 0.86) * 1.2 + s * 0.86, (y + 0.86) * 1.2 - 0.86) for x, y in pool], 0.24, 0.45, "stone", 0.9)
        prism(f"pool_{s}", pool, 0.44, 0.48, "water", 0.94, 0.006, 0.0, 0.95)
        for k in range(9):
            a = 2 * math.pi * k / 9 + random.uniform(-0.2, 0.2)
            c = Vector((s * 0.86 + 0.2 * math.cos(a), -0.86 + 0.17 * math.sin(a), 0.47))
            crystal(f"foam_{s}_{k}", c, c + Vector((0, 0, random.uniform(0.03, 0.075))), random.uniform(0.022, 0.042), 5)
            PARTS[-1]["kind"] = "water"

    def side_crystals(s):
        bx = s * 0.93
        crystal(f"cr_a_{s}", (X(CX + s * 262), -0.14, 0.82), (X(CX + s * 292), -0.20, Z(745, -0.2)), 0.135, 6, 0.66)
        crystal(f"cr_b_{s}", (X(CX + s * 300), -0.20, 0.80), (X(CX + s * 345), -0.28, Z(800, -0.28)), 0.10, 5, 0.6)
        crystal(f"cr_c_{s}", (X(CX + s * 232), -0.26, 0.80), (X(CX + s * 218), -0.34, Z(822, -0.34)), 0.07, 5, 0.6)

    side_crystals(-1)
    side_crystals(1)


def waterfalls():
    for s in (-1, 1):
        path = [(152, 842, -0.60, 30), (178, 850, -0.70, 38), (210, 868, -0.80, 44), (232, 896, -0.88, 48),
                (240, 935, -0.92, 50), (243, 985, -0.93, 52), (245, 1030, -0.93, 58), (247, 1064, -0.93, 66)]
        verts, faces = [], []
        cross = 6
        for i, (ox, py, d, w) in enumerate(path):
            for k in range(cross + 1):
                u = k / cross - 0.5
                px = CX + s * ox + u * w
                bulge = math.cos(u * math.pi) * 0.035 + 0.012 * math.sin(k * 2.7 + i * 1.3)
                verts.append(P(px, py + abs(u) * 4, d - bulge))
        for i in range(len(path) - 1):
            for k in range(cross):
                a = i * (cross + 1) + k
                faces.append([a, a + 1, a + cross + 2, a + cross + 1])
        ob = new_obj(f"fall_{s}", verts, faces, "water", 0.0, 0.0, 0.8)
        col = ob.data.color_attributes["Col"]
        for poly in ob.data.polygons:
            band = 1.05 if (poly.index % cross) in (1, 4) else random.uniform(0.68, 0.9)
            for li in poly.loop_indices:
                col.data[li].color = (band, band, band, 1)
        block(f"spout_lip_{s}", (s * 0.52, -0.57, Z(852, -0.58) - 0.02), (0.20, 0.14, 0.055), s * 0.4, "stone", 1.0, 0.014, 0.0)


# ---------------- statue ----------------
def robe():
    def ring(z, rx, ry, cy):
        return [(rx * math.cos(a), cy + ry * math.sin(a), z) for a in [-math.pi / 2 + 2 * math.pi * i / 10 for i in range(10)]]

    def loft(name, rings, kind, jit=0.008):
        verts = [Vector(v) for r in rings for v in r]
        n = len(rings[0])
        faces = [list(range(n))[::-1]]
        for i in range(len(rings) - 1):
            for k in range(n):
                j = (k + 1) % n
                faces.append([i * n + k, i * n + j, (i + 1) * n + j, (i + 1) * n + k])
        faces.append([(len(rings) - 1) * n + k for k in range(n)])
        new_obj(name, verts, faces, kind, 0.025, jit)

    loft("skirt", [ring(0.95, 0.54, 0.43, 0.02), ring(1.22, 0.45, 0.37, 0.03), ring(1.55, 0.34, 0.29, 0.05), ring(1.82, 0.23, 0.22, 0.07)], "stone")
    loft("torso", [ring(1.74, 0.24, 0.23, 0.08), ring(2.05, 0.34, 0.24, 0.12), ring(2.45, 0.43, 0.25, 0.14), ring(2.68, 0.26, 0.20, 0.13)], "inner")

    both("skirt_arch", [(566, 686, -0.44), (528, 706, -0.46), (492, 760, -0.49), (478, 830, -0.54), (488, 862, -0.56),
                        (505, 800, -0.54), (530, 748, -0.52), (566, 728, -0.50)], thick=0.12, kind="stone")
    both("skirt_side", [(505, 668, -0.28), (478, 700, -0.34), (440, 800, -0.40), (428, 888, -0.46), (470, 892, -0.50),
                        (474, 800, -0.44), (498, 725, -0.38), (530, 690, -0.34)], thick=0.2, kind="stone")

    both("skirt_fill", [(566, 674, -0.47), (526, 692, -0.45), (488, 752, -0.46), (462, 884, -0.50), (520, 896, -0.52), (566, 870, -0.50)], thick=0.20, kind="stone", bevel=0.03, jitter=0.01)
    both("skirt_panel", [(568, 668, -0.50), (534, 682, -0.50), (504, 726, -0.50), (490, 800, -0.52), (500, 872, -0.55), (532, 846, -0.55), (568, 812, -0.55)], thick=0.16, kind="stone", bevel=0.04, jitter=0.008)
    both("skirt_hole", [(552, 728, -0.525), (530, 744, -0.525), (516, 778, -0.53), (520, 804, -0.535), (538, 802, -0.535), (555, 772, -0.53)], thick=0.04, kind="void", bevel=0.01, jitter=0.0)
    plate("skirt_spine", [(558, 670), (608, 670), (604, 760), (602, 910), (564, 910), (562, 760)], depth=-0.56, thick=0.2, kind="stone")
    plate("skirt_line", [(579, 686), (587, 686), (586, 925), (580, 925)], depth=-0.585, thick=0.05, kind="glow", bevel=0.0, jitter=0.0, shade=1.0)
    ribbon_both("spine_gold", [(562, 690, -0.59), (560, 810, -0.60)], 8, thick=0.05)

    ribbon("low_arch_gold", [(494, 912, -0.66), (524, 868, -0.65), (553, 826, -0.62), (583, 812, -0.62), (613, 826, -0.62), (642, 868, -0.65), (672, 912, -0.66)], 17, thick=0.12)
    ribbon_both("low_arch_stone", [(473, 910, -0.62), (505, 858, -0.60), (540, 808, -0.57), (578, 790, -0.57)], 22, thick=0.14, kind="stone", bevel=0.012)
    ribbon_both("low_glow_v", [(512, 868, -0.60), (512, 835, -0.60), (545, 800, -0.585), (572, 788, -0.585)], 8, thick=0.05, kind="glow", bevel=0.0, shade=0.95)
    ribbon_both("low_glow_i", [(522, 902, -0.63), (556, 855, -0.60), (578, 843, -0.59)], 6, thick=0.04, kind="glow", bevel=0.0, shade=0.8)

    both("hip_block", [(408, 900, -0.56), (414, 800, -0.58), (432, 778, -0.58), (478, 780, -0.58), (516, 808, -0.58), (512, 900, -0.60)], thick=0.30, kind="stone", bevel=0.035, jitter=0.01)
    both("hip_hole", [(432, 900, -0.585), (434, 818, -0.60), (448, 804, -0.60), (476, 806, -0.60), (492, 824, -0.60), (488, 900, -0.62)], thick=0.05, kind="void", bevel=0.008, jitter=0.0)
    ribbon_both("hip_gold", [(420, 884, -0.62), (423, 802, -0.63), (438, 788, -0.63), (478, 790, -0.63), (506, 812, -0.63), (503, 880, -0.64)], 13, thick=0.06)

    ribbon("belt", [(488, 622, -0.38), (532, 638, -0.46), (583, 668, -0.52), (634, 638, -0.46), (678, 622, -0.38)], 25, thick=0.12)
    ribbon("belt_under", [(498, 645, -0.35), (535, 660, -0.43), (583, 692, -0.485), (631, 660, -0.43), (668, 645, -0.35)], 15, thick=0.1, kind="stone", bevel=0.01)
    plate("belt_gem_gold", [(583, 606), (614, 638), (583, 668), (552, 638)], depth=-0.55, thick=0.09, kind="gold", jitter=0.0)
    ribbon_both("waist_gold", [(520, 682, -0.47), (550, 672, -0.54), (556, 718, -0.54)], 9, thick=0.05)
    ribbon_both("v_chest_glow", [(498, 560, -0.22), (540, 615, -0.34), (583, 640, -0.40)], 10, thick=0.06, kind="glow", bevel=0.0, shade=0.7)
    ribbon_both("v_chest_gold", [(482, 560, -0.24), (524, 628, -0.36), (556, 645, -0.43)], 8, thick=0.06)


def mantle():
    both("shoulder_a", [(550, 292, -0.20), (520, 318, -0.28), (456, 330, -0.26), (424, 368, -0.18), (446, 398, -0.26), (505, 378, -0.36), (552, 345, -0.32)], thick=0.34, kind="stone", bevel=0.035, jitter=0.012)
    ribbon_both("shoulder_a_gold", [(425, 366, -0.24), (456, 334, -0.32), (518, 322, -0.34), (552, 296, -0.27)], 12, thick=0.07)
    both("shoulder_b", [(452, 392, -0.16), (428, 420, -0.13), (404, 490, -0.08), (440, 505, -0.16), (500, 440, -0.26), (508, 388, -0.28)], thick=0.30, kind="stone", bevel=0.03, jitter=0.012)
    ribbon_both("shoulder_b_gold", [(500, 392, -0.30), (452, 405, -0.21), (424, 432, -0.17), (408, 482, -0.12)], 7, thick=0.05)
    both("cape_outer", [(436, 440, 0.02), (412, 540, -0.02), (428, 640, -0.04), (404, 730, -0.06), (392, 800, -0.08), (420, 830, -0.12), (452, 720, -0.12), (468, 620, -0.10), (480, 480, -0.04)], thick=0.28, kind="stone", bevel=0.03, jitter=0.012)
    ribbon_both("cape_outer_gold", [(470, 490, -0.09), (462, 615, -0.15), (448, 715, -0.17), (420, 815, -0.17)], 10, thick=0.06)
    plate("cape_fill", [(540, 340, 0.24), (660, 340, 0.24), (730, 480, 0.20), (770, 640, 0.18), (800, 800, 0.12), (760, 880, 0.08), (440, 880, 0.08), (400, 800, 0.12), (430, 640, 0.18), (470, 480, 0.20)], thick=0.08, kind="dark", bevel=0.02)
    both("cape_back", [(470, 360, 0.20), (400, 520, 0.22), (385, 700, 0.20), (330, 830, 0.05), (350, 880, -0.02), (440, 850, 0.05), (470, 600, 0.22), (520, 420, 0.26)], thick=0.22, kind="dark", bevel=0.025)
    ribbon_both("cape_back_edge", [(468, 366, 0.17), (400, 520, 0.19), (385, 700, 0.17), (336, 826, 0.03)], 16, thick=0.08, kind="stone", bevel=0.012)
    ribbon_both("inner_glow", [(512, 392, -0.12), (486, 470, -0.08), (482, 560, -0.12)], 9, thick=0.06, kind="glow", bevel=0.0, shade=0.55)
    ribbon_both("neck_glow", [(536, 300, -0.19), (500, 332, -0.15), (462, 338, -0.09)], 10, thick=0.05, kind="glow", bevel=0.0, shade=0.8)
    ribbon_both("collar", [(545, 330, -0.31), (548, 400, -0.30), (527, 470, -0.26)], [26, 20, 8], thick=0.08, kind="stone", bevel=0.012)


def hood():
    def V(px, py, d):
        return P(px, py, d)

    A = V(600, 158, -0.30)
    L1 = V(548, 215, -0.42)
    L2 = V(531, 322, -0.37)
    R1 = V(652, 215, -0.42)
    R2 = V(669, 322, -0.37)
    OL1 = V(524, 222, -0.24)
    OL2 = V(494, 318, -0.16)
    OR1 = V(676, 222, -0.24)
    OR2 = V(706, 318, -0.16)
    T = V(600, 150, -0.02)
    BL = V(512, 262, 0.18)
    BR = V(688, 262, 0.18)
    BB = V(600, 330, 0.30)
    TB = V(600, 190, 0.25)
    I0 = V(600, 205, -0.14)
    IL = V(556, 318, -0.14)
    IR = V(644, 318, -0.14)
    verts = [A, L1, L2, R1, R2, OL1, OL2, OR1, OR2, T, BL, BR, BB, TB, I0, IL, IR]
    names = "A L1 L2 R1 R2 OL1 OL2 OR1 OR2 T BL BR BB TB I0 IL IR".split()
    i = {n: k for k, n in enumerate(names)}

    def f(s):
        return [i[n] for n in s.split()]

    stone = [f("A L1 OL1"), f("L1 L2 OL2 OL1"), f("A OL1 T"), f("T OL1 BL"), f("OL1 OL2 BL"),
             f("A OR1 R1"), f("R1 OR1 OR2 R2"), f("A T OR1"), f("T BR OR1"), f("OR1 BR OR2"),
             f("T BL TB"), f("T TB BR"), f("TB BL BB"), f("TB BB BR"), f("BL OL2 BB"), f("BR BB OR2"),
             f("OL2 L2 IL BB"), f("OR2 BB IR R2"), f("IL IR BB")]
    new_obj("hood", verts, stone, "stone", 0.016, 0.006)
    inner = [f("A I0 IL L1"), f("L1 IL L2"), f("A R1 IR I0"), f("R1 R2 IR"), f("I0 IR IL")]
    new_obj("hood_inner", verts, inner, "void", 0.0, 0.0)
    ribbon_both("hood_lip", [(601, 166, -0.35), (547, 214, -0.47), (529, 320, -0.42)], [22, 34, 28], thick=0.10, kind="stone", bevel=0.016)
    ribbon_both("hood_gold", [(598, 154, -0.34), (536, 214, -0.43), (508, 300, -0.31)], 8, thick=0.06)
    ribbon_both("hood_glow", [(565, 226, -0.28), (548, 305, -0.28)], 5, thick=0.04, kind="glow", bevel=0.0, shade=0.55)
    plate("hood_pendant", [(566, 208), (582, 214), (600, 206), (616, 214), (606, 236), (592, 240), (583, 258), (574, 240), (562, 232)], depth=-0.50, thick=0.08, kind="gold", jitter=0.0)
    ribbon("hood_pendant_up", [(583, 215, -0.50), (590, 180, -0.45), (606, 160, -0.38)], [14, 10, 6], thick=0.06)


def hands():
    both("sleeve", [(428, 430, -0.20), (392, 468, -0.34), (380, 540, -0.42), (428, 580, -0.46), (462, 520, -0.44), (478, 452, -0.28)], thick=0.30, kind="stone", bevel=0.035, jitter=0.012)

    for s in (-1, 1):
        def Q(ox, py, d):
            return P(CX - s * -1 * ox if False else CX + s * ox, py, d)

        def q(px, py, d):
            return P(px if s < 0 else 2 * CX - px, py, d)

        tube(f"arm_{s}", [q(430, 500, -0.25), q(432, 535, -0.50), q(458, 548, -0.68)], [0.17, 0.145, 0.11], 7)

        def band(name, px, py, d, r, th, kind):
            c = q(px, py, d)
            axis = (q(px + 40, py + 12, d - 0.22) - c).normalized()
            a, b = frame_of(axis)
            pts = [c + (a * math.cos(t) + b * math.sin(t)) * r for t in [2 * math.pi * k / 14 for k in range(15)]]
            tube(name, pts, th, 6, kind, 0.006, 0.0, 0.8 if kind == "glow" else None)

        band(f"bracer_a_{s}", 418, 530, -0.50, 0.178, 0.040, "gold")
        band(f"bracer_g_{s}", 433, 536, -0.56, 0.158, 0.020, "glow")
        band(f"bracer_b_{s}", 448, 541, -0.62, 0.150, 0.036, "gold")

        tube(f"palm_{s}", [q(448, 548, -0.68), q(468, 530, -0.80), q(488, 505, -0.86)], [0.11, 0.145, 0.10], 7, "hand", 0.02, 0.0)

        def finger(name, pts, radii):
            v = [q(*p) for p in pts]
            for k in range(len(v) - 1):
                a, b = v[k], v[k + 1]
                e = (b - a) * 0.05
                r0, r1 = radii[k], radii[k + 1]
                tube(f"{name}_{k}_{s}", [a - e, a.lerp(b, 0.25), a.lerp(b, 0.82), b + e], [r0 * 0.86, r0 * 1.06, r1 * 1.02, r1 * 0.80], 6, "hand", 0.012, 0.0)

        finger("f_index", [(478, 498, -0.88), (468, 452, -0.92), (492, 425, -0.93), (544, 422, -0.90)], [0.072, 0.064, 0.054, 0.034])
        finger("f_middle", [(492, 510, -0.88), (500, 476, -0.96), (524, 462, -0.96), (560, 464, -0.90)], [0.062, 0.054, 0.045, 0.028])
        finger("f_thumb", [(472, 538, -0.90), (500, 512, -0.99), (535, 505, -0.99), (576, 514, -0.93)], [0.082, 0.068, 0.056, 0.034])
        finger("f_low", [(466, 562, -0.80), (498, 568, -0.86), (542, 556, -0.84)], [0.064, 0.052, 0.030])


def main_crystal():
    d = -0.58
    base = P(590, 622, d)
    tip = P(590, 300, d)
    crystal("heart", base, tip, 0.245, 6, 0.70, 0.30, rot=math.pi / 6 + 0.12)
    ob = PARTS[-1]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=5, use_grid_fill=True)
    bm.to_mesh(ob.data)
    bm.free()
    col = ob.data.color_attributes["Col"]
    c = P(588, 468, d)
    for poly in ob.data.polygons:
        n = poly.normal
        face = 0.58 - 0.46 * n.x + 0.22 * n.z
        for li in poly.loop_indices:
            v = ob.data.vertices[ob.data.loops[li].vertex_index].co
            r = math.hypot(v.x - c.x, (v.z - c.z) * 0.75)
            k = max(0.0, 1.0 - r / 0.30)
            val = max(0.18, min(1.0, face)) * (0.86 + 0.2 * max(0.0, (v.z - c.z))) + 0.95 * k ** 2.2
            col.data[li].color = (val, val, val, 1)


def halo():
    cx, cy = 603, 228
    d = 0.30

    def arc(r, a0, a1, n):
        return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy - r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]

    ribbon("halo_outer", arc(165, 9, 369, 10)[:-1], 29, depth=d, thick=0.16, kind="stone", bevel=0.02, jitter=0.006, closed=True, gap=0.006)
    ribbon("halo_glow", arc(143, 0, 360, 36)[:-1], 14, depth=d + 0.045, thick=0.07, kind="glow", bevel=0.0, closed=True, shade=0.95)
    ribbon("halo_inner", arc(124, 27, 387, 10)[:-1], 26, depth=d - 0.01, thick=0.15, kind="stone", bevel=0.018, jitter=0.005, closed=True, gap=0.005)
    ribbon("halo_back", arc(143, 0, 360, 24)[:-1], 34, depth=d + 0.11, thick=0.07, kind="dark", bevel=0.01, closed=True)

    plate("halo_top_gold", [(610, 20), (652, 74), (630, 108), (619, 132), (606, 140), (592, 132), (582, 108), (568, 74)], depth=d - 0.09, thick=0.16, kind="gold", bevel=0.016, jitter=0.0)
    plate("halo_gem_frame", [(609, 44), (636, 76), (609, 108), (582, 76)], depth=d - 0.115, thick=0.05, kind="inlay", bevel=0.004, jitter=0.0)
    gem = [P(609, 50, d - 0.125), P(630, 76, d - 0.125), P(609, 102, d - 0.125), P(588, 76, d - 0.125), P(609, 76, d - 0.20)]
    new_obj("halo_gem", gem, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [3, 2, 1, 0]], "glow", 0, 0, "facet")

    for s in (-1, 1):
        def m(pts):
            r = [(cx + s * (x), y) for x, y in pts]
            return r if s < 0 else r[::-1]

        plate(f"halo_side_{s}", m([(210, 228), (170, 188), (150, 200), (112, 205), (130, 228), (120, 252), (150, 252), (168, 275)]), depth=d - 0.09, thick=0.16, kind="gold", bevel=0.016, jitter=0.0)
        plate(f"halo_side_in_{s}", m([(188, 226), (166, 213), (150, 228), (166, 244)]), depth=d - 0.12, thick=0.05, kind="stone" if False else "inlay", bevel=0.006, jitter=0.0)
        plate(f"halo_side_pt_{s}", m([(182, 227), (164, 220), (156, 229), (165, 237)]), depth=d - 0.135, thick=0.03, kind="gold", bevel=0.004, jitter=0.0)


def frames():
    def lr(path):
        return path

    outer = [(468, 452, 0.14), (402, 424, 0.12), (328, 450, 0.08), (300, 520, 0.06), (318, 570, 0.06), (360, 625, 0.08),
             (336, 660, 0.08), (348, 718, 0.06), (400, 760, 0.04), (428, 770, 0.04)]
    w = [30, 40, 44, 46, 38, 34, 36, 44, 38, 24]
    ribbon_both("frame", outer, w, thick=0.20, kind="stone", bevel=0.022, jitter=0.01, gap=0.008)
    glow = [(404, 442, 0.065), (342, 466, 0.035), (320, 522, 0.015), (337, 565, 0.015), (378, 622, 0.035), (356, 662, 0.035), (366, 710, 0.015), (404, 744, 0.0)]
    ribbon_both("frame_glow", glow, [5, 12, 14, 12, 10, 12, 14, 6], thick=0.06, kind="glow", bevel=0.0, shade=0.9)

    strut = [(384, 640, 0.16), (366, 720, 0.12), (352, 790, 0.06), (368, 860, 0.0)]
    ribbon_both("strut", strut, [18, 34, 40, 36], thick=0.18, kind="stone", bevel=0.02, jitter=0.01)
    ribbon_both("strut_glow", [(372, 676, 0.07), (356, 735, 0.04), (352, 780, 0.0)], [4, 10, 5], thick=0.06, kind="glow", bevel=0.0, shade=0.85)

    both("shard", [(390, 308, 0.22), (420, 292, 0.20), (446, 318, 0.20), (448, 420, 0.18), (418, 452, 0.18), (396, 420, 0.20)], thick=0.24, kind="stone", bevel=0.045, jitter=0.016)
    both("shard_base", [(398, 420, 0.14), (442, 430, 0.12), (462, 490, 0.12), (420, 500, 0.14)], thick=0.24, kind="stone", bevel=0.03, jitter=0.012)
    ribbon_both("shard_glow", [(447, 345, 0.165), (448, 415, 0.15), (432, 440, 0.14)], 8, thick=0.07, kind="glow", bevel=0.0, shade=0.8)


def back_side():
    plate("back_spine", [(540, 330), (660, 330), (690, 520), (660, 760), (700, 900), (500, 900), (540, 760), (510, 520)], depth=0.30, thick=0.20, kind="stone", bevel=0.045, jitter=0.014)
    plate("back_panel", [(565, 380), (635, 380), (655, 530), (635, 740), (665, 890), (535, 890), (565, 740), (545, 530)], depth=0.48, thick=0.07, kind="dark", bevel=0.02)
    plate("back_line", [(595, 400), (605, 400), (605, 880), (595, 880)], depth=0.54, thick=0.035, kind="glow", bevel=0.0, jitter=0.0, shade=0.85)
    ribbon_both("back_gold", [(566, 384, 0.53), (546, 530, 0.53), (566, 740, 0.53), (537, 886, 0.53)], 10, thick=0.05)
    ribbon_both("back_chev", [(600, 560, 0.545), (555, 515, 0.545), (545, 470, 0.545)], 6, thick=0.035, kind="glow", bevel=0.0, shade=0.7)
    gem = [P(600, 470, 0.56), P(634, 515, 0.56), P(600, 560, 0.56), P(566, 515, 0.56), P(600, 515, 0.66)]
    new_obj("back_gem", gem, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [3, 2, 1, 0]], "glow", 0, 0, "facet")
    ribbon("back_gem_ring", [(600, 452, 0.54), (652, 515, 0.54), (600, 578, 0.54), (548, 515, 0.54)], 13, thick=0.08, closed=True)
    block("back_foot", (0.0, 0.78, 0.55), (0.62, 0.40, 0.62), 0.0, "stone", 0.72, 0.05, 0.018)
    block("back_foot_gold", (0.0, 0.80, 0.79), (0.52, 0.40, 0.05), 0.0, "gold", 0.96, 0.01, 0.0)


base_ring()
stairs()
emblem()
posts_and_pools()
waterfalls()
robe()
mantle()
hood()
hands()
main_crystal()
halo()
frames()
back_side()


# ---------------- materials ----------------
def lin(r, g, b):
    def c(v):
        v /= 255.0
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (c(r), c(g), c(b), 1.0)


class G:
    def __init__(self, mat):
        mat.use_nodes = True
        self.t = mat.node_tree
        self.t.nodes.clear()

    def n(self, kind, **kw):
        node = self.t.nodes.new(kind)
        for k, v in kw.items():
            setattr(node, k, v)
        return node

    def link(self, a, b):
        self.t.links.new(a, b)

    def math(self, op, a, b=None, clamp=False):
        m = self.n('ShaderNodeMath', operation=op, use_clamp=clamp)
        for idx, v in enumerate((a, b)):
            if v is None:
                continue
            if isinstance(v, (int, float)):
                m.inputs[idx].default_value = v
            else:
                self.link(v, m.inputs[idx])
        return m.outputs[0]

    def ramp(self, v, a, b):
        m = self.n('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP')
        self.link(v, m.inputs['Value'])
        m.inputs['From Min'].default_value = a
        m.inputs['From Max'].default_value = b
        return m.outputs['Result']

    def mix(self, fac, a, b, blend='MIX'):
        m = self.n('ShaderNodeMix', data_type='RGBA', blend_type=blend)
        for sock, v in ((m.inputs[0], fac), (m.inputs[6], a), (m.inputs[7], b)):
            if isinstance(v, (int, float, tuple)):
                sock.default_value = v
            else:
                self.link(v, sock)
        return m.outputs[2]

    def noise(self, vec, scale, detail=2.0):
        t = self.n('ShaderNodeTexNoise')
        t.inputs['Scale'].default_value = scale
        t.inputs['Detail'].default_value = detail
        self.link(vec, t.inputs['Vector'])
        return t.outputs['Fac']


def paint_material(name, base, alt, edge, moss=0.0, cracks=0.0, rough=0.85, metal=0.0, spill=0.0):
    mat = bpy.data.materials.new(name)
    g = G(mat)
    geo = g.n('ShaderNodeNewGeometry')
    pos = geo.outputs['Position']
    sep = g.n('ShaderNodeSeparateXYZ')
    g.link(pos, sep.inputs[0])
    nsep = g.n('ShaderNodeSeparateXYZ')
    g.link(geo.outputs['True Normal'], nsep.inputs[0])

    col = g.mix(g.ramp(g.noise(pos, 2.6, 1.0), 0.40, 0.62), base, alt)
    vor = g.n('ShaderNodeTexVoronoi', feature='F1')
    vor.inputs['Scale'].default_value = 7.0
    g.link(pos, vor.inputs['Vector'])
    vsep = g.n('ShaderNodeSeparateXYZ')
    g.link(vor.outputs['Color'], vsep.inputs[0])
    patch = g.math('ADD', 0.86, g.math('MULTIPLY', vsep.outputs['X'], 0.28))
    comb = g.n('ShaderNodeCombineColor')
    for k in range(3):
        g.link(patch, comb.inputs[k])
    col = g.mix(1.0, col, comb.outputs[0], 'MULTIPLY')

    height = g.ramp(sep.outputs['Z'], 0.0, 3.2)
    shade = g.math('ADD', 0.80, g.math('MULTIPLY', height, 0.28))
    comb2 = g.n('ShaderNodeCombineColor')
    for k in range(3):
        g.link(shade, comb2.inputs[k])
    col = g.mix(1.0, col, comb2.outputs[0], 'MULTIPLY')

    ao = g.n('ShaderNodeAmbientOcclusion', samples=32)
    ao.inputs['Distance'].default_value = 0.22
    cavity = g.ramp(ao.outputs['AO'], 0.35, 0.95)

    if moss > 0:
        mn = g.noise(pos, 3.4, 5.0)
        up = g.ramp(nsep.outputs['Z'], -0.1, 0.9)
        low = g.math('SUBTRACT', 1.0, g.ramp(sep.outputs['Z'], 0.1, 1.7))
        inv = g.math('SUBTRACT', 1.0, cavity)
        score = g.math('ADD', mn, g.math('MULTIPLY', up, 0.10))
        score = g.math('ADD', score, g.math('MULTIPLY', low, 0.07))
        score = g.math('ADD', score, g.math('MULTIPLY', inv, 0.14))
        mask = g.math('MULTIPLY', g.ramp(score, 0.57, 0.70), moss)
        mcol = g.mix(g.ramp(g.noise(pos, 11.0, 3.0), 0.35, 0.65), lin(86, 112, 48), lin(138, 160, 66))
        col = g.mix(mask, col, mcol)

    dark = g.mix(1.0, col, lin(110, 128, 120), 'MULTIPLY')
    col = g.mix(cavity, dark, col)

    bev = g.n('ShaderNodeBevel', samples=16)
    bev.inputs['Radius'].default_value = 0.028
    dot = g.n('ShaderNodeVectorMath', operation='DOT_PRODUCT')
    g.link(bev.outputs['Normal'], dot.inputs[0])
    g.link(geo.outputs['True Normal'], dot.inputs[1])
    emask = g.ramp(g.math('SUBTRACT', 1.0, dot.outputs['Value']), 0.012, 0.10)
    emask = g.math('MULTIPLY', emask, g.ramp(ao.outputs['AO'], 0.55, 0.9))
    col = g.mix(g.math('MULTIPLY', emask, 0.75), col, edge)

    if cracks > 0:
        warp = g.n('ShaderNodeTexNoise')
        warp.inputs['Scale'].default_value = 5.0
        g.link(pos, warp.inputs['Vector'])
        add = g.n('ShaderNodeVectorMath', operation='MULTIPLY_ADD')
        g.link(warp.outputs['Color'], add.inputs[0])
        add.inputs[1].default_value = (0.22, 0.22, 0.22)
        g.link(pos, add.inputs[2])
        cv = g.n('ShaderNodeTexVoronoi', feature='DISTANCE_TO_EDGE')
        cv.inputs['Scale'].default_value = 3.3
        g.link(add.outputs[0], cv.inputs['Vector'])
        line = g.math('SUBTRACT', 1.0, g.ramp(cv.outputs['Distance'], 0.004, 0.018))
        line = g.math('MULTIPLY', line, g.ramp(g.noise(pos, 2.0), 0.47, 0.62))
        col = g.mix(g.math('MULTIPLY', line, cracks), col, lin(62, 70, 66))

    if spill > 0:
        dist = g.n('ShaderNodeVectorMath', operation='DISTANCE')
        g.link(pos, dist.inputs[0])
        dist.inputs[1].default_value = tuple(P(590, 455, -0.45))
        near = g.math('SUBTRACT', 1.0, g.ramp(dist.outputs['Value'], 0.15, 0.85))
        col = g.mix(g.math('MULTIPLY', near, spill), col, lin(128, 214, 70))

    out = g.n('ShaderNodeOutputMaterial')
    bsdf = g.n('ShaderNodeBsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    g.link(col, bsdf.inputs['Base Color'])
    g.link(bsdf.outputs[0], out.inputs['Surface'])
    return mat


def glow_material(name, color, strength, alpha=1.0):
    mat = bpy.data.materials.new(name)
    g = G(mat)
    att = g.n('ShaderNodeAttribute', attribute_name="Col")
    sep = g.n('ShaderNodeSeparateXYZ')
    g.link(att.outputs['Color'], sep.inputs[0])
    v = sep.outputs['X']
    col = g.mix(g.ramp(v, 0.25, 0.85), color[0], color[1])
    col = g.mix(g.ramp(v, 0.85, 1.45), col, color[2])
    em = g.n('ShaderNodeEmission')
    g.link(col, em.inputs['Color'])
    em.inputs['Strength'].default_value = strength
    out = g.n('ShaderNodeOutputMaterial')
    if alpha < 1.0:
        tr = g.n('ShaderNodeBsdfTransparent')
        mx = g.n('ShaderNodeMixShader')
        mx.inputs[0].default_value = alpha
        g.link(tr.outputs[0], mx.inputs[1])
        g.link(em.outputs[0], mx.inputs[2])
        g.link(mx.outputs[0], out.inputs['Surface'])
    else:
        g.link(em.outputs[0], out.inputs['Surface'])
    return mat


MATS = {
    "hand": paint_material("HS_Hand", lin(162, 166, 156), lin(142, 154, 150), lin(222, 226, 206), moss=0.35, cracks=0.35, spill=0.30),
    "stone": paint_material("HS_Stone", lin(166, 167, 156), lin(142, 152, 148), lin(226, 226, 206), moss=0.92, cracks=0.55, spill=0.40),
    "dark": paint_material("HS_StoneDark", lin(98, 108, 102), lin(80, 94, 94), lin(158, 166, 150), moss=0.8, cracks=0.4, spill=0.35),
    "inner": paint_material("HS_Inner", lin(88, 118, 62), lin(70, 96, 58), lin(150, 188, 96), moss=0.5, spill=0.7),
    "gold": paint_material("HS_Gold", lin(206, 158, 74), lin(176, 126, 56), lin(255, 226, 140), moss=0.0, rough=0.42, metal=0.35, spill=0.18),
    "inlay": paint_material("HS_Inlay", lin(46, 76, 50), lin(34, 60, 44), lin(96, 134, 80), spill=0.15),
    "void": paint_material("HS_Void", lin(28, 52, 28), lin(20, 40, 24), lin(60, 100, 44), spill=0.35),
    "glow": glow_material("HS_Glow", (lin(52, 170, 40), lin(140, 246, 70), lin(238, 255, 175)), 1.15),
    "water": glow_material("HS_Water", (lin(52, 160, 138), lin(104, 220, 190), lin(214, 255, 238)), 1.0, 0.82),
}
for ob in PARTS:
    ob.data.materials.clear()
    ob.data.materials.append(MATS[ob["kind"]])


def join(name, kinds):
    obs = [o for o in scene.collection.objects if o.type == 'MESH' and o.get("kind") in kinds]
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


statue = join("Statue", {"hand", "stone", "dark", "inner", "gold", "inlay", "void"})
glow = join("Glow", {"glow"})
water = join("Water", {"water"})
tris = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (statue, glow, water)}
print("TRIS", tris, "total", sum(tris.values()))
pts = [v.co for o in (statue, glow, water) for v in o.data.vertices]
print("BOUNDS", [round(min(p[i] for p in pts), 3) for i in range(3)], [round(max(p[i] for p in pts), 3) for i in range(3)])

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "HealShrine.blend"))
