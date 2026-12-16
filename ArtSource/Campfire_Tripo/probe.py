import bpy, sys
bpy.ops.wm.read_factory_settings(use_empty=True)
try:
    bpy.ops.import_scene.gltf(filepath=r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/raw/campfire_meshopt.glb")
except Exception as e:
    print("IMPORT_FAIL", e)
for o in bpy.data.objects:
    if o.type=='MESH':
        print("OBJ", o.name, len(o.data.polygons), [round(d,3) for d in o.dimensions], [m.name for m in o.data.materials])
for img in bpy.data.images: print("IMG", img.name, img.size[:])
