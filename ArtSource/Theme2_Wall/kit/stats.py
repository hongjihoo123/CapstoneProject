import bpy, numpy as np, glob
for p in sorted(glob.glob("C:/Users/hongj/CapstoneProject/Assets/Members/HJH/05.Data/Theme2/Wall/Tripo/*/*_basecolor.jpg")):
    im = bpy.data.images.load(p)
    w,h = im.size
    a = np.empty(w*h*4, dtype=np.float32); im.pixels.foreach_get(a); a = a.reshape(-1,4)[:,:3]
    lum = a@np.array([.2126,.7152,.0722])
    print(p.split("/")[-1], w,h, "mean", a.mean(0).round(3), "lum mean/std", lum.mean().round(3), lum.std().round(3))
