import sys; sys.path.insert(0, "C:/Users/hongj/CapstoneProject/ArtSource/Theme2_Wall/kit")
from common import *
import shutil
OUT = ROOT + "Assets/Members/HJH/05.Data/Theme2/Wall/Kit/Textures/"
os.makedirs(OUT, exist_ok=True)
stops = np.array([0.0, 0.3, 0.7, 1.0], dtype=np.float32)
cols = np.array([[0.065, 0.06, 0.095], [0.34, 0.325, 0.395], [0.66, 0.64, 0.72], [0.86, 0.84, 0.91]], dtype=np.float32)
W = np.array([.2126, .7152, .0722], dtype=np.float32)
for n in NAMES:
    p = glob.glob(SRC + n + "/*.fbm/" + n + "_basecolor.jpg")[0]
    im = bpy.data.images.load(p)
    w, h = im.size
    a = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(a); a = a.reshape(-1, 4)
    rgb = a[:, :3]
    lum = rgb @ W
    t = np.clip((lum - lum.mean()) / lum.std() * 0.17 + 0.30, 0, 1)
    out = np.stack([np.interp(t, stops, cols[:, c]) for c in range(3)], 1)
    chroma = (rgb - lum[:, None]) * 0.12
    out = np.clip(out + chroma, 0, 1)
    res = np.concatenate([out, np.ones((len(out), 1))], 1).astype(np.float32)
    ni = bpy.data.images.new(n + "_u", w, h)
    ni.pixels.foreach_set(res.ravel()); 
    ni.file_format = 'JPEG'
    bpy.context.scene.render.image_settings.file_format = 'JPEG'
    bpy.context.scene.render.image_settings.quality = 92
    ni.filepath_raw = OUT + n + "_basecolor.jpg"
    ni.save()
    shutil.copy(glob.glob(SRC + n + "/*.fbm/" + n + "_normal.jpg")[0], OUT + n + "_normal.jpg")
    print("TEX", n, "ok", lum.mean(), lum.std())
