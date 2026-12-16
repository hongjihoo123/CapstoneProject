import bpy, bmesh, numpy as np, glob, os
from mathutils import Vector
ROOT = "C:/Users/hongj/CapstoneProject/"
SRC = ROOT + "ArtSource/Theme2_Wall/tripo/"
NAMES = ["Wall_Panel_Wide", "Wall_Slab_Lean", "Wall_Slab_Tall", "Wall_Corner_Boulder"]

def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def load(name):
    clear()
    f = glob.glob(SRC + name + "/tripo_convert_*.fbx")[0]
    bpy.ops.import_scene.fbx(filepath=f)
    objs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o

def verts(o):
    a = np.empty(len(o.data.vertices) * 3, dtype=np.float32)
    o.data.vertices.foreach_get('co', a)
    return a.reshape(-1, 3)

def setverts(o, v):
    o.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); o.data.update()
