# Slice the SAR-21 CAD (gun space, metres, x right, y up, z forward) with a plane x=x0 and draw the y-z outline.
# usage: python Tools/grip_section.py x0_mm out.png [z0 z1 y0 y1 in mm]
import json, sys, numpy as np
from PIL import Image
x0 = float(sys.argv[1]) / 1000.0
out = sys.argv[2]
z0, z1, y0, y1 = (float(a) for a in sys.argv[3:7]) if len(sys.argv) >= 7 else (-250, 60, -110, 140)
d = json.load(open('Assets/Resources/Guns/sar21_split.json'))
tris = []
for p in d['parts']:
    v = np.array(p['v'], np.float64).reshape(-1, 3)
    tris.append(v.reshape(-1, 3, 3))
T = np.concatenate(tris)
S = 1.0  # mm per px
W = int((z1 - z0) / S); H = int((y1 - y0) / S)
img = np.full((H, W), 255, np.uint8)
# triangle / plane intersection -> segments, rasterised
for t in T:
    s = t[:, 0] - x0
    if s.min() > 0 or s.max() < 0: continue
    pts = []
    for a, b in ((0, 1), (1, 2), (2, 0)):
        if s[a] * s[b] < 0:
            u = s[a] / (s[a] - s[b]); pts.append(t[a] + u * (t[b] - t[a]))
        elif s[a] == 0: pts.append(t[a])
    if len(pts) >= 2:
        p, q = pts[0], pts[1]
        n = int(max(2, np.hypot(q[2] - p[2], q[1] - p[1]) * 1000 / S * 2))
        for k in range(n + 1):
            f = k / n; z = (p[2] + f * (q[2] - p[2])) * 1000; y = (p[1] + f * (q[1] - p[1])) * 1000
            ix = int((z - z0) / S); iy = int((y1 - y) / S)
            if 0 <= ix < W and 0 <= iy < H: img[iy, ix] = 0
Image.fromarray(img).resize((W * 3, H * 3), Image.NEAREST).save(out)
np.save(out.replace('.png', '.npy'), img)
print('saved', out, W, H)
