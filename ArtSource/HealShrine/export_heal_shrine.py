import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
OUT = os.path.join(ROOT, "Assets", "Members", "HJH", "05.Data", "Models", "HealShrine")
SCALE = 0.85
SIZE = 2048
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "HealShrine.blend"))
scene = bpy.context.scene
statue = scene.objects["Statue"]
glow = scene.objects["Glow"]
water = scene.objects["Water"]

scene.render.engine = 'CYCLES'
prefs = bpy.context.preferences.addons['cycles'].preferences
for kind in ('OPTIX', 'CUDA'):
    try:
        prefs.compute_device_type = kind
        prefs.get_devices()
        if any(d.type == kind for d in prefs.devices):
            for d in prefs.devices:
                d.use = True
            scene.cycles.device = 'GPU'
            break
    except Exception as e:
        print(e)
scene.cycles.samples = 48

bpy.ops.object.select_all(action='DESELECT')
statue.select_set(True)
bpy.context.view_layer.objects.active = statue
for uv in list(statue.data.uv_layers):
    statue.data.uv_layers.remove(uv)
statue.data.uv_layers.new(name="UVMap")
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.0025, area_weight=0.0)
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.average_islands_scale()
bpy.ops.uv.pack_islands(margin=0.0025, rotate=True)
bpy.ops.object.mode_set(mode='OBJECT')

image = bpy.data.images.new("HealShrine_BaseColor", SIZE, SIZE, alpha=True)
for mat in statue.data.materials:
    t = mat.node_tree
    bsdf = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
    out = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL')
    source = bsdf.inputs['Base Color'].links[0].from_socket
    geo = t.nodes.new('ShaderNodeNewGeometry')
    sep = t.nodes.new('ShaderNodeSeparateXYZ')
    t.links.new(geo.outputs['True Normal'], sep.inputs[0])
    tone = t.nodes.new('ShaderNodeMapRange')
    t.links.new(sep.outputs['Z'], tone.inputs['Value'])
    tone.inputs['From Min'].default_value = -1.0
    tone.inputs['From Max'].default_value = 1.0
    tone.inputs['To Min'].default_value = 0.78
    tone.inputs['To Max'].default_value = 1.08
    ao = t.nodes.new('ShaderNodeAmbientOcclusion')
    ao.samples = 32
    ao.inputs['Distance'].default_value = 0.45
    shade = t.nodes.new('ShaderNodeMapRange')
    t.links.new(ao.outputs['AO'], shade.inputs['Value'])
    shade.inputs['From Min'].default_value = 0.15
    shade.inputs['From Max'].default_value = 0.9
    shade.inputs['To Min'].default_value = 0.66
    shade.inputs['To Max'].default_value = 1.0
    mul = t.nodes.new('ShaderNodeMath')
    mul.operation = 'MULTIPLY'
    t.links.new(tone.outputs[0], mul.inputs[0])
    t.links.new(shade.outputs[0], mul.inputs[1])
    scale = t.nodes.new('ShaderNodeVectorMath')
    scale.operation = 'SCALE'
    t.links.new(source, scale.inputs[0])
    t.links.new(mul.outputs[0], scale.inputs['Scale'])
    em = t.nodes.new('ShaderNodeEmission')
    t.links.new(scale.outputs[0], em.inputs['Color'])
    t.links.new(em.outputs[0], out.inputs['Surface'])
    tex = t.nodes.new('ShaderNodeTexImage')
    tex.image = image
    t.nodes.active = tex

glow.hide_render = True
water.hide_render = True
bpy.ops.object.bake(type='EMIT', margin=8, margin_type='EXTEND', use_clear=True)
image.filepath_raw = os.path.join(OUT, "HealShrine_BaseColor.png")
image.file_format = 'PNG'
image.save()
print("BAKED", image.filepath_raw)

for ob in (glow, water):
    for c in ob.data.color_attributes["Col"].data:
        v = c.color[0] * 0.5
        c.color = (v, v, v, 1.0)

for ob in (statue, glow, water):
    ob.data.transform(Matrix.Scale(SCALE, 4) @ ob.matrix_world)
    ob.matrix_world = Matrix.Identity(4)

ELEV = math.radians(12.0)
d = -0.58
center = Vector(((590 - 600) / 300.0, d, ((1153 - 462) / 300.0 - d * math.sin(ELEV)) / math.cos(ELEV))) * SCALE
glow.data.transform(Matrix.Translation(-center))
glow.location = center

statue.data.materials.clear()
statue.data.materials.append(bpy.data.materials.new("Heal_Statue"))
glow.data.materials.clear()
glow.data.materials.append(bpy.data.materials.new("Heal_Glow"))
water.data.materials.clear()
water.data.materials.append(bpy.data.materials.new("Heal_Fall"))
for ob in (statue, glow, water):
    for p in ob.data.polygons:
        p.material_index = 0
    ob.hide_render = False

path = os.path.join(OUT, "HealShrine.fbx")
bpy.ops.export_scene.fbx(filepath=path, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z',
                         axis_up='Y', bake_space_transform=True, colors_type='LINEAR', mesh_smooth_type='FACE',
                         use_tspace=False, bake_anim=False, path_mode='STRIP')
pts = [ob.matrix_world @ v.co for ob in (statue, glow, water) for v in ob.data.vertices]
print("BOUNDS", [round(min(p[i] for p in pts), 3) for i in range(3)], [round(max(p[i] for p in pts), 3) for i in range(3)])
print("CENTER", [round(v, 3) for v in center])
print("EXPORTED", path)
