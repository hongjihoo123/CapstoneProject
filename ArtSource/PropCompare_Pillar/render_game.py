import bpy, sys, math, mathutils
D, M, out = sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
def mat(name, base=None, normal=None, col=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree; b = n.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .9
    if col: b.inputs['Base Color'].default_value = col
    if base:
        t = n.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(base); n.links.new(t.outputs[0], b.inputs['Base Color'])
        t2 = n.nodes.new('ShaderNodeTexImage'); t2.image = bpy.data.images.load(normal); t2.image.colorspace_settings.name = 'Non-Color'
        nm = n.nodes.new('ShaderNodeNormalMap'); n.links.new(t2.outputs[0], nm.inputs['Color']); n.links.new(nm.outputs[0], b.inputs['Normal'])
    return m
def put(path, m, x, s, yaw):
    before = set(sc.objects); bpy.ops.import_scene.fbx(filepath=path)
    e = bpy.data.objects.new('root', None); sc.collection.objects.link(e)
    for o in set(sc.objects) - before - {e}:
        if o.type == 'MESH':
            for i in range(len(o.data.materials)): o.data.materials[i] = m
        if o.parent is None: o.parent = e
    e.location = (x, 0, 0); e.scale = (s,)*3; e.rotation_euler = (0, 0, math.radians(yaw))
put(M, mat('c', col=(.36,.35,.34,1)), -4.2, 1.1, -45)
put(f'{D}/Pillar_Tripo.fbx', mat('t', f'{D}/Pillar_Tripo_BaseColor.png', f'{D}/Pillar_Tripo_Normal.png'), 0, 2.5, -55)
put(f'{D}/Pillar_Varco.fbx', mat('v', f'{D}/Pillar_Varco_BaseColor.png', f'{D}/Pillar_Varco_Normal.png'), 3.2, 2.5, -55)
bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(mat('f', col=(.12,.12,.13,1)))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.5,.52,.56,1); w.node_tree.nodes['Background'].inputs[1].default_value = .6
l = bpy.data.lights.new('s', 'SUN'); l.energy = 3; l.angle = .05; lo = bpy.data.objects.new('s', l); lo.rotation_euler = (math.radians(45), 0, math.radians(-35)); sc.collection.objects.link(lo)
c = bpy.data.cameras.new('c'); c.sensor_fit = 'VERTICAL'; c.angle = math.radians(45); co = bpy.data.objects.new('c', c); sc.collection.objects.link(co); sc.camera = co
t = mathutils.Vector((-.6, 0, .9)); co.location = t + mathutils.Vector((0, -18*math.cos(math.radians(55)), 18*math.sin(math.radians(55)))); co.rotation_euler = (t - co.location).to_track_quat('-Z', 'Y').to_euler()
ids = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in ids else 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x, sc.render.resolution_y = 1600, 900; sc.render.filepath = out
bpy.ops.render.render(write_still=True); print('OUT ok')
