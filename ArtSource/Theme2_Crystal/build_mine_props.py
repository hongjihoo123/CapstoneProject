import os
src = os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_mine_uv.py")
exec(open(src, encoding="utf-8").read().split("objects = [")[0])


def rz(a):
    return Matrix.Rotation(a, 3, 'Z')


def ry(a):
    return Matrix.Rotation(a, 3, 'Y')


def fence(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for x, h, lean in ((-1.2, 0.62, 0.04), (0.05, 0.55, -0.09), (1.2, 0.64, 0.02)):
        box(m, rnd, (x, 0, h), (0.085, 0.085, h), "Wood", ry(lean))
        box(m, rnd, (x, 0, h * 1.75), (0.098, 0.098, 0.035), "Metal", ry(lean))
    box(m, rnd, (-0.55, 0.11, 0.92), (0.72, 0.032, 0.08), "Wood", ry(0.05))
    box(m, rnd, (-0.55, 0.11, 0.5), (0.72, 0.032, 0.075), "Wood", ry(-0.07))
    box(m, rnd, (0.65, 0.11, 0.86), (0.66, 0.032, 0.08), "Wood", ry(0.3))
    box(m, rnd, (0.6, 0.11, 0.45), (0.68, 0.032, 0.075), "Wood", ry(-0.03))
    box(m, rnd, (0.45, 0.42, 0.04), (0.55, 0.08, 0.03), "Wood", rz(0.5))
    return m.finish(name)


def crate(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    s = 0.42
    for i in range(4):
        t = -s + 0.105 + i * 0.21
        box(m, rnd, (t, -s + 0.02, s), (0.099, 0.022, s), "Wood")
        box(m, rnd, (t, s - 0.02, s), (0.099, 0.022, s), "Wood")
        box(m, rnd, (-s + 0.02, t, s), (0.022, 0.099, s), "Wood")
        box(m, rnd, (s - 0.02, t, s), (0.022, 0.099, s), "Wood")
        box(m, rnd, (0, t, s * 2), (s, 0.099, 0.022), "Wood")
    for x in (-s, s):
        for y in (-s, s):
            box(m, rnd, (x, y, s), (0.045, 0.045, s + 0.03), "Metal")
    for z in (0.04, s * 2 - 0.02):
        for y in (-s - 0.012, s + 0.012):
            box(m, rnd, (0, y, z), (s + 0.03, 0.016, 0.042), "Metal")
        for x in (-s - 0.012, s + 0.012):
            box(m, rnd, (x, 0, z), (0.016, s + 0.03, 0.042), "Metal")
    return m.finish(name)


def barrel(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    count = 14
    for i in range(count):
        a = i / count * math.tau
        for z, r, tip in ((0.25, 0.36, 1), (0.71, 0.36, -1)):
            turn = rz(a)
            box(m, rnd, turn @ Vector((r, 0, z)), (0.026, 0.083, 0.245), "Wood", turn @ ry(tip * 0.13), shade=0.85 + 0.25 * ((i * 7) % 5) / 5)
        for z, r in ((0.1, 0.375), (0.33, 0.4), (0.63, 0.4), (0.86, 0.375)):
            turn = rz(a)
            box(m, rnd, turn @ Vector((r, 0, z)), (0.016, r * 0.232, 0.032), "Metal", turn, shade=1.0)
    lid = [Vector((math.cos(s / count * math.tau) * 0.33, math.sin(s / count * math.tau) * 0.33, 0.9)) for s in range(count)]
    m.face(lid, "Wood", [(p.x, p.y) for p in lid], seed=0.4)
    ob = m.finish(name)
    for p in ob.data.polygons:
        if len(p.vertices) == count and p.normal.z < 0:
            p.flip()
    ob.data.update()
    return ob


def pile(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for i in range(150):
        r = abs(rnd.gauss(0, 0.45))
        a = rnd.uniform(0, math.tau)
        top = max(0.0, 0.62 - r * 0.6)
        s = rnd.uniform(0.07, 0.17)
        hull(m, rnd, (math.cos(a) * r, math.sin(a) * r * 0.75, rnd.uniform(0.3, 1.0) * top), (s, s * 0.85, s * 0.65), 9, yaw=rnd.uniform(0, math.tau), tilt=rnd.uniform(-0.6, 0.6))
    ob = m.finish(name)
    for c in ob.data.color_attributes[0].data:
        c.color = (c.color[0] * 0.55, c.color[1] * 0.55, c.color[2] * 0.55, 1)
    return ob


def pickaxe(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    lean = Matrix.Rotation(-0.3, 3, 'X')
    box(m, rnd, lean @ Vector((0, 0, 0.55)), (0.032, 0.032, 0.55), "Wood", lean)
    for side in (-1, 1):
        for k in range(3):
            turn = lean @ ry(side * (0.12 + k * 0.17))
            box(m, rnd, lean @ Vector((side * (0.08 + k * 0.13), 0, 1.08 - k * k * 0.022)), (0.08, 0.035 - k * 0.008, 0.042 - k * 0.01), "Metal", turn, shade=1.0)
    return m.finish(name)


def timber(name, seed):
    rnd = random.Random(seed)
    m = Mesh()
    for x, y, z, a in ((0, -0.2, 0.09, 0.03), (0.08, 0.02, 0.09, -0.04), (-0.05, 0.25, 0.09, 0.07), (0, -0.08, 0.27, -0.1), (0.1, 0.15, 0.27, 0.05), (-0.1, 0.05, 0.45, 0.35)):
        box(m, rnd, (x, y, z), (0.95 + rnd.uniform(-0.2, 0.2), 0.095, 0.085), "Wood", rz(a))
    for x in (-0.55, 0.55):
        box(m, rnd, (x, 0.02, 0.19), (0.03, 0.37, 0.19), "Metal")
    return m.finish(name)


for ob in (fence("Mine_Fence", 3), crate("Mine_Crate", 5), barrel("Mine_Barrel", 7), pile("Mine_OrePile", 9), pickaxe("Mine_Pickaxe", 11), timber("Mine_Timber", 13)):
    ob.data.validate()
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', colors_type='LINEAR')
    print("EXPORT", ob.name, [round(d, 2) for d in ob.dimensions], len(ob.data.polygons))
