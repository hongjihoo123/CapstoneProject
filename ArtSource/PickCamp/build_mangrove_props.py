import bpy, bmesh, math, random, sys
from mathutils import Vector, noise

OUT = sys.argv[sys.argv.index("--") + 1]
PREVIEW = sys.argv[sys.argv.index("--") + 2]
bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, col):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*col, 1)
    return m

BARK = mat("Bark", (0.33, 0.24, 0.18))
LEAF = mat("Leaf", (0.2, 0.42, 0.2))
ROCK = mat("Rock", (0.45, 0.42, 0.38))

def select_only(o):
    bpy.ops.object.select_all(action='DESELECT')
    o.select_set(True)
    bpy.context.view_layer.objects.active = o

def tube(name, pts, r0, r1, res=5, path_res=10):
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.resolution_u = path_res
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        bp = sp.bezier_points[i]
        bp.co = p
        bp.handle_left_type = bp.handle_right_type = 'AUTO'
        t = i / max(1, len(pts) - 1)
        bp.radius = r0 + (r1 - r0) * (t ** 0.8)
    cu.bevel_depth = 1.0
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    o = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(o)
    select_only(o)
    bpy.ops.object.convert(target='MESH')
    o = bpy.context.view_layer.objects.active
    o.data.materials.append(BARK)
    return o

def knobby(o, amp, scale):
    for v in o.data.vertices:
        n = noise.noise(v.co * scale) + 0.5 * noise.noise(v.co * scale * 2.7)
        v.co += v.normal * n * amp

def leaf_cluster(name, center, count, size, rnd):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for k in range(count):
        s = size * rnd.uniform(0.7, 1.25)
        off = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.35, 0.5))) * size * 0.75
        rot = (rnd.uniform(-0.9, 0.9), rnd.uniform(-0.9, 0.9), rnd.uniform(0, math.tau))
        from mathutils import Euler
        m = Euler(rot).to_matrix()
        corners = [Vector((-s, -s, 0)), Vector((s, -s, 0)), Vector((s, s, 0)), Vector((-s, s, 0))]
        vs = [bm.verts.new(center + off + m @ c) for c in corners]
        f = bm.faces.new(vs)
        for loop, co in zip(f.loops, [(0, 0), (1, 0), (1, 1), (0, 1)]):
            loop[uv].uv = co
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    o.data.materials.append(LEAF)
    col = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
    for d in col.data:
        d.color = (1, 1, 1, 1)
    return o

def join(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = name
    return o

def mangrove(index, seed, height, spread):
    rnd = random.Random(seed)
    parts, leaves = [], []
    hub = 1.4 + rnd.uniform(0, 0.5)
    trunk_pts = []
    for i in range(7):
        t = i / 6
        z = hub + t * (height - hub)
        lean = Vector((math.sin(t * 2.2 + seed) * 0.35, math.cos(t * 1.7 + seed) * 0.25, 0)) * t
        trunk_pts.append(Vector((lean.x, lean.y, z)))
    trunk_pts.insert(0, Vector((0, 0, hub - 0.35)))
    trunk = tube("Trunk", trunk_pts, 0.32, 0.1, 6, 12)
    knobby(trunk, 0.05, 3.0)
    parts.append(trunk)

    roots = rnd.randint(9, 13)
    for k in range(roots):
        a = k / roots * math.tau + rnd.uniform(-0.25, 0.25)
        out = Vector((math.cos(a), math.sin(a), 0))
        start = Vector((0, 0, hub - 0.3 + rnd.uniform(-0.3, 0.9)))
        reach = rnd.uniform(1.4, 2.8)
        top = start + out * reach * 0.35 + Vector((0, 0, rnd.uniform(0.25, 0.7)))
        knee = start + out * reach * 0.75 + Vector((0, 0, rnd.uniform(-0.1, 0.3)))
        end = out * reach + Vector((rnd.uniform(-0.2, 0.2), rnd.uniform(-0.2, 0.2), -0.25))
        r = tube("Root%d" % k, [start, top, knee, end], rnd.uniform(0.07, 0.11), 0.035, 4, 10)
        knobby(r, 0.02, 6.0)
        parts.append(r)
        if rnd.random() < 0.45:
            b0 = knee
            b1 = knee + out.cross(Vector((0, 0, 1))) * rnd.choice((-1, 1)) * 0.5 + Vector((0, 0, -0.2))
            b2 = b1 + out * 0.4 + Vector((0, 0, -b1.z - 0.2))
            parts.append(tube("RootB%d" % k, [b0, b1, b2], 0.04, 0.025, 3, 8))

    branches = rnd.randint(5, 7)
    for k in range(branches):
        t = 0.45 + 0.5 * k / branches
        base = trunk_pts[1 + int(t * 6)]
        a = rnd.uniform(0, math.tau)
        out = Vector((math.cos(a), math.sin(a), 0))
        length = spread * rnd.uniform(0.6, 1.0)
        mid = base + out * length * 0.45 + Vector((0, 0, length * 0.25))
        tip = base + out * length + Vector((0, 0, length * rnd.uniform(-0.2, 0.1)))
        parts.append(tube("Branch%d" % k, [base, mid, tip], 0.09, 0.025, 4, 10))
        leaves.append(leaf_cluster("Leaves%d" % k, tip, rnd.randint(10, 15), rnd.uniform(0.8, 1.1), rnd))
        leaves.append(leaf_cluster("LeavesM%d" % k, (mid + tip) / 2, rnd.randint(6, 9), rnd.uniform(0.7, 0.95), rnd))
        sub = mid + out * 0.2
        sub_tip = sub + Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), 0.6)).normalized() * length * 0.5
        parts.append(tube("Twig%d" % k, [sub, (sub + sub_tip) / 2 + Vector((0, 0, 0.2)), sub_tip], 0.04, 0.015, 3, 8))
        leaves.append(leaf_cluster("LeavesB%d" % k, sub_tip, rnd.randint(6, 10), rnd.uniform(0.6, 0.9), rnd))
    leaves.append(leaf_cluster("Crown", trunk_pts[-1] + Vector((0, 0, 0.3)), 16, 1.1, rnd))

    wood = join(parts, "Wood")
    select_only(wood)
    for layer in list(wood.data.uv_layers):
        wood.data.uv_layers.remove(layer)
    wood.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.shade_smooth()
    leaf = join(leaves, "Leaves")
    print("UV", [l.name for l in wood.data.uv_layers], [l.name for l in leaf.data.uv_layers])
    tree = join([wood, leaf], "Mangrove_%d" % index)
    tree.location = Vector((index * 12.0, 0, 0))
    return tree

def rock(index, seed, size):
    rnd = random.Random(seed)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=1)
    o = bpy.context.active_object
    o.name = "Rock_%d" % index
    o.scale = (size * rnd.uniform(0.9, 1.4), size * rnd.uniform(0.8, 1.2), size * rnd.uniform(0.35, 0.6))
    bpy.ops.object.transform_apply(scale=True)
    off = Vector((rnd.uniform(0, 50), rnd.uniform(0, 50), rnd.uniform(0, 50)))
    for v in o.data.vertices:
        p = v.co / size
        n = noise.noise(p * 1.3 + off) * 0.22 + noise.noise(p * 3.1 + off) * 0.08
        v.co += v.normal * n * size
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for c in range(rnd.randint(3, 5)):
        normal = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.2, 1))).normalized()
        point = normal * size * rnd.uniform(0.35, 0.6)
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=point, plane_no=normal, clear_outer=True)
        edges = [e for e in bm.edges if e.is_boundary]
        if edges:
            bmesh.ops.edgeloop_fill(bm, edges=edges)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=Vector((0, 0, -size * 0.15)), plane_no=Vector((0, 0, -1)), clear_outer=True)
    edges = [e for e in bm.edges if e.is_boundary]
    if edges:
        bmesh.ops.edgeloop_fill(bm, edges=edges)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(o.data)
    bm.free()
    dec = o.modifiers.new("dec", 'DECIMATE')
    dec.ratio = 0.35
    select_only(o)
    bpy.ops.object.modifier_apply(modifier="dec")
    bpy.ops.object.shade_smooth()
    o.data.materials.append(ROCK)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=size * 1.2)
    bpy.ops.object.mode_set(mode='OBJECT')
    o.location = Vector((index * 4.0, -10, 0))
    return o

trees = [mangrove(i, 101 + i * 17, h, s) for i, (h, s) in enumerate([(4.6, 4.2), (5.4, 4.8), (4.0, 3.6)])]
rocks = [rock(i, 7 + i * 5, s) for i, s in enumerate([1.6, 1.1, 0.8, 0.55, 2.2])]

for o in bpy.data.objects:
    me = o.data
    if hasattr(me, "use_auto_smooth"):
        me.use_auto_smooth = True

bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE')

scene = bpy.context.scene
cam_data = bpy.data.cameras.new("cam")
cam = bpy.data.objects.new("cam", cam_data)
scene.collection.objects.link(cam)
cam.location = (12, -26, 9)
cam.rotation_euler = (math.radians(75), 0, 0)
cam_data.lens = 30
scene.camera = cam
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN'))
scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'STUDIO'
scene.display.shading.color_type = 'MATERIAL'
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.filepath = PREVIEW
bpy.ops.render.render(write_still=True)
print("EXPORTED", OUT, [o.name for o in bpy.data.objects])
