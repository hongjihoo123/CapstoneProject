import bpy, os, math, mathutils
R = r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/"
SRC = R + "raw/fbx/tripo_convert_c69d39df-f7f4-4765-8e62-6c642f2eeb89.fbm/72f67e79-e20e-4136-a4df-f6aa0a10c6ec_"
UNITY = r"C:/Users/hongj/CapstoneProject/Assets/Members/HJH/05.Data/PickCamp/Campfire/"
os.makedirs(UNITY, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=R + "raw/fbx/tripo_convert_c69d39df-f7f4-4765-8e62-6c642f2eeb89.fbx")
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
for o in bpy.data.objects:
    if o.type != 'MESH': bpy.data.objects.remove(o)
o = meshes[0]
bpy.context.view_layer.objects.active = o; o.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
co = [o.matrix_world @ v.co for v in o.data.vertices]
minz = min(c.z for c in co); cx = sum(c.x for c in co)/len(co); cy = sum(c.y for c in co)/len(co)
for v in o.data.vertices: v.co -= mathutils.Vector((cx, cy, minz))
o.name = "Campfire"; o.data.name = "Campfire"
print("DIM", [round(d,3) for d in o.dimensions], "polys", len(o.data.polygons))
for name, src in [("Campfire_BaseColor.png", R + "out/Campfire_BaseColor.png"), ("Campfire_Normal.png", SRC + "normal.jpg")]:
    img = bpy.data.images.load(src); img.scale(2048, 2048)
    img.filepath_raw = UNITY + name; img.file_format = 'PNG'; img.save()
mat = bpy.data.materials.new("M_Campfire"); mat.use_nodes = True
nt = mat.node_tree; bsdf = nt.nodes["Principled BSDF"]
tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = bpy.data.images.load(UNITY + "Campfire_BaseColor.png")
nt.links.new(tex.outputs[0], bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 0.9
o.data.materials.clear(); o.data.materials.append(mat)
bpy.ops.export_scene.fbx(filepath=UNITY + "Campfire.fbx", use_selection=True, path_mode='STRIP', apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE')
scn = bpy.context.scene
scn.render.engine = 'BLENDER_EEVEE_NEXT'; scn.render.resolution_x = 900; scn.render.resolution_y = 700
w = bpy.data.worlds.new("w"); scn.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.25,0.27,0.3,1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); scn.collection.objects.link(cam); scn.camera = cam
cam.location = (0, -2.2, 1.1); cam.rotation_euler = (math.radians(68), 0, 0)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", 'SUN')); scn.collection.objects.link(sun); sun.rotation_euler = (math.radians(45), 0, math.radians(30)); sun.data.energy = 3
scn.render.filepath = R + "out/preview.png"; bpy.ops.render.render(write_still=True)
