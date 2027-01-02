import bpy, sys, mathutils
src, name, out, texdir = sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
o = [x for x in bpy.context.scene.objects if x.type == 'MESH'][0]
bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
v = [p.co for p in o.data.vertices]
lo = [min(c[i] for c in v) for i in range(3)]; hi = [max(c[i] for c in v) for i in range(3)]
o.data.transform(mathutils.Matrix.Translation((-(lo[0]+hi[0])/2, -(lo[1]+hi[1])/2, -lo[2])))
o.name = name
for i in bpy.data.images:
    n = i.name.lower()
    kind = 'Normal' if n.endswith('normal') else 'BaseColor' if ('base_color' in n or 'basecolor' in n) else None
    if kind:
        i.pixels[0]
        i.file_format = 'PNG'; i.filepath_raw = f'{texdir}/{name}_{kind}.png'; i.save(); print('OUT', i.filepath_raw)
bpy.ops.export_scene.fbx(filepath=f'{out}/{name}.fbx', use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, path_mode='STRIP', add_leaf_bones=False)
print('OUT done', name)
