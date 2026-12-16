import bpy, bmesh, math, random, sys, os
from mathutils import Vector, noise

OUT = sys.argv[sys.argv.index("--")+1]
random.seed(12)
bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, col, emit=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*col, 1)
    b.inputs["Roughness"].default_value = 0.85
    if emit > 0:
        b.inputs["Emission Color"].default_value = (*col, 1)
        b.inputs["Emission Strength"].default_value = emit
    return m

BARK = mat("Camp_Bark", (0.16, 0.10, 0.07))
MOSS = mat("Camp_Moss", (0.10, 0.22, 0.09))
GROUND = mat("Camp_Ground", (0.05, 0.09, 0.07))
GLOW = mat("Camp_GlowBlue", (0.25, 0.6, 1.0), 3.0)
GOLD = mat("Camp_GlowGold", (1.0, 0.75, 0.3), 3.0)
LEAF = mat("Camp_Leaf", (0.12, 0.35, 0.25))

def link(obj, m):
    obj.data.materials.clear(); obj.data.materials.append(m)

def tube(name, pts, r0, r1, m, res=8):
    cu = bpy.data.curves.new(name, 'CURVE'); cu.dimensions = '3D'
    sp = cu.splines.new('BEZIER'); sp.bezier_points.add(len(pts)-1)
    for i, p in enumerate(pts):
        bp = sp.bezier_points[i]; bp.co = p; bp.handle_left_type = bp.handle_right_type = 'AUTO'
        bp.radius = r0 + (r1-r0)*i/max(1, len(pts)-1)
    cu.bevel_depth = 1.0; cu.bevel_resolution = res; cu.use_fill_caps = True
    o = bpy.data.objects.new(name, cu); bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.convert(target='MESH')
    o = bpy.context.view_layer.objects.active
    o.data.materials.append(m)
    return o

def bumpy(o, amp, scale):
    me = o.data
    for v in me.vertices:
        n = noise.noise(v.co * scale)
        v.co += v.normal * n * amp

objs = []
# ---- log along X, top at ~0.5
bpy.ops.mesh.primitive_cylinder_add(vertices=28, radius=0.34, depth=4.2, location=(0, 0, 0.34), rotation=(0, math.radians(90), 0))
log = bpy.context.active_object; log.name = "Log"
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.subdivide(number_cuts=14); bpy.ops.object.mode_set(mode='OBJECT')
bumpy(log, 0.05, 2.2)
for v in log.data.vertices:
    v.co.z += math.sin(v.co.x*0.9)*0.03
link(log, BARK)
# moss strip on top
bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=1, location=(0, 0, 0.62))
moss = bpy.context.active_object; moss.name = "LogMoss"; moss.scale = (1.8, 0.2, 0.06); link(moss, MOSS)
for x in (-1.2, 0.4, 1.4):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=6, radius=1, location=(x, 0.05, 0.64))
    mm = bpy.context.active_object; mm.scale = (random.uniform(.4, .7), 0.25, 0.07); mm.name = "LogMoss_%d" % int(x*10); link(mm, MOSS)
# broken stub branch
b1 = tube("LogBranch", [Vector((1.6, 0.2, 0.5)), Vector((1.9, 0.5, 0.9)), Vector((2.0, 0.7, 1.3))], 0.07, 0.03, BARK)

# ---- big gnarly mangrove tree (background centre-left)
def gnarly(name, base, height, lean, rootn, spread, rr):
    pts = []
    for i in range(7):
        t = i/6
        pts.append(Vector((base.x + lean*t*t + math.sin(t*5+base.x)*0.25, base.y + math.cos(t*4)*0.2, base.z + height*t)))
    trunk = tube(name+"_Trunk", pts, rr, rr*0.35, BARK, 10)
    parts = [trunk]
    # branches
    for k in range(5):
        t = 0.45 + 0.1*k
        s = pts[min(6, int(t*6))]
        d = Vector((random.uniform(-1, 1), random.uniform(-0.5, 0.5), 0)).normalized()
        bp = [s, s + d*spread*0.4 + Vector((0, 0, 0.6)), s + d*spread*0.8 + Vector((0, 0, 0.2)), s + d*spread*1.1 + Vector((0, 0, -0.5))]
        parts.append(tube(name+"_Br%d" % k, bp, rr*0.3, 0.03, BARK, 6))
    # prop roots arching to the ground
    for k in range(rootn):
        a = k/rootn*math.tau + random.uniform(-.3, .3)
        top = pts[1] + Vector((0, 0, random.uniform(0.2, 1.4)))
        out = Vector((math.cos(a), math.sin(a), 0))
        end = base + out*random.uniform(1.0, 2.0)
        end.z = base.z - 0.05
        mid = (top + end)*0.5 + out*0.5
        parts.append(tube(name+"_Root%d" % k, [top, mid, end], rr*0.3, 0.04, BARK, 6))
    return parts

for p in gnarly("TreeA", Vector((-2.8, 7.0, 0)), 7.0, 1.6, 9, 3.4, 0.55): objs.append(p)
for p in gnarly("TreeB", Vector((3.4, 7.6, 0)), 8.0, -2.0, 10, 3.8, 0.65): objs.append(p)
for p in gnarly("TreeC", Vector((0.5, 10.5, 0)), 9.0, 0.5, 11, 4.0, 0.8): objs.append(p)
for p in gnarly("TreeD", Vector((-6.5, 5.0, 0)), 6.0, 1.0, 7, 2.6, 0.45): objs.append(p)
for p in gnarly("TreeE", Vector((7.0, 5.0, 0)), 6.5, -1.0, 7, 2.6, 0.5): objs.append(p)
# low arching roots near the log (frame the scene)
for k in range(10):
    side = -1 if k % 2 == 0 else 1
    x = side*random.uniform(3.0, 5.0); y = random.uniform(0.5, 2.6)
    p0 = Vector((x, y, -0.05)); p1 = Vector((x + side*random.uniform(0.3, 0.8), y + 0.2, random.uniform(0.9, 1.7))); p2 = Vector((x + side*random.uniform(1.0, 1.8), y + random.uniform(-.3, .3), -0.05))
    objs.append(tube("FrameRoot%d" % k, [p0, p1, p2], 0.16, 0.05, BARK, 6))

# ---- canopy leaf clumps (dark, with a few gold-lit)
for k in range(46):
    p = Vector((random.uniform(-9, 9), random.uniform(4.0, 13), random.uniform(5.5, 10)))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=random.uniform(.9, 1.8), location=p)
    c = bpy.context.active_object; c.name = "Canopy%d" % k; c.scale.z = 0.45; bumpy(c, 0.2, 1.3); link(c, LEAF)

# ---- ground
bpy.ops.mesh.primitive_grid_add(x_subdivisions=48, y_subdivisions=48, size=34, location=(0, 4, -0.05))
g = bpy.context.active_object; g.name = "Ground"
for v in g.data.vertices:
    v.co.z += noise.noise(Vector((v.co.x*0.25, v.co.y*0.25, 0)))*0.18
    if abs(v.co.x) < 3.2 and v.co.y < 1.8 and v.co.y > -4: v.co.z *= 0.2
link(g, GROUND)

# ---- glowing flowers
def flower(i, p, m, s):
    bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=0.09*s, radius2=0.0, depth=0.18*s, location=p + Vector((0, 0, 0.09*s)))
    f = bpy.context.active_object; f.name = "Flower%d" % i; link(f, m)
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.015*s, radius2=0.0, depth=0.22*s, location=p + Vector((0, 0, 0.0)))
    st = bpy.context.active_object; st.name = "FlowerStem%d" % i; link(st, LEAF)
n = 0
for k in range(420):
    x = random.uniform(-7, 9); y = random.uniform(-1.6, 5.5)
    if abs(x - 0.5) < 2.4 and -0.4 < y < 0.6: continue
    flower(n, Vector((x, y, 0)), GLOW if random.random() < 0.88 else GOLD, random.uniform(0.35, 0.8)); n += 1
# big leaf fans at the edges
for k in range(26):
    side = -1 if k % 2 == 0 else 1
    x = side*random.uniform(3.0, 7.5); y = random.uniform(-1.5, 3)
    bpy.ops.mesh.primitive_cone_add(vertices=3, radius1=0.4, radius2=0, depth=1.0, location=(x, y, 0.35), rotation=(random.uniform(-.4, .4), random.uniform(-.4, .4), random.uniform(0, 6)))
    l = bpy.context.active_object; l.name = "Fan%d" % k; l.scale.y = 0.2; link(l, GLOW if k % 3 else LEAF)

# join per-material to cut draw calls
bpy.ops.object.select_all(action='DESELECT')
def join(prefix, newname):
    sel = [o for o in bpy.data.objects if o.name.startswith(prefix) and o.type == 'MESH']
    if not sel: return
    bpy.ops.object.select_all(action='DESELECT')
    for o in sel: o.select_set(True)
    bpy.context.view_layer.objects.active = sel[0]
    bpy.ops.object.join(); bpy.context.active_object.name = newname
join("LogMoss", "LogMoss")
join("Tree", "Trees"); join("FrameRoot", "FrameRoots"); join("Canopy", "Canopy")
join("FlowerStem", "FlowerStems"); join("Flower", "Flowers"); join("Fan", "Fans")
for o in bpy.data.objects:
    if o.type == 'MESH':
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.shade_smooth()
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE')
print("EXPORTED", OUT, len([o for o in bpy.data.objects]))
