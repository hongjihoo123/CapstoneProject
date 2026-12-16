import sys; sys.path.insert(0, "C:/Users/hongj/CapstoneProject/ArtSource/Theme2_Wall/kit")
from common import *
for n in NAMES:
    o = load(n); v = verts(o)
    mn, mx = v.min(0), v.max(0)
    print("MODEL", n, "min", mn.round(2), "max", mx.round(2), "verts", len(v))
    for ax in range(3):
        span = mx[ax] - mn[ax]
        lo = (v[:, ax] < mn[ax] + span * 0.01).sum(); hi = (v[:, ax] > mx[ax] - span * 0.01).sum()
        print("  axis", ax, "span", round(float(span), 2), "near-min", int(lo), "near-max", int(hi))
    bm = bmesh.new(); bm.from_mesh(o.data)
    seen = set(); isl = []
    for vt in bm.verts:
        if vt.index in seen: continue
        st = [vt]; seen.add(vt.index); cnt = 0; pts = []
        while st:
            c = st.pop(); cnt += 1; pts.append(c.co.copy())
            for e in c.link_edges:
                w = e.other_vert(c)
                if w.index not in seen: seen.add(w.index); st.append(w)
        isl.append((cnt, pts))
    isl.sort(key=lambda t: -t[0])
    print("  islands", len(isl), [t[0] for t in isl[:12]])
    bm.free()
