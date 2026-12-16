import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "export")
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
MATS = ("Crystal", "Rock", "Wood", "Metal", "Vein")
for mn in MATS:
    bpy.data.materials.new(mn)


class Mesh:
    def __init__(self):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.uv2 = self.bm.loops.layers.uv.new("UV2")
        self.col = self.bm.loops.layers.color.new("Col")

    def face(self, pts, mat, uvs=None, seed=0.0, cols=None, end=0.0):
        verts = [self.bm.verts.new(p) for p in pts]
        f = self.bm.faces.new(verts)
        f.material_index = MATS.index(mat)
        for i, loop in enumerate(f.loops):
            loop[self.uv].uv = uvs[i] if uvs else (pts[i][0] * 0.5, pts[i][2] * 0.5)
            loop[self.uv2].uv = (seed, end)
            loop[self.col] = cols[i] if cols else (1, 1, 1, 1)
        return f

    def finish(self, name):
        bmesh.ops.remove_doubles(self.bm, verts=self.bm.verts, dist=0.0002)
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        self.bm.normal_update()
        for f in self.bm.faces:
            if f.material_index == MATS.index("Vein") and f.normal.z < 0:
                f.normal_flip()
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        used = sorted({p.material_index for p in me.polygons})
        remap = {old: new for new, old in enumerate(used)}
        indices = [remap[p.material_index] for p in me.polygons]
        for i in used:
            me.materials.append(bpy.data.materials[MATS[i]])
        for p, i in zip(me.polygons, indices):
            p.material_index = i
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def basis(axis):
    a = Vector(axis).normalized()
    u = a.orthogonal().normalized()
    return a, u, a.cross(u).normalized()


def prism(m, rnd, base, axis, length, radius, broken=False):
    a, u, v = basis(axis)
    base = Vector(base)
    seed = rnd.random()
    spin = rnd.uniform(0, math.tau)
    jit = [rnd.uniform(0.72, 1.22) for _ in range(6)]
    shoulder = length * rnd.uniform(0.72, 0.84)

    def ring(d, k, wobble=0.0):
        out = []
        for s in range(6):
            ang = spin + s / 6 * math.tau
            dd = d + (rnd.uniform(-wobble, wobble) if wobble else 0.0)
            out.append(base + a * dd + (u * math.cos(ang) + v * math.sin(ang)) * radius * jit[s] * k)
        return out

    r0 = ring(-0.08 * length, 1.02)
    r1 = ring(shoulder, rnd.uniform(0.9, 1.06), 0.06 * length)
    h1 = [max(0.0, min(1.0, (p - base).dot(a) / length)) for p in r1]
    for s in range(6):
        n = (s + 1) % 6
        m.face([r0[s], r0[n], r1[n], r1[s]], "Crystal",
               [(0, 0), (1, 0), (1, h1[n]), (0, h1[s])], seed,
               [(0, 1, 1, 1), (1, 0, 1, 1), (1, 0, 1, 1), (0, 1, 1, 1)])
    tri = [(1, 0, 0, 1), (0, 1, 0, 1), (0, 0, 1, 1)]
    if broken:
        mid = base + a * (shoulder + length * 0.05) + u * radius * 0.3
        for s in range(6):
            n = (s + 1) % 6
            m.face([r1[s], r1[n], mid], "Crystal", [(0, h1[s]), (1, h1[n]), (0.5, 0.75)], seed, tri)
        return
    tip = base + a * length + u * rnd.uniform(-0.35, 0.35) * radius + v * rnd.uniform(-0.35, 0.35) * radius
    for s in range(6):
        n = (s + 1) % 6
        m.face([r1[s], r1[n], tip], "Crystal", [(0, h1[s]), (1, h1[n]), (0.5, 1.0)], seed, tri)


def hull(m, rnd, center, size, count=14, mat="Rock", yaw=0.0, tilt=0.0):
    temp = bmesh.new()
    for _ in range(count):
        p = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        k = max(abs(p.x), abs(p.y), abs(p.z))
        p = p.normalized().lerp(p / k, 0.6)
        temp.verts.new((p.x * size[0], p.y * size[1], p.z * size[2]))
    res = bmesh.ops.convex_hull(temp, input=temp.verts)
    bmesh.ops.recalc_face_normals(temp, faces=temp.faces)
    rot = Matrix.Rotation(yaw, 3, 'Z') @ Matrix.Rotation(tilt, 3, 'X')
    shade = rnd.uniform(0.7, 1.15)
    c = Vector(center)
    for f in temp.faces:
        pts = [rot @ v.co + c for v in f.verts]
        k = shade * rnd.uniform(0.9, 1.1)
        m.face(pts, mat, None, 0.0, [(k, k, k, 1)] * len(pts))
    temp.free()


def direction(rnd, lean_deg, yaw):
    l = math.radians(lean_deg)
    return (math.sin(l) * math.cos(yaw), math.sin(l) * math.sin(yaw), math.cos(l))


def burst(name, seed, mains, mids, tinies, spread, rocks, rock_size):
    rnd = random.Random(seed)
    m = Mesh()
    for x, y, length, radius, lean, yaw in mains:
        prism(m, rnd, (x, y, 0), direction(rnd, lean, yaw), length, radius)
    top = mains[0][2]
    for i in range(mids):
        yaw = i / max(mids, 1) * math.tau + rnd.uniform(-0.5, 0.5)
        d = rnd.uniform(0.3, 0.65) * spread
        length = top * rnd.uniform(0.25, 0.55)
        prism(m, rnd, (math.cos(yaw) * d, math.sin(yaw) * d, 0), direction(rnd, rnd.uniform(16, 46), yaw), length, length * rnd.uniform(0.11, 0.18))
    for i in range(tinies):
        yaw = rnd.uniform(0, math.tau)
        d = rnd.uniform(0.45, 1.05) * spread
        length = top * rnd.uniform(0.07, 0.2)
        prism(m, rnd, (math.cos(yaw) * d, math.sin(yaw) * d, 0), direction(rnd, rnd.uniform(20, 65), yaw), length, length * rnd.uniform(0.13, 0.22))
    for _ in range(rocks):
        yaw = rnd.uniform(0, math.tau)
        d = rnd.uniform(0.15, 0.95) * spread
        s = rock_size * rnd.uniform(0.6, 1.4)
        hull(m, rnd, (math.cos(yaw) * d, math.sin(yaw) * d, s * 0.12), (s, s * 0.8, s * 0.45), 12, yaw=rnd.uniform(0, math.tau))
    return m.finish(name)


def geode(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for i in range(9):
        a = math.radians(-10 + i * 25)
        hull(m, rnd, (math.cos(a) * 1.15, math.sin(a) * 0.95, rnd.uniform(0.3, 0.55)), (0.34, 0.3, rnd.uniform(0.45, 0.85)), 13, yaw=a, tilt=0.0)
    hull(m, rnd, (0, 0.15, 0.02), (1.25, 1.0, 0.16), 16)
    for i in range(34):
        a = rnd.uniform(0, math.tau)
        d = math.sqrt(rnd.random())
        x, y = math.cos(a) * d * 0.85, math.sin(a) * d * 0.7 + 0.1
        length = rnd.uniform(0.22, 0.62) * (1.3 - d * 0.6)
        prism(m, rnd, (x, y, 0.08), (x * 0.5, y * 0.5 - 0.1, 1), length, length * 0.17)
    return m.finish(name)


def fallen(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    prism(m, rnd, (-1.5, 0, 0.3), (1, 0.12, 0.05), 3.0, 0.38, broken=True)
    prism(m, rnd, (-2.0, 0.1, 0), (-0.15, 0, 1), 0.85, 0.42, broken=True)
    prism(m, rnd, (1.85, 0.35, 0.14), (1, 0.55, 0), 0.9, 0.24)
    for _ in range(9):
        length = rnd.uniform(0.15, 0.45)
        prism(m, rnd, (rnd.uniform(-2.3, 2.3), rnd.uniform(-0.6, 0.6), 0.02), (rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.2, 1)), length, length * 0.18)
    for _ in range(6):
        hull(m, rnd, (rnd.uniform(-2.3, -1.4), rnd.uniform(-0.5, 0.5), 0.05), (0.25, 0.22, 0.14), 11)
    return m.finish(name)


def cliff(name, seed, width, height):
    rnd = random.Random(seed)
    m = Mesh()
    z = 0.0
    while z < height:
        layer = rnd.uniform(0.55, 1.05)
        x = -width / 2
        while x < width / 2:
            w = rnd.uniform(0.7, 1.5)
            shrink = 1.0 - 0.35 * (z / height)
            hull(m, rnd, (x + w / 2, rnd.uniform(-0.25, 0.25) + z * 0.12, z + layer / 2), (w * 0.62, rnd.uniform(0.6, 1.0) * shrink, layer * 0.66), 16, yaw=rnd.uniform(-0.25, 0.25), tilt=rnd.uniform(-0.12, 0.12))
            x += w * 0.85
        z += layer * 0.82
    return m.finish(name)


def column(name, seed, height):
    rnd = random.Random(seed)
    m = Mesh()
    z = 0.0
    while z < height:
        layer = rnd.uniform(0.45, 0.8)
        t = z / height
        r = 0.55 + 0.75 * abs(t - 0.55) ** 1.6 * 2.0
        hull(m, rnd, (rnd.uniform(-0.1, 0.1), rnd.uniform(-0.1, 0.1), z + layer / 2), (r, r * 0.92, layer * 0.68), 18, yaw=rnd.uniform(0, math.tau))
        z += layer * 0.8
    for _ in range(7):
        a = rnd.uniform(0, math.tau)
        hull(m, rnd, (math.cos(a) * 1.2, math.sin(a) * 1.1, 0.1), (0.4, 0.35, 0.28), 12)
    for i in range(6):
        a = rnd.uniform(0, math.tau)
        length = rnd.uniform(0.35, 0.95)
        prism(m, rnd, (math.cos(a) * 0.75, math.sin(a) * 0.75, rnd.uniform(0.1, height * 0.45)), (math.cos(a), math.sin(a), 0.8), length, length * 0.15)
    return m.finish(name)


def stalagmites(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    spots = [(0, 0, 2.6, 0.55), (0.75, 0.2, 1.5, 0.36), (-0.6, 0.35, 1.1, 0.3), (0.2, -0.65, 0.8, 0.26), (-0.55, -0.4, 0.55, 0.2)]
    for x, y, h, r in spots:
        rings = []
        for i in range(6):
            t = i / 6
            k = r * (1 - t) ** 1.1 * (1.0 + (0.2 if i % 2 else 0.0))
            rings.append([Vector((x + math.cos(s / 7 * math.tau) * k * rnd.uniform(0.8, 1.2), y + math.sin(s / 7 * math.tau) * k * rnd.uniform(0.8, 1.2), t * h)) for s in range(7)])
        tip = Vector((x + rnd.uniform(-0.1, 0.1), y + rnd.uniform(-0.1, 0.1), h))
        for i in range(5):
            for s in range(7):
                n = (s + 1) % 7
                shade = 0.85 + 0.3 * (i / 6)
                m.face([rings[i][s], rings[i][n], rings[i + 1][n], rings[i + 1][s]], "Rock", cols=[(shade, shade, shade, 1)] * 4)
        for s in range(7):
            m.face([rings[5][s], rings[5][(s + 1) % 7], tip], "Rock", cols=[(1.15, 1.15, 1.15, 1)] * 3)
    return m.finish(name)


def rubble(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for _ in range(14):
        s = rnd.uniform(0.05, 0.2) if rnd.random() < 0.85 else rnd.uniform(0.22, 0.34)
        hull(m, rnd, (rnd.gauss(0, 0.5), rnd.gauss(0, 0.4), s * 0.3), (s, s * rnd.uniform(0.7, 1.2), s * 0.6), 10, yaw=rnd.uniform(0, math.tau))
    return m.finish(name)


def box(m, rnd, center, half, mat, rot=None, taper=1.0, shade=None):
    c = Vector(center)
    rot = rot or Matrix.Identity(3)
    k = shade if shade is not None else rnd.uniform(0.82, 1.12)
    pts = []
    for z in (-1, 1):
        t = 1.0 if z > 0 else taper
        for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            pts.append(c + rot @ Vector((x * half[0] * t, y * half[1] * t, z * half[2])))
    for idx in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        local = [[((i % 4) in (1, 2)) * 2 - 1, ((i % 4) in (2, 3)) * 2 - 1, (i // 4) * 2 - 1] for i in idx]
        long = max(range(3), key=lambda a: half[a])
        normal = next(a for a in range(3) if len({p[a] for p in local}) == 1)
        axes = [a for a in range(3) if a != normal]
        if long in axes and axes[0] != long:
            axes.reverse()
        uvs = [(p[axes[0]] * half[axes[0]], p[axes[1]] * half[axes[1]]) for p in local]
        piece = abs(math.sin(c.x * 12.9898 + c.y * 78.233 + c.z * 37.719)) * 43758.5453 % 1.0
        m.face([pts[i] for i in idx], mat, uvs, seed=piece, cols=[(k, k, k, 1)] * 4, end=1.0 if normal == long else 0.0)


def cart(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    box(m, rnd, (0, 0, 0.42), (0.5, 0.34, 0.06), "Metal")
    for y in (-0.36, 0.36):
        for i in range(3):
            box(m, rnd, (0, y * (1 + i * 0.07), 0.55 + i * 0.16), (0.52 + i * 0.04, 0.035, 0.074), "Wood")
    for x in (-0.54, 0.54):
        for i in range(3):
            box(m, rnd, (x * (1 + i * 0.07), 0, 0.55 + i * 0.16), (0.035, 0.34 + i * 0.025, 0.074), "Wood")
    for x in (-0.58, 0.58):
        for y in (-0.4, 0.4):
            box(m, rnd, (x, y, 0.72), (0.035, 0.035, 0.28), "Metal")
    for x in (-0.33, 0.33):
        for y in (-0.38, 0.38):
            ring = [Vector((x + math.cos(s / 10 * math.tau) * 0.2, y, 0.22 + math.sin(s / 10 * math.tau) * 0.2)) for s in range(10)]
            off = Vector((0, 0.04, 0))
            m.face([p - off for p in ring], "Metal")
            m.face([p + off for p in reversed(ring)], "Metal")
            for s in range(10):
                n = (s + 1) % 10
                m.face([ring[s] - off, ring[n] - off, ring[n] + off, ring[s] + off], "Metal")
    for i in range(16):
        length = rnd.uniform(0.2, 0.5)
        prism(m, rnd, (rnd.uniform(-0.38, 0.38), rnd.uniform(-0.22, 0.22), 0.66), (rnd.uniform(-0.5, 0.5), rnd.uniform(-0.5, 0.5), 1), length, length * 0.18)
    return m.finish(name)


def rail(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for i in range(5):
        x = -1.6 + i * 0.8
        box(m, rnd, (x, rnd.uniform(-0.03, 0.03), 0.03), (0.11, 0.62, 0.035), "Wood", Matrix.Rotation(rnd.uniform(-0.08, 0.08), 3, 'Z'))
    for y in (-0.38, 0.38):
        box(m, rnd, (0, y, 0.095), (2.0, 0.035, 0.03), "Metal")
    return m.finish(name)


def support(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for x in (-1.25, 1.25):
        box(m, rnd, (x, 0, 1.3), (0.16, 0.18, 1.3), "Wood", Matrix.Rotation(math.radians(-3 if x < 0 else 3), 3, 'Y'))
        box(m, rnd, (x * 0.82, 0, 2.2), (0.08, 0.1, 0.45), "Wood", Matrix.Rotation(math.radians(45 if x < 0 else -45), 3, 'Y'))
    box(m, rnd, (0, 0, 2.68), (1.65, 0.2, 0.16), "Wood", Matrix.Rotation(math.radians(2), 3, 'Y'))
    for i in range(6):
        box(m, rnd, (-1.0 + i * 0.4, 0.3, 1.25 - rnd.uniform(0, 0.15)), (0.18, 0.04, 1.22), "Wood", shade=rnd.uniform(0.18, 0.3))
    for x in (-1.25, 1.25):
        box(m, rnd, (x, -0.2, 0.4), (0.2, 0.03, 0.06), "Metal")
    return m.finish(name)


def vein(name, seed):
    rnd = random.Random(seed)
    m = Mesh()

    def strand(start, heading, length, width):
        p = Vector(start)
        steps = max(3, int(length / 0.35))
        prev = None
        for i in range(steps + 1):
            t = i / steps
            w = width * (1 - t) + 0.008
            side = Vector((-math.sin(heading), math.cos(heading), 0))
            pair = (p + side * w, p - side * w, t)
            if prev:
                m.face([prev[1], pair[1], pair[0], prev[0]], "Vein", [(0, prev[2]), (0, t), (1, t), (1, prev[2])])
            prev = pair
            if i == steps // 2 and width > 0.04:
                strand(tuple(p), heading + rnd.choice((-1, 1)) * rnd.uniform(0.6, 1.1), length * 0.45, width * 0.55)
            heading += rnd.uniform(-0.55, 0.55)
            p += Vector((math.cos(heading), math.sin(heading), 0)) * (length / steps)

    for i in range(3):
        strand((0, 0, 0), rnd.uniform(-0.5, 0.5) + (i - 1) * 1.1, rnd.uniform(1.8, 3.2), rnd.uniform(0.05, 0.085))
    return m.finish(name)


objects = [
    burst("Crystal_Monolith", 11, [(0, 0, 4.6, 0.55, 4, 0.5), (0.75, 0.2, 3.0, 0.4, 17, 0.3), (-0.7, -0.05, 2.4, 0.34, 23, 3.3), (0.1, 0.65, 2.0, 0.28, 26, 1.7)], 9, 22, 1.8, 10, 0.45),
    burst("Crystal_Cluster_A", 23, [(0, 0, 2.3, 0.3, 7, 1.0), (0.4, -0.15, 1.6, 0.23, 27, -0.4), (-0.35, 0.15, 1.35, 0.2, 31, 2.7)], 6, 14, 1.0, 7, 0.27),
    burst("Crystal_Cluster_B", 29, [(0, 0, 1.6, 0.27, 20, 3.9), (0.25, 0.2, 1.5, 0.24, 24, 0.7), (0.05, -0.3, 1.1, 0.19, 38, 5.0)], 7, 12, 0.9, 6, 0.22),
    burst("Crystal_Shards", 37, [(0, 0, 0.62, 0.095, 12, 0.6), (0.18, 0.1, 0.42, 0.07, 30, 0.4)], 4, 8, 0.5, 5, 0.1),
    geode("Geode", 43),
    fallen("Crystal_Fallen", 47),
    cliff("Cliff_A", 3, 3.6, 3.4),
    cliff("Cliff_B", 8, 3.2, 4.6),
    cliff("Cliff_C", 14, 4.0, 2.4),
    column("Rock_Column", 19, 6.2),
    stalagmites("Stalagmites", 21),
    rubble("Rubble", 31),
    cart("Mine_Cart", 51),
    rail("Mine_Rail", 53),
    support("Mine_Support", 59),
    vein("Crystal_Vein", 61),
]

for ob in objects:
    ob.data.validate()
scn = bpy.context.scene
for mat in bpy.data.materials:
    mat.use_backface_culling = True
scn.render.engine = 'BLENDER_EEVEE_NEXT'
scn.render.resolution_x = 1600
scn.render.resolution_y = 900
for mn, col in (("Crystal", (0.6, 0.6, 0.68, 1)), ("Rock", (0.1, 0.095, 0.1, 1)), ("Wood", (0.14, 0.09, 0.06, 1)), ("Metal", (0.12, 0.12, 0.14, 1)), ("Vein", (0.4, 0.2, 0.8, 1))):
    mat = bpy.data.materials[mn]
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = col
    bsdf.inputs["Roughness"].default_value = 0.2 if mn == "Crystal" else 0.85
w = bpy.data.worlds.new("w")
scn.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.045, 0.07, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scn.collection.objects.link(cam)
scn.camera = cam
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 33
cam.location = (0, -40, 30)
cam.rotation_euler = (math.radians(56), 0, 0)
for rot, energy, col in (((45, 0, 35), 3.0, (0.9, 0.9, 1.0)), ((65, 0, -110), 1.4, (0.65, 0.45, 1.0))):
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
    scn.collection.objects.link(sun)
    sun.rotation_euler = tuple(math.radians(a) for a in rot)
    sun.data.energy = energy
    sun.data.color = col
for i, ob in enumerate(objects):
    col, rowi = i % 6, i // 6
    ob.location = (-13.5 + col * 5.4, 7 - rowi * 7.5, 0)
scn.render.filepath = os.path.join(HERE, "preview.png")
bpy.ops.render.render(write_still=True)
for ob in objects:
    if not ob.name.startswith("Mine_"):
        continue
    ob.location = (0, 0, 0)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', colors_type='LINEAR')
    print("EXPORT", ob.name, [round(d, 2) for d in ob.dimensions], len(ob.data.polygons), [mm.name for mm in ob.data.materials])
