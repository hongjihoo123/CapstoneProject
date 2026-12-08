import bpy, sys, glob, os
from mathutils import Vector, Matrix

root, knight_tex, out_dir = sys.argv[sys.argv.index("--") + 1:]
axe_fbx = glob.glob(os.path.join(root, "Axe", "*.fbx"))[0]
LENGTH, GRIP = 0.85, 0.24


def load_axe():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=axe_fbx)
    new = [o for o in bpy.data.objects if o not in before]
    axe = next(o for o in new if o.type == "MESH")
    world = axe.matrix_world.copy()
    axe.parent = None
    axe.data.transform(world)
    axe.matrix_world = Matrix()
    for o in new:
        if o != axe:
            bpy.data.objects.remove(o, do_unlink=True)
    pts = [v.co.copy() for v in axe.data.vertices]
    lo = Vector(min(p[i] for p in pts) for i in range(3))
    hi = Vector(max(p[i] for p in pts) for i in range(3))
    ext = hi - lo
    order = sorted(range(3), key=lambda i: -ext[i])
    long, wide, thin = order

    def spread(a, b):
        part = [p[wide] for p in pts if a <= (p[long] - lo[long]) / ext[long] <= b]
        return max(part) - min(part) if part else 0

    head_sign = 1 if spread(0.65, 1.0) >= spread(0.0, 0.35) else -1
    up = Vector((0, 0, 0)); up[long] = head_sign
    blade = Vector((0, 0, 0)); blade[wide] = 1
    bottom = lo[long] if head_sign > 0 else hi[long]
    handle = [p for p in pts if 0.1 <= abs(p[long] - bottom) / ext[long] <= 0.4]
    grip = Vector((0, 0, 0))
    for i in (wide, thin):
        grip[i] = (min(p[i] for p in handle) + max(p[i] for p in handle)) / 2
    grip[long] = bottom + head_sign * ext[long] * GRIP
    basis = Matrix((blade, up.cross(blade), up)).transposed()
    axe.data.transform(Matrix.Scale(LENGTH / ext[long], 4) @ basis.transposed().to_4x4() @ Matrix.Translation(-grip))
    return axe


def attach(arm, side, axe):
    mw = arm.matrix_world
    head = lambda n: mw @ arm.data.bones[f"mixamorig:{side}Hand{n}"].head_local
    wrist, middle = head(""), head("Middle1")
    up = (head("Index1") - head("Pinky1")).normalized()
    blade = (middle - wrist)
    blade = (blade - up * blade.dot(up)).normalized()
    side_axis = up.cross(blade)
    palm_normal = (middle - wrist).cross(up).normalized() * (1 if side == "Right" else -1)
    if palm_normal.z > 0:
        palm_normal = -palm_normal
    centre = wrist.lerp(middle, 0.85) + palm_normal * 0.025
    target = Matrix.Translation(centre) @ Matrix((blade, side_axis, up)).transposed().to_4x4()
    axe.name = f"Axe_{side}"
    axe.parent = arm
    axe.parent_type = "BONE"
    axe.parent_bone = f"mixamorig:{side}Hand"
    bpy.context.view_layer.update()
    axe.matrix_world = target


def build(clip):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(root, "Mixamo", clip + ".fbx"))
    scene = bpy.context.scene
    arm = next(o for o in scene.objects if o.type == "ARMATURE")
    body = next(o for o in scene.objects if o.type == "MESH")
    mat = bpy.data.materials.new("knight")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(knight_tex)
    mat.node_tree.links.new(tex.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    mat.node_tree.nodes.active = tex
    body.data.materials.clear()
    body.data.materials.append(mat)
    arm.data.pose_position = "REST"
    bpy.context.view_layer.update()
    for side in ("Right", "Left"):
        attach(arm, side, load_axe())
    arm.data.pose_position = "POSE"
    return scene, arm


def render(scene, arm, name, frame_ratio):
    action = arm.animation_data.action if arm.animation_data else None
    if action:
        a, b = action.frame_range
        scene.frame_set(int(a + (b - a) * frame_ratio))
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.resolution_x = scene.render.resolution_y = 600
    cam = bpy.data.cameras.new("c")
    cam.type = "ORTHO"
    cam.ortho_scale = 3.2
    co = bpy.data.objects.new("c", cam)
    scene.collection.objects.link(co)
    scene.camera = co
    hips = arm.matrix_world @ arm.pose.bones["mixamorig:Hips"].head
    d = Vector((0.55, -1, 0.5)).normalized()
    co.location = Vector((hips.x, hips.y, 0.95)) + d * 10
    co.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(out_dir, name + ".png")
    bpy.ops.render.render(write_still=True)


for clip, ratio in (("Knight_TPose", 0), ("Idle", 0.2), ("Attack1", 0.45), ("Attack3", 0.45)):
    scene, arm = build(clip)
    render(scene, arm, clip, ratio)
    print("INFO rendered", clip)
