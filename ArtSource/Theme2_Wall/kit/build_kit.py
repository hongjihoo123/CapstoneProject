import sys; sys.path.insert(0, "C:/Users/hongj/CapstoneProject/ArtSource/Theme2_Wall/kit")
from common import *
from mathutils import noise as mn
import math, shutil
EXP = ROOT + "ArtSource/Theme2_Wall/kit/export/"
UNITY = ROOT + "Assets/Members/HJH/05.Data/Theme2/Wall/Kit/Models/"
os.makedirs(EXP, exist_ok=True); os.makedirs(UNITY, exist_ok=True)

S = 9.0
MASS = False
SPECS = [
 # name, src, sx, sy, sz, mirror, seed, mass, bend, sphere, size
 ("Cliff_Tall_A", "Wall_Slab_Tall", 1, 1, 1, False, 1, True, None, 0, S),
 ("Cliff_Tall_B", "Wall_Slab_Tall", 1.25, 1, 0.8, True, 2, True, None, 0, S),
 ("Cliff_Tall_Pillar", "Wall_Slab_Tall", 0.7, 1.2, 1.3, True, 3, True, None, 0, S),
 ("Cliff_Wide_A", "Wall_Panel_Wide", 1, 1, 1, False, 4, False, None, 0, S),
 ("Cliff_Wide_B", "Wall_Panel_Wide", 1.3, 1, 0.9, True, 5, False, None, 0, S),
 ("Cliff_Wide_Tall", "Wall_Panel_Wide", 0.8, 1.2, 1.5, False, 6, False, None, 0, S),
 ("Cliff_Lean_A", "Wall_Slab_Lean", 1, 1, 1, False, 7, False, None, 0, S),
 ("Cliff_Lean_B", "Wall_Slab_Lean", 1.15, 1, 1.2, True, 8, False, None, 0, S),
 ("Cliff_Corner_A", "Wall_Corner_Boulder", 1, 1, 1, False, 9, True, None, 0, S),
 ("Cliff_Corner_B", "Wall_Corner_Boulder", 1, 1, 0.85, True, 10, True, None, 0, S),
 ("Cliff_Bend_In_A", "Wall_Panel_Wide", 1, 1, 1.1, False, 11, False, ("in", 80), 0, S),
 ("Cliff_Bend_In_B", "Wall_Slab_Lean", 1, 1, 1.1, True, 12, False, ("in", 75), 0, S),
 ("Cliff_Bend_Out_A", "Wall_Panel_Wide", 1, 1, 1.1, True, 13, False, ("out", 80), 0, S),
 ("Cliff_Bend_Out_B", "Wall_Slab_Tall", 1, 1, 0.9, False, 14, True, ("out", 70), 0, S),
 ("Rock_Boulder_A", "Wall_Corner_Boulder", 1, 1, 0.9, False, 15, False, None, 0.65, 3.6),
 ("Rock_Boulder_B", "Wall_Slab_Lean", 1, 1.2, 1.5, True, 16, False, None, 0.6, 2.8),
 ("Rock_Small_A", "Wall_Panel_Wide", 1, 1.3, 1.3, False, 17, False, None, 0.7, 1.6),
 ("Rock_Small_B", "Wall_Slab_Tall", 1, 1.2, 0.8, True, 18, False, None, 0.7, 1.3),
]

def smooth(v, nbr_a, nbr_b, it, lam):
    n = len(v)
    for _ in range(it):
        acc = np.zeros_like(v); cnt = np.zeros(n)
        np.add.at(acc, nbr_a, v[nbr_b]); np.add.at(cnt, nbr_a, 1)
        np.add.at(acc, nbr_b, v[nbr_a]); np.add.at(cnt, nbr_b, 1)
        avg = acc / np.maximum(cnt, 1)[:, None]
        v = v + (avg - v) * lam
    return v

def pn(p, seed):
    return mn.noise(Vector((float(p[0]), float(p[1]), float(p[2]))) + Vector((seed * 7.3, seed * 3.1, seed * 5.9)))

def reverse(o):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:]); bm.to_mesh(o.data); bm.free()

def build(o, base, normals, ea, eb, spec):
    name, src, sx, sy, sz, mirror, seed, mass, bend, sphere, size = spec
    v = base.copy()
    v[:, 0] -= (v[:, 0].max() + v[:, 0].min()) / 2
    v[:, 1] -= (v[:, 1].max() + v[:, 1].min()) / 2
    v *= size
    v[:, 0] *= sx; v[:, 1] *= sy; v[:, 2] *= sz
    v = smooth(v, ea, eb, 2, 0.3)
    nrm = normals
    if mass and MASS:
        mnx, mxx = v[:, 0].min(), v[:, 0].max(); mxy = v[:, 1].max(); mny = v[:, 1].min(); mxz = v[:, 2].max()
        depth = mxy - mny
        band = 0.14 * depth
        for i in range(len(v)):
            w = (v[i, 1] - (mxy - band)) / band
            if w <= 0: continue
            w = min(1.0, w)
            u = (v[i, 0] - mnx) / (mxx - mnx); t = v[i, 2] / mxz
            f = (math.sin(math.pi * u)) ** 0.6 * min(1.0, (1 - t) * 3) ** 0.7 * min(1.0, t * 4 + 0.3)
            b = depth * 0.55 * (0.55 + 0.45 * pn(v[i] * 0.3, seed))
            v[i, 1] += b * w * f
    for i in range(len(v)):
        d = pn(v[i] * 0.22, seed) * 0.38 + pn(v[i] * 0.7, seed + 50) * 0.12
        v[i] += nrm[i] * d * (size / S if size < S else 1.0)
    if bend:
        mode, ang = bend
        w = v[:, 0].max() - v[:, 0].min()
        R = w / math.radians(ang)
        ymin, ymax = v[:, 1].min(), v[:, 1].max()
        out = v.copy()
        if mode == "in":
            r = R + (v[:, 1] - ymin); th = v[:, 0] / R
            out[:, 0] = r * np.sin(th); out[:, 1] = ymin - R + r * np.cos(th)
        else:
            yc = ymax + R; r = yc - v[:, 1]; th = v[:, 0] / (yc - ymin)
            out[:, 0] = r * np.sin(th); out[:, 1] = yc - r * np.cos(th)
        v = out
    if sphere:
        c = np.array([0, 0, (v[:, 2].max() + v[:, 2].min()) / 2])
        d = v - c; r = np.linalg.norm(d, axis=1) + 1e-6
        rm = r.mean()
        tgt = np.array([rm * (1 + 0.16 * pn(d[i] / rm * 1.3, seed)) for i in range(len(v))])
        nr = r + (tgt - r) * sphere
        v = c + d / r[:, None] * nr[:, None]
        v = smooth(v, ea, eb, 2, 0.35)
    v[:, 2] -= v[:, 2].min()
    if mirror: v[:, 0] *= -1
    return v

SRCS = {}
for spec in SPECS: SRCS.setdefault(spec[1], []).append(spec)
for src, specs in SRCS.items():
    o = load(src)
    base = verts(o)
    base[:, 0] = base[:, 0]
    nrm = np.empty(len(o.data.vertices) * 3, dtype=np.float32); o.data.vertex_normals.foreach_get('vector', nrm); nrm = nrm.reshape(-1, 3)
    e = np.empty(len(o.data.edges) * 2, dtype=np.int32); o.data.edges.foreach_get('vertices', e); e = e.reshape(-1, 2)
    for p in o.data.polygons: p.use_smooth = True
    for spec in specs:
        name = spec[0]
        v = build(o, base, nrm, e[:, 0], e[:, 1], spec)
        setverts(o, v); o.data.update()
        if spec[5]: reverse(o)
        o.data.calc_loop_triangles()
        o.name = name; o.data.name = name
        bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        path = EXP + name + ".fbx"
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', object_types={'MESH'}, add_leaf_bones=False, use_mesh_modifiers=False)
        shutil.copy(path, UNITY + name + ".fbx")
        print("KIT", name, "src", src, "size", (v.max(0) - v.min(0)).round(1))
        if spec[5]: reverse(o)
