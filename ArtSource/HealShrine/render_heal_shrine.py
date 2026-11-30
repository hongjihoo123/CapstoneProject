import bpy, math, os, sys
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "renders")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
views = args[0].split(",") if args else ["front", "left45", "right45", "side", "back", "game"]
samples = int(args[1]) if len(args) > 1 else 64
res = float(args[2]) if len(args) > 2 else 1.0

bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "HealShrine.blend"))
scene = bpy.context.scene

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
            print("DEVICE", kind)
            break
    except Exception as e:
        print(e)
scene.cycles.samples = samples
scene.cycles.use_denoising = True
scene.view_settings.view_transform = 'Standard'
scene.render.film_transparent = True

world = bpy.data.worlds.new("w")
scene.world = world
world.use_nodes = True
bg = world.node_tree.nodes['Background']
bg.inputs['Color'].default_value = (0.30, 0.38, 0.55, 1)
bg.inputs['Strength'].default_value = 0.75


def sun(name, direction, energy, color, angle=8):
    l = bpy.data.lights.new(name, 'SUN')
    l.energy = energy
    l.color = color
    l.angle = math.radians(angle)
    o = bpy.data.objects.new(name, l)
    scene.collection.objects.link(o)
    o.rotation_euler = Vector(direction).normalized().to_track_quat('Z', 'Y').to_euler()


sun("key", (-0.55, -0.6, 0.65), 3.4, (1.0, 0.95, 0.85))
sun("fill", (0.8, -0.4, 0.2), 0.9, (0.75, 0.85, 1.0), 30)
sun("rim", (0.4, 0.8, 0.5), 2.2, (0.65, 0.8, 1.0))


def point(pos, energy, color, radius=0.15):
    l = bpy.data.lights.new("p", 'POINT')
    l.energy = energy
    l.color = color
    l.shadow_soft_size = radius
    o = bpy.data.objects.new("p", l)
    scene.collection.objects.link(o)
    o.location = pos


point((-0.03, -1.02, 2.28), 9, (0.55, 1.0, 0.3))
point((0.0, -0.2, 2.62), 3, (0.55, 1.0, 0.3))

cam = bpy.data.cameras.new("cam")
cam.type = 'ORTHO'
co = bpy.data.objects.new("cam", cam)
scene.collection.objects.link(co)
scene.camera = co

scene.use_nodes = True
nt = scene.node_tree
nt.nodes.clear()
rl = nt.nodes.new('CompositorNodeRLayers')
glare = nt.nodes.new('CompositorNodeGlare')
glare.glare_type = 'BLOOM'
glare.quality = 'HIGH'
glare.inputs['Threshold'].default_value = 0.72
glare.inputs['Strength'].default_value = 0.28
glare.inputs['Size'].default_value = 0.5
bgc = nt.nodes.new('CompositorNodeRGB')


def lin(v):
    v /= 255.0
    return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4


bgc.outputs[0].default_value = (lin(17), lin(21), lin(35), 1)
over = nt.nodes.new('CompositorNodeAlphaOver')
comp = nt.nodes.new('CompositorNodeComposite')
nt.links.new(bgc.outputs[0], over.inputs[1])
nt.links.new(rl.outputs['Image'], over.inputs[2])
nt.links.new(over.outputs[0], glare.inputs['Image'])
nt.links.new(glare.outputs['Image'], comp.inputs['Image'])

W, H = 1215, 1295
E = 12.0
VIEWS = {
    "front": (0, E), "left45": (-45, E), "right45": (45, E), "side": (90, E), "back": (180, E),
    "back45": (145, E), "game": (0, 48), "game45": (40, 48),
}
for name in views:
    az, el = VIEWS[name]
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    quat = d.to_track_quat('Z', 'Y')
    up = quat @ Vector((0, 1, 0))
    if name == "front":
        sv = (1153 - H / 2) / 300.0
        center = Vector(((W / 2 - 600) / 300.0, 0, sv / math.cos(e)))
        cam.ortho_scale = H / 300.0
    else:
        center = Vector((0, 0, 1.80))
        cam.ortho_scale = 4.45
    co.location = center + d * 20
    co.rotation_euler = quat.to_euler()
    scene.render.resolution_x = int(W * res)
    scene.render.resolution_y = int(H * res)
    scene.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("RENDERED", scene.render.filepath)
