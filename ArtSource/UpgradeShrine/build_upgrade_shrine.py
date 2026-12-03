import os, math

_SRC = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "HealShrine", "build_heal_shrine.py"), encoding="utf-8").read()
_helpers = _SRC.split("# ---------------- base ----------------")[0]
_mats = _SRC.split("# ---------------- materials ----------------")[1].split("MATS = {")[0]
exec(compile(_helpers, "heal_helpers", "exec"))
exec(compile(_mats, "heal_materials", "exec"))

random.seed(11)
ZERO = (0.0, 0.0)


def xz_plate(name, pts, y, thick, kind, bevel=0.0, shade=None):
    n = len(pts)
    front = [Vector((p[0], y, p[1])) for p in pts]
    back = [Vector((p[0], y + thick, p[1])) for p in pts]
    faces = [list(range(n)), list(range(2 * n - 1, n - 1, -1))]
    for i in range(n):
        j = (i + 1) % n
        faces.append([i, i + n, j + n, j])
    return new_obj(name, front + back, faces, kind, bevel, 0.0, shade)


def chevron(name, cx, y, z, w, h, t, kind="glow", shade=1.0, thick=0.04):
    pts = [(cx - w, z), (cx, z + h), (cx + w, z), (cx + w, z - t), (cx, z + h - t * 1.25), (cx - w, z - t)]
    return xz_plate(name, pts, y, thick, kind, 0.0, shade)


def arc_pts(center, radius, a0, a1, n, tilt_x=0.0, tilt_y=0.0):
    out = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        p = Vector((radius * math.cos(a), radius * math.sin(a), 0.0))
        p = Matrix.Rotation(tilt_x, 3, 'X') @ Matrix.Rotation(tilt_y, 3, 'Y') @ p
        out.append(Vector(center) + p)
    return out


def circle_in_xz(center, radius, a0, a1, n):
    cx, cy, cz = center
    out = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        out.append(Vector((cx + radius * math.cos(a), cy, cz + radius * math.sin(a))))
    return out


def base():
    prism("base_slab", ngon(1.95, 1.75, 10, rot=math.pi / 10), 0.0, 0.16, "dark", 0.97)
    for i in range(10):
        a = math.pi / 10 + 2 * math.pi * i / 10
        if abs(math.sin(a) + 1.0) < 0.25:
            continue
        block(f"rim_{i}", (1.72 * math.cos(a), 1.54 * math.sin(a), 0.27), (0.62, 0.44, 0.30), a + math.pi / 2, "stone", 0.88, 0.03, 0.012)
    prism("tier2", ngon(1.55, 1.38, 10, rot=math.pi / 10), 0.15, 0.40, "stone", 0.95)
    prism("tier2_gold", ngon(1.50, 1.33, 10, rot=math.pi / 10), 0.385, 0.41, "gold", 1.0, 0.006, 0.0)
    prism("tier3", ngon(1.12, 1.0, 10, rot=math.pi / 10), 0.40, 0.62, "stone", 0.95)


def stairs():
    n = 5
    for i in range(n):
        y0 = -1.62 + i * 0.12
        h = 0.082 * (i + 1)
        w = 0.52 - i * 0.02
        prism(f"step_{i}", [(-w, y0), (w, y0), (w, -0.95), (-w, -0.95)], max(0, h - 0.10), h, "stone", 0.99, 0.016, 0.004)
    for s in (-1, 1):
        block(f"stair_rail_{s}", (s * 0.66, -1.30, 0.22), (0.2, 0.9, 0.36), 0.0, "stone", 0.9, 0.03, 0.01)
        block(f"stair_rail_cap_{s}", (s * 0.66, -1.30, 0.42), (0.24, 0.94, 0.06), 0.0, "gold", 1.0, 0.008, 0.0)


def pedestal():
    prism("ped_foot", ngon(0.78, 0.78, 8, rot=math.pi / 8), 0.62, 0.86, "dark", 0.92)
    prism("ped_foot_gold", ngon(0.74, 0.74, 8, rot=math.pi / 8), 0.84, 0.88, "gold", 0.9, 0.006, 0.0)
    prism("ped_body", ngon(0.58, 0.58, 8, rot=math.pi / 8), 0.86, 1.46, "stone", 0.82, 0.03, 0.01)
    prism("ped_cap", ngon(0.74, 0.74, 8, rot=math.pi / 8), 1.46, 1.60, "stone", 0.94)
    prism("ped_cap_gold", ngon(0.76, 0.76, 8, rot=math.pi / 8), 1.58, 1.64, "gold", 0.92, 0.008, 0.0)
    prism("ped_socket", ngon(0.46, 0.46, 12), 1.64, 1.72, "dark", 0.9)
    prism("ped_socket_glow", ngon(0.38, 0.38, 12), 1.71, 1.745, "glow", 1.0, 0.0, 0.0, 0.9)
    yf = -0.50
    for k, dx in enumerate((-0.17, 0.0, 0.17)):
        block(f"ped_strip_{k}", (dx, yf, 1.18 + (0.05 if k == 1 else 0.0)), (0.045, 0.04, 0.52 + (0.1 if k == 1 else 0.0)), 0.0, "glow", 1.0, 0.0, 0.0)
    chevron("ped_chev_a", 0.0, -0.545, 1.34, 0.17, 0.12, 0.05, thick=0.03)
    chevron("ped_chev_b", 0.0, -0.545, 1.12, 0.17, 0.12, 0.05, thick=0.03)
    for i in range(8):
        a = math.pi / 8 + 2 * math.pi * i / 8
        block(f"ped_rib_{i}", (0.62 * math.cos(a), 0.62 * math.sin(a), 1.02), (0.09, 0.14, 0.34), a + math.pi / 2, "dark", 0.7, 0.01, 0.006)


def pillars():
    for s in (-1, 1):
        cx, cy = s * 1.22, 0.30
        z0, z1 = 0.40, 2.42
        k_top = 0.66
        prism(f"pillar_{s}", [(cx - 0.22, cy - 0.20), (cx + 0.22, cy - 0.20), (cx + 0.22, cy + 0.20), (cx - 0.22, cy + 0.20)], z0, z1, "stone", k_top, 0.03, 0.012)
        prism(f"pillar_cap_{s}", [(cx - 0.17, cy - 0.15), (cx + 0.17, cy - 0.15), (cx + 0.17, cy + 0.15), (cx - 0.17, cy + 0.15)], z1, z1 + 0.30, "stone", 0.12, 0.02, 0.008)
        prism(f"pillar_foot_{s}", [(cx - 0.31, cy - 0.28), (cx + 0.31, cy - 0.28), (cx + 0.31, cy + 0.28), (cx - 0.31, cy + 0.28)], 0.40, 0.66, "dark", 0.9, 0.03, 0.01)
        for zb in (0.98, 1.78):
            kk = 1 - (1 - k_top) * (zb - z0) / (z1 - z0)
            prism(f"pillar_band_{s}_{zb}", [(cx - 0.235 * kk, cy - 0.215 * kk), (cx + 0.235 * kk, cy - 0.215 * kk), (cx + 0.235 * kk, cy + 0.215 * kk), (cx - 0.235 * kk, cy + 0.215 * kk)], zb, zb + 0.07, "gold", 1.0, 0.006, 0.0)
        for j, zc in enumerate((1.22, 1.46)):
            kk = 1 - (1 - k_top) * (zc - z0) / (z1 - z0)
            yfront = cy - 0.20 * kk
            chevron(f"pillar_chev_{s}_{j}", cx, yfront - 0.022, zc, 0.14 * kk, 0.11, 0.045, thick=0.04)
        kk = 1 - (1 - k_top) * (2.0 - z0) / (z1 - z0)
        xz_plate(f"pillar_gem_{s}", [(cx, 1.95), (cx + 0.07, 2.04), (cx, 2.14), (cx - 0.07, 2.04)], cy - 0.20 * kk - 0.022, 0.04, "glow", 0.0, 1.0)
    for s in (-1, 1):
        block(f"side_rock_{s}", (s * 1.55, -0.30, 0.34), (0.40, 0.52, 0.34), -s * 0.2, "stone", 0.72, 0.04, 0.016)
        block(f"back_rock_{s}", (s * 0.85, 1.10, 0.30), (0.5, 0.42, 0.40), s * 0.4, "stone", 0.72, 0.04, 0.016)
        c = Vector((s * 1.52, -0.62, 0.50))
        crystal(f"base_cr_a_{s}", c, c + Vector((s * 0.04, 0, 0.42)), 0.085, 6, 0.62, rot=0.3)
        crystal(f"base_cr_b_{s}", c + Vector((-s * 0.14, 0.1, -0.02)), c + Vector((-s * 0.18, 0.1, 0.26)), 0.06, 5, 0.6, rot=0.9)


def backdrop():
    cz = 2.55
    yb = 0.75
    pts = circle_in_xz((0, yb, cz), 1.28, -70, 250, 14)
    tube("halo_outer", pts, 0.115, 6, "stone", 0.016, 0.006)
    glow_pts = circle_in_xz((0, yb - 0.09, cz), 1.28, -70, 250, 28)
    tube("halo_glow", glow_pts, 0.03, 5, "glow", 0.0, 0.0, 0.95)
    for k, a in enumerate((-70, 15, 90, 165, 250)):
        r = math.radians(a)
        c = Vector((1.28 * math.cos(r), yb - 0.04, cz + 1.28 * math.sin(r)))
        rot_pts = [Vector((c.x + 0.15 * math.cos(t), c.y - 0.04, c.z + 0.15 * math.sin(t))) for t in [2 * math.pi * q / 4 for q in range(4)]]
        xz_plate(f"halo_node_{k}", [(p.x, p.z) for p in rot_pts], c.y - 0.05, 0.18, "gold", 0.012)
    block("back_slab", (0, 1.12, 1.0), (0.9, 0.34, 1.1), 0.0, "stone", 0.72, 0.04, 0.014)
    block("back_slab_gold", (0, 1.12, 1.57), (0.8, 0.30, 0.05), 0.0, "gold", 1.0, 0.006, 0.0)


def heart():
    base_p = Vector((0, -0.08, 2.14))
    tip = Vector((0, -0.08, 3.30))
    crystal("heart", base_p, tip, 0.34, 6, 0.55, 0.26, rot=math.pi / 6 + 0.1)
    ob = PARTS[-1]
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=4, use_grid_fill=True)
    bm.to_mesh(ob.data)
    bm.free()
    col = ob.data.color_attributes["Col"]
    c = Vector((0, -0.08, 2.65))
    for poly in ob.data.polygons:
        n = poly.normal
        face = 0.58 - 0.46 * n.x + 0.22 * n.z
        for li in poly.loop_indices:
            v = ob.data.vertices[ob.data.loops[li].vertex_index].co
            r = math.hypot(v.x - c.x, (v.z - c.z) * 0.7)
            k = max(0.0, 1.0 - r / 0.34)
            val = max(0.2, min(1.0, face)) * (0.86 + 0.2 * (v.z - c.z)) + 0.95 * k ** 2.2
            col.data[li].color = (val, val, val, 1)


def orbit_rings():
    cz = 2.74
    specs = [(0.98, math.radians(72), 0.0, 0.07), (0.74, math.radians(-64), math.radians(28), 0.06)]
    for ri, (rad, tx, ty, tr) in enumerate(specs):
        for sgi in range(3):
            a0 = sgi * 120 + 8
            a1 = a0 + 96
            pts = arc_pts((0, -0.08, cz), rad, a0, a1, 8, tx, ty)
            tube(f"ring{ri}_seg{sgi}", pts, tr, 6, "stone", 0.012, 0.004)
            pa = arc_pts((0, -0.08, cz), rad, a1 - 4, a1 + 28, 3, tx, ty)
            tube(f"ring{ri}_link{sgi}", pa, tr * 0.55, 5, "gold", 0.0, 0.0)
            mid = arc_pts((0, -0.08, cz), rad, (a0 + a1) / 2 - 12, (a0 + a1) / 2 + 12, 3, tx, ty)
            tube(f"ring{ri}_gem{sgi}", mid, tr * 1.18, 6, "gold", 0.006, 0.0)
        pg = arc_pts((0, -0.08, cz), rad * 0.999, 0, 360, 36, tx, ty)
        tube(f"ring{ri}_glow", pg, tr * 0.22, 4, "glow", 0.0, 0.0, 0.9)


base()
stairs()
pedestal()
pillars()
backdrop()
heart()
orbit_rings()

MATS = {
    "stone": paint_material("US_Stone", lin(166, 167, 156), lin(142, 152, 148), lin(226, 226, 206), moss=0.85, cracks=0.55),
    "dark": paint_material("US_StoneDark", lin(98, 108, 102), lin(80, 94, 94), lin(158, 166, 150), moss=0.75, cracks=0.4),
    "gold": paint_material("US_Gold", lin(206, 158, 74), lin(176, 126, 56), lin(255, 226, 140), moss=0.0, rough=0.42, metal=0.35),
    "glow": glow_material("US_Glow", (lin(210, 92, 18), lin(255, 176, 52), lin(255, 238, 176)), 1.15),
}
for ob in PARTS:
    ob.data.materials.clear()
    ob.data.materials.append(MATS[ob["kind"]])


def join(name, kinds):
    obs = [o for o in scene.collection.objects if o.type == 'MESH' and o.get("kind") in kinds]
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


statue = join("Statue", {"stone", "dark", "gold"})
glow = join("Glow", {"glow"})
tris = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (statue, glow)}
print("TRIS", tris, "total", sum(tris.values()))
pts = [v.co for o in (statue, glow) for v in o.data.vertices]
print("BOUNDS", [round(min(p[i] for p in pts), 3) for i in range(3)], [round(max(p[i] for p in pts), 3) for i in range(3)])
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "UpgradeShrine.blend"))
