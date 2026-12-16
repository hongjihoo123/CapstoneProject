import bpy, bmesh, math, random

OUT = r"C:/Users/hongj/CapstoneProject/Assets/Members/HJH/05.Data/PickCamp/Mushroom/"
PREV = r"C:/Users/hongj/CapstoneProject/ArtSource/GlowMushroom/"
SEG = 64
bpy.ops.wm.read_factory_settings(use_empty=True)
for mn in ("Stem", "Gills", "Cap"):
    bpy.data.materials.new(mn)


def profile(h, rnd):
    stem_r = h * rnd.uniform(0.085, 0.11)
    stem_h = h * rnd.uniform(0.7, 0.78)
    cap_r = h * rnd.uniform(0.42, 0.52)
    dome = h * rnd.uniform(0.16, 0.24)
    thick = h * 0.035
    droop = h * rnd.uniform(0.06, 0.1)
    bulb = rnd.uniform(0.45, 0.7)
    pts = []
    for i in range(12):
        t = i / 11
        r = stem_r * (1 + bulb * (1 - t) ** 4) * (1 - 0.18 * t)
        pts.append((r, t * stem_h, 'stem'))
    top_r = pts[-1][0]
    y_rim = stem_h - droop
    for i in range(1, 11):
        t = i / 10
        r = top_r + (cap_r - top_r) * t
        y = stem_h + (y_rim - stem_h) * t ** 1.4 + droop * 0.25 * math.sin(t * math.pi)
        pts.append((r, y, 'under'))
    pts.append((cap_r + thick * 0.35, y_rim + thick * 0.5, 'cap'))
    base = y_rim + thick
    for i in range(1, 14):
        s = i / 14
        r = (cap_r + thick * 0.1) * (1 - s)
        y = base + dome * (1 - (1 - s) ** 2.2)
        pts.append((r, y, 'cap'))
    return pts


def lathe(name, pts, rnd):
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    n = len(pts)
    lengths = [0.0]
    for i in range(1, n):
        lengths.append(lengths[-1] + math.dist(pts[i][:2], pts[i - 1][:2]))
    total = lengths[-1]
    wob = [rnd.uniform(0, math.tau) for _ in range(4)]
    rows = []
    for i, (r, y, part) in enumerate(pts):
        row = []
        for s in range(SEG):
            a = s / SEG * math.tau
            k = 1 + 0.04 * math.sin(a * 2 + wob[0]) + 0.025 * math.sin(a * 3 + wob[1]) + 0.015 * math.sin(a * 5 + wob[2])
            yy = y
            if part == 'stem':
                k = 1 + (k - 1) * 0.4
            else:
                yy += math.sin(a + wob[3]) * r * 0.06
            if part == 'under':
                tt = (i - 11) / 10
                yy += (s % 2) * 0.03 * r * 4 * tt * (1 - tt)
            row.append(bm.verts.new((math.cos(a) * r * k, math.sin(a) * r * k, yy)))
        rows.append(row)
    mat_of = {"stem": 0, "under": 1, "cap": 2}
    for i in range(n - 1):
        for s in range(SEG):
            q = (rows[i][s], rows[i][(s + 1) % SEG], rows[i + 1][(s + 1) % SEG], rows[i + 1][s])
            try:
                f = bm.faces.new(q)
            except ValueError:
                continue
            f.material_index = mat_of[pts[i + 1][2]]
            for loop, (si, ri) in zip(f.loops, [(s, i), (s + 1, i), (s + 1, i + 1), (s, i + 1)]):
                loop[uv_layer].uv = (si / SEG, lengths[ri] / total)
    top = bm.verts.new((0, 0, pts[-1][1] + 0.001))
    for s in range(SEG):
        f = bm.faces.new((rows[-1][s], rows[-1][(s + 1) % SEG], top))
        f.material_index = 2
        for loop, uvv in zip(f.loops, [(s / SEG, 1), ((s + 1) / SEG, 1), ((s + 0.5) / SEG, 1)]):
            loop[uv_layer].uv = uvv
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    for mn in ("Stem", "Gills", "Cap"):
        me.materials.append(bpy.data.materials[mn])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def cluster(name, specs):
    parts = []
    for i, (h, x, y, tilt, yaw) in enumerate(specs):
        rnd = random.Random(hash((name, i)) % 10000)
        ob = lathe(f"{name}_{i}", profile(h, rnd), rnd)
        ob.rotation_mode = 'ZYX'
        ob.rotation_euler = (math.radians(tilt) * math.cos(yaw), math.radians(tilt) * math.sin(yaw), rnd.uniform(0, math.tau))
        ob.location = (x, y, -0.015)
        parts.append(ob)
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    ob = bpy.context.active_object
    ob.name = name
    ob.data.name = name
    return ob


clusters = [
    cluster("GlowShroom_Single", [(0.55, 0, 0, 6, 0.3)]),
    cluster("GlowShroom_Pair", [(0.6, 0, 0, 5, 2.0), (0.36, 0.24, -0.14, 18, -0.6)]),
    cluster("GlowShroom_Trio", [(0.62, 0, 0, 4, 1.0), (0.42, -0.27, -0.06, 16, 3.3), (0.2, 0.2, -0.2, 22, -0.9), (0.14, -0.1, -0.26, 26, 4.2)]),
]

scn = bpy.context.scene
scn.render.engine = 'BLENDER_EEVEE_NEXT'
scn.render.resolution_x = 1000
scn.render.resolution_y = 520
for mn, col in (("Stem", (0.8, 0.78, 0.72, 1)), ("Gills", (0.5, 1, 0.9, 1)), ("Cap", (0.1, 0.55, 0.55, 1))):
    m = bpy.data.materials[mn]
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = col
w = bpy.data.worlds.new("w")
scn.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.2, 0.22, 0.25, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scn.collection.objects.link(cam)
scn.camera = cam
cam.location = (0, -2.9, 0.75)
cam.rotation_euler = (math.radians(84), 0, 0)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
scn.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
sun.data.energy = 3
for i, ob in enumerate(clusters):
    ob.location = ((i - 1) * 1.15, 0, 0)
scn.render.filepath = PREV + "preview.png"
bpy.ops.render.render(write_still=True)
for ob in clusters:
    ob.location = (0, 0, 0)
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=OUT + ob.name + ".fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE')
    print("EXPORT", ob.name, [round(d, 3) for d in ob.dimensions], len(ob.data.polygons), [m.name for m in ob.data.materials])
