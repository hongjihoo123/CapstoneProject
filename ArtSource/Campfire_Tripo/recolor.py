import bpy, numpy as np, os
SRC = r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/raw/fbx/tripo_convert_c69d39df-f7f4-4765-8e62-6c642f2eeb89.fbm/72f67e79-e20e-4136-a4df-f6aa0a10c6ec_"
OUT = r"C:/Users/hongj/CapstoneProject/ArtSource/Campfire_Tripo/out/"
os.makedirs(OUT, exist_ok=True)
img = bpy.data.images.load(SRC + "basecolor.jpg")
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
rgb = px[..., :3]
mx = rgb.max(-1); mn = rgb.min(-1); d = mx - mn + 1e-6
sat = d / (mx + 1e-6)
r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
def ss(a, b_, x): t = np.clip((x - a) / (b_ - a), 0, 1); return t * t * (3 - 2 * t)
mask = ss(0.35, 0.55, sat) * (1 - ss(38, 50, hue)) * (1 - ss(-1, 0, -hue))
mask *= ss(0.18, 0.3, mx)
lum = rgb @ np.array([0.3, 0.55, 0.15], dtype=np.float32)
ln = np.clip((lum - 0.18) / 0.35, 0, 1)[..., None]
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
blot = (np.sin(xx * 0.021 + np.sin(yy * 0.013) * 3) * np.sin(yy * 0.017 + np.cos(xx * 0.011) * 2)) * 0.5 + 0.5
ln = np.clip(ln * 0.8 + blot[..., None] * 0.25 - 0.05, 0, 1)
dark = np.array([0.13, 0.075, 0.045], dtype=np.float32)
light = np.array([0.50, 0.33, 0.19], dtype=np.float32)
bark = dark + (light - dark) * ln
m = mask[..., None]
rgb2 = rgb * (1 - m) + bark * m
px[..., :3] = rgb2
img.pixels[:] = px.ravel()
img.filepath_raw = OUT + "Campfire_BaseColor.png"; img.file_format = 'PNG'; img.save()
np.save(OUT + "_mask_ratio.npy", np.array([mask.mean()]))
print("MASK", float(mask.mean()))
