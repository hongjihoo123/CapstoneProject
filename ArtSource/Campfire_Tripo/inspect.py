import bpy, numpy as np, colorsys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/raw/fbx/tripo_convert_c69d39df-f7f4-4765-8e62-6c642f2eeb89.fbx")
for o in bpy.data.objects:
    print("OBJ", o.type, o.name, [round(d,3) for d in o.dimensions], o.location[:], o.rotation_euler[:], o.scale[:])
    if o.type=='MESH': print(" polys", len(o.data.polygons), "uv", [u.name for u in o.data.uv_layers], [m.name for m in o.data.materials])
img = bpy.data.images.load(r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/raw/fbx/tripo_convert_c69d39df-f7f4-4765-8e62-6c642f2eeb89.fbm/72f67e79-e20e-4136-a4df-f6aa0a10c6ec_basecolor.jpg")
w,h = img.size; px = np.array(img.pixels[:]).reshape(h,w,4)[::8,::8,:3]
import matplotlib
