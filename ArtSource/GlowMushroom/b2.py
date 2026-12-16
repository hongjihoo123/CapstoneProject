import bpy, bmesh, math, random, mathutils
OUT = r"C:/Users/hongj/CapstoneProject/Assets/Members/HJH/05.Data/PickCamp/Mushroom/"
PREV = r"C:/Users/hongj/CapstoneProject/ArtSource/GlowMushroom/"
bpy.ops.wm.read_factory_settings(use_empty=True)

def profile(stem_r, stem_h, cap_r, cap_h, flare):
    pts = []
    # stem bottom to top (outer), with a slight base flare and a waist
    for i in range(9):
        t = i / 8
        r = stem_r * (1 + flare * (1 - t) ** 3) * (1 - 0.06 * math.sin(t * math.pi))
        pts.append((r, t * stem_h, 'stem'))
    # underside of cap: from stem top out to rim
    under_y = stem_h
    for i in range(1, 7):
        t = i / 6
        r = stem_r + (cap_r - stem_r) * t
        y = under_y + cap_h * 0.12 * (1 - (1 - t) ** 2) - cap_h * 0.05 * t
        pts.append((r, y, 'under'))
    # rim roll + dome: superellipse from rim to top
    base = under_y + cap_h * 0.02
    for i in range(1, 15):
        th = i / 14 * (math.pi / 2) * 0.97
        c, s = math.cos(th), math.sin(th)
        r = cap_r * (c ** (2 / 4.5))
        y = base + (cap_h - (base - under_y)) * (s ** (2 / 4.5))
        pts.append((r, y, 'cap'))
    return pts
def lathe(name, pts, seg=28, seed=0):
    rnd = random.Random(seed)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    rows = []
    n = len(pts)
    lengths = [0]
    for i in range(1, n):
        lengths.append(lengths[-1] + math.dist(pts[i][:2], pts[i - 1][:2]))
    total = lengths[-1]
    wob = [rnd.uniform(-1, 1) for _ in range(4)]
    for i, (r, y, part) in enumerate(pts):
        row = []
        for s in range(seg):
            a = s / seg * math.tau
            k = 1 + 0.05 * math.sin(a * 2 + wob[0] * 3) + 0.035 * math.sin(a * 3 + wob[1] * 3) + 0.02 * math.sin(a * 5 + wob[2] * 3)
            if part == 'stem':
                k = 1 + (k - 1) * 0.5
            yy = y + (0.03 * math.sin(a + wob[3] * 3) * (r if part != 'stem' else 0))
            row.append(bm.verts.new((math.cos(a) * r * k, math.sin(a) * r * k, yy)))
        rows.append(row)
    for i in range(n - 1):
        for s in range(seg):
            a, b = rows[i][s], rows[i][(s + 1) % seg]
            c, d = rows[i + 1][(s + 1) % seg], rows[i + 1][s]
            if pts[i + 1][0] < 1e-4 and i + 1 == n - 1:
                f = bm.faces.new((a, b, c)) if c != d else None
            try:
                f = bm.faces.new((a, b, c, d))
            except ValueError:
                continue
            f.material_index = {"stem": 0, "under": 1, "cap": 2}[pts[i + 1][2]]
            for loop, (si, ri) in zip(f.loops, [(s, i), (s + 1, i), (s + 1, i + 1), (s, i + 1)]):
                loop[uv_layer].uv = (si / seg, lengths[ri] / total)
    top = bm.verts.new((0, 0, pts[-1][1] + 0.002))
    for s in range(seg):
        a, b = rows[-1][s], rows[-1][(s + 1) % seg]
        f = bm.faces.new((a, b, top))
        f.material_index = 2
        for loop, uvv in zip(f.loops, [(s / seg, 1), ((s + 1) / seg, 1), ((s + 0.5) / seg, 1)]):
            loop[uv_layer].uv = uvv
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    for mn in ("Stem", "Gills", "Cap"): me.materials.append(bpy.data.materials.get(mn) or bpy.data.materials.new(mn))
    return ob, total, lengths

def mushroom(name, h, seed, lean):
    rnd = random.Random(seed)
    stem_r = h * rnd.uniform(0.22, 0.27)
    stem_h = h * rnd.uniform(0.66, 0.72)
    cap_r = stem_r * rnd.uniform(1.6, 1.8)
    cap_h = h - stem_h
    ob, total, lengths = lathe(name, profile(stem_r, stem_h, cap_r, cap_h, rnd.uniform(0.15, 0.3)), seed=seed)
    ob.rotation_euler = (lean[0], lean[1], rnd.uniform(0, math.tau))
    return ob

def cluster(name, specs):
    parts = []
    for i, (h, x, y, lean) in enumerate(specs):
        ob = mushroom(f"{name}_{i}", h, hash((name, i)) % 1000, lean)
        ob.location = (x, y, -0.01)
        parts.append(ob)
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts: p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.join()
    ob = bpy.context.active_object; ob.name = name; ob.data.name = name
    ob.location = (0, 0, 0)
    return ob

clusters = [
    cluster("GlowShroom_Single", [(0.5, 0, 0, (0.04, -0.03))]),
    cluster("GlowShroom_Pair", [(0.55, 0, 0, (0.05, 0.02)), (0.32, 0.2, -0.12, (-0.12, 0.18))]),
    cluster("GlowShroom_Trio", [(0.6, 0, 0, (0.03, 0.04)), (0.4, -0.22, 0.1, (0.1, -0.2)), (0.26, 0.2, -0.2, (-0.2, 0.08))]),
]
for i, ob in enumerate(clusters):
    ob.location = ((i - 1) * 1.05, 0, 0)
scn = bpy.context.scene
scn.render.engine = 'BLENDER_EEVEE_NEXT'; scn.render.resolution_x = 900; scn.render.resolution_y = 500
mat = bpy.data.materials.new("m"); mat.use_nodes = True
nt = mat.node_tree; bsdf = nt.nodes["Principled BSDF"]
uv = nt.nodes.new("ShaderNodeUVMap"); sep = nt.nodes.new("ShaderNodeSeparateXYZ"); ramp = nt.nodes.new("ShaderNodeValToRGB")
nt.links.new(uv.outputs[0], sep.inputs[0]); nt.links.new(sep.outputs[1], ramp.inputs[0])
ramp.color_ramp.elements[0].color = (0.85, 0.82, 0.72, 1); ramp.color_ramp.elements[1].position = 0.75; ramp.color_ramp.elements[1].color = (0.1, 0.8, 0.75, 1)
nt.links.new(ramp.outputs[0], bsdf.inputs["Base Color"])
for mn, col in (("Stem", (0.8,0.8,0.74,1)), ("Gills", (0.4,1,0.9,1)), ("Cap", (0.15,0.6,0.58,1))):
    bpy.data.materials[mn].diffuse_color = col; bpy.data.materials[mn].use_nodes = True; bpy.data.materials[mn].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = col
w = bpy.data.worlds.new("w"); scn.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.2, 0.22, 0.25, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scn.collection.objects.link(cam); scn.camera = cam
cam.location = (0, -2.6, 2.2); cam.rotation_euler = (math.radians(52), 0, 0)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); scn.collection.objects.link(sun); sun.rotation_euler = (math.radians(50), 0, math.radians(30)); sun.data.energy = 3
scn.render.filepath = PREV + "preview.png"; bpy.ops.render.render(write_still=True)
for ob in clusters:
    ob.location = (0, 0, 0); pass
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=OUT + ob.name + ".fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE')
    print("EXPORT", ob.name, [round(d, 3) for d in ob.dimensions], len(ob.data.polygons))
