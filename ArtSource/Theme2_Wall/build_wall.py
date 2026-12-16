import bpy, bmesh, math, os, random
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "export")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

Z0 = -1.0
DU, DZ = 0.15, 0.14
THICK = 1.8
LEN = 6.0
END_D = 0.2


def sstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def N(x, y, z, seed):
    return noise.noise(Vector((x + seed * 17.3, y + seed * 5.1, z + seed * 9.7)))


def window(u, lt, r=1.4):
    return sstep(0.0, r, u) * sstep(0.0, r, lt - u)


def strata(seed, height, nlayers):
    rng = random.Random(seed)
    hs = [rng.uniform(0.6, 1.8) for _ in range(nlayers)]
    s = height / sum(hs)
    hs = [h * s for h in hs]
    edges = [0.0]
    for h in hs:
        edges.append(edges[-1] + h)
    P = [rng.uniform(0.0, 0.5) for _ in range(nlayers)]
    ledge = rng.randrange(nlayers)
    P[ledge] += 0.7
    amps = [rng.uniform(0.15, 0.55) for _ in range(nlayers)]
    blocks = [(rng.uniform(1.4, LEN - 1.4), rng.uniform(1.0, height - 1.0), rng.uniform(0.5, 1.1), rng.uniform(0.3, 0.7)) for _ in range(3)]
    cracks = [(rng.uniform(1.5, LEN - 1.5), rng.uniform(0.3, height * 0.5), 0) for _ in range(2)]
    cracks = [(u, lo, lo + rng.uniform(2.0, height * 0.6)) for (u, lo, _) in cracks]

    def f(u, lt):
        w = window(u, lt)
        ztop = height - w * 1.1 * (0.5 + 0.5 * N(u * 0.35, 0.0, 0.0, seed + 13))
        wob = w * (0.55 * N(u * 0.5, 0.0, 0.0, seed) + 0.15 * N(u * 1.8, 0.3, 0.0, seed + 11))

        def d(z):
            zz = z + wob
            if zz <= 0:
                i, t = 0, 0.0
            else:
                zz = min(zz, height - 1e-4)
                i = max(k for k in range(nlayers) if edges[k] <= zz)
                t = (zz - edges[i]) / hs[i]
            bulge = amps[i] * (0.5 + 1.0 * (0.5 + 0.5 * N(u * 0.45, i * 3.1, 0.0, seed + 5))) * math.sin(math.pi * t) ** 0.55
            v = END_D * (1 - w) + w * (P[i] + bulge)
            v += w * 0.3 * N(u * 1.1, z * 0.9, 0.0, seed + 3) + w * 0.06 * N(u * 4.5, z * 4.5, 0.0, seed + 7)
            for (bu, bz, br, bh) in blocks:
                v += w * bh * math.exp(-(((u - bu) ** 2 + (z - bz) ** 2) / (br * br)))
            for (cu, lo, hi) in cracks:
                v -= 0.18 * max(0.0, 1 - abs(u - cu) / 0.09) * sstep(lo - 0.25, lo, z) * (1 - sstep(hi, hi + 0.25, z))
            v -= 0.45 * sstep(ztop - 0.6, ztop, z)
            return v

        return (lambda v: Z0 + v * (ztop - Z0)), d
    return f


def columns(seed, widths, tops, qs):
    rng = random.Random(seed)
    starts = [sum(widths[:k]) for k in range(len(widths))]
    leans = [rng.uniform(-0.12, 0.12) for _ in widths]

    def f(u, lt):
        w = window(u, lt, 1.0)
        j = max(k for k in range(len(widths)) if starts[k] <= min(u, lt - 1e-6))
        s = (u - starts[j]) / widths[j]
        shape = math.sin(math.pi * min(1.0, max(0.0, s))) ** 0.33
        bulge = (0.15 if j in (0, len(widths) - 1) else 0.45) * w
        zt = tops[j] - 0.3 * (1 - shape ** 1.5) * w

        def d(z):
            v = (z - Z0) / (zt - Z0)
            val = END_D * (1 - w) + w * qs[j] + bulge * shape
            val += leans[j] * (z / 8.0) * w
            val += w * 0.07 * N(u * 6, 0.0, z * 0.5, seed) + w * 0.1 * N(u * 1.2, z * 1.2, 0.0, seed + 4)
            val -= 0.07 * w * max(0.0, math.sin(z * 3.1 + j * 1.7)) ** 6
            val -= 0.5 * sstep(0.9, 1.0, v)
            return val

        return (lambda v: Z0 + v * (zt - Z0)), d
    return f


def path(arm, radius, turn):
    if turn == 0:
        def p(u):
            return (u - LEN / 2, 0.0), (1.0, 0.0), (0.0, 1.0)
        return LEN, p
    arc = radius * math.pi / 2
    lt = arm * 2 + arc

    def p(u):
        if u <= arm:
            th, pos = 0.0, (u, 0.0)
        elif u <= arm + arc:
            a = (u - arm) / radius
            th = turn * a
            pos = (arm + radius * math.sin(a), turn * radius - turn * radius * math.cos(a))
        else:
            th = turn * math.pi / 2
            ex, ey = arm + radius, turn * radius
            r = u - arm - arc
            pos = (ex + r * math.cos(th), ey + r * math.sin(th))
        tan = (math.cos(th), math.sin(th))
        return pos, tan, (-tan[1], tan[0])
    return lt, p


def build(name, prof, lt, pth, tone_seed, height):
    bm = bmesh.new()
    nu = int(round(lt / DU))
    front, backs = [], []
    nz = int((height + 1.2 - Z0) / DZ)
    for i in range(nu + 1):
        u = i * DU
        pos, tan, nrm = pth(u)
        zmap, dfn = prof(u, lt)
        col = []
        for k in range(nz + 1):
            z = zmap(k / nz)
            d = dfn(z)
            col.append(bm.verts.new((pos[0] + nrm[0] * d, pos[1] + nrm[1] * d, z)))
        front.append(col)
        backs.append(((pos[0] - nrm[0] * THICK, pos[1] - nrm[1] * THICK), zmap(1.0), nrm, tan))

    def face(vs, hint):
        a = vs[0].co
        n = Vector((0, 0, 0))
        for k in range(1, len(vs) - 1):
            n += (vs[k].co - a).cross(vs[k + 1].co - a)
        if n.dot(Vector(hint)) < 0:
            vs = vs[::-1]
        try:
            bm.faces.new(vs).smooth = True
        except ValueError:
            pass

    for i in range(nu):
        nrm = pth(i * DU + DU / 2)[2]
        for k in range(nz):
            face([front[i][k], front[i + 1][k], front[i + 1][k + 1], front[i][k + 1]], (nrm[0], nrm[1], 0))
    bv = [(bm.verts.new((b[0][0], b[0][1], Z0)), bm.verts.new((b[0][0], b[0][1], b[1]))) for b in backs]
    for i in range(nu):
        nrm = backs[i][2]
        face([bv[i][0], bv[i + 1][0], bv[i + 1][1], bv[i][1]], (-nrm[0], -nrm[1], 0))
        face([front[i][nz], front[i + 1][nz], bv[i + 1][1], bv[i][1]], (0, 0, 1))
        face([front[i][0], front[i + 1][0], bv[i + 1][0], bv[i][0]], (0, 0, -1))
    for i, sgn in ((0, -1), (nu, 1)):
        tan = backs[i][3]
        cap = [bm.verts.new(v.co) for v in front[i]] + [bm.verts.new(bv[i][1].co), bm.verts.new(bv[i][0].co)]
        face(cap, (tan[0] * sgn, tan[1] * sgn, 0))
    bm.verts.ensure_lookup_table()
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()

    colors = {}
    for v in bm.verts:
        nbrs = [e.other_vert(v).co for e in v.link_edges]
        if not nbrs:
            colors[v.index] = (0.3, 0.3, 0.34, 1)
            continue
        avg = sum(nbrs, Vector((0, 0, 0))) / len(nbrs)
        cav = max(-1.0, min(1.0, (v.co - avg).dot(v.normal) / 0.06))
        z = v.co.z
        band = N(0.0, 0.0, z * 0.8, tone_seed)
        base = Vector((0.27 + 0.05 * band, 0.26 + 0.045 * band, 0.31 + 0.06 * band))
        ao = 0.3 + 0.7 * sstep(0.0, 4.5, z)
        k = ao * (1.0 + (0.45 * cav if cav > 0 else 0.85 * cav))
        topf = sstep(0.55, 0.95, v.normal.z)
        c = base * k + Vector((0.07, 0.07, 0.1)) * topf
        c += Vector((0.05, 0.05, 0.05)) * N(v.co.x * 1.6, v.co.y * 1.6, z * 1.6, tone_seed + 9)
        colors[v.index] = (max(0.02, c.x), max(0.02, c.y), max(0.02, c.z), 1.0)

    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    ca = me.color_attributes.new(name="Col", type='FLOAT_COLOR', domain='POINT')
    for idx, col in colors.items():
        ca.data[idx].color = col
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    mod = ob.modifiers.new("tri", 'TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, mesh_smooth_type='FACE', colors_type='LINEAR')
    print("built", name, len(me.vertices), len(me.polygons))


L, P = path(0, 0, 0)
for nm, seed, h, n in (("A", 1, 8.0, 9), ("B", 2, 10.5, 7), ("C", 3, 7.0, 6), ("D", 4, 12.0, 8), ("E", 5, 9.0, 10)):
    build("Wall_Strata_" + nm, strata(seed, h, n), L, P, seed, h)
build("Wall_Column_A", columns(11, [1.0, 2.0, 2.0, 1.0], [8.0, 10.0, 7.0, 8.0], [0.2, 0.5, 0.0, 0.2]), L, P, 11, 10.0)
build("Wall_Column_B", columns(12, [1.0, 1.4, 1.2, 1.4, 1.0], [8.0, 7.0, 11.0, 8.5, 8.0], [0.2, 0.05, 0.5, 0.25, 0.2]), L, P, 12, 11.0)
build("Wall_Column_C", columns(13, [1.0, 1.0, 1.6, 1.4, 1.0], [8.0, 9.5, 6.5, 10.5, 8.0], [0.2, 0.3, 0.0, 0.4, 0.2]), L, P, 13, 10.5)
for nm, turn, seed, h, n in (("Out_A", -1, 21, 9.0, 8), ("Out_B", -1, 22, 11.0, 7), ("In_A", 1, 23, 9.0, 8), ("In_B", 1, 24, 11.0, 7)):
    lt, p = path(3.0, 4.5, turn)
    build("Wall_Corner_" + nm, strata(seed, h, n), lt, p, seed, h)
