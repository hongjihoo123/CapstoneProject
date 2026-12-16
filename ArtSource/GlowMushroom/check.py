import bpy, collections
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r"C:/Users/hongj/CapstoneProject/Assets/Members/HJH/05.Data/PickCamp/Mushroom/GlowShroom_Single.fbx")
for o in bpy.data.objects:
    if o.type=='MESH':
        print("CHK", o.name, [m.name for m in o.data.materials], collections.Counter(p.material_index for p in o.data.polygons), [round(d,3) for d in o.dimensions])
