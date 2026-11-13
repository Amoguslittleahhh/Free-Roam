# Horizontal slice (plane y=y0) of the SAR-21 CAD in gun space; draws x (right) horizontal, z (forward) up. usage: python Tools/grip_hslice.py y0_mm out.png [marks "x,z,label;..." in mm]
import json, sys, numpy as np
from PIL import Image, ImageDraw
y0 = float(sys.argv[1]) / 1000.0; out = sys.argv[2]
marks = [m.split(',') for m in sys.argv[3].split(';')] if len(sys.argv) > 3 and sys.argv[3] else []
import os
src = os.environ.get('SURF', 'GripShots/fix/surf.obj')
V = np.array([[float(a) for a in l.split()[1:4]] for l in open(src) if l.startswith('v ')]); T = V.reshape(-1, 3, 3)
if os.environ.get('MAG'):   # add the magazine (mag-local obj, pivot offset in gun space)
    M = np.array([[float(a) for a in l.split()[1:4]] for l in open('GripShots/fix/magSurf.obj') if l.startswith('v ')]) + np.array([0, 0.009, -0.179]); T = np.concatenate([T, M.reshape(-1, 3, 3)])
x0, x1, z0, z1 = -90, 90, -230, 60; S = 4
W = (x1 - x0) * S; H = (z1 - z0) * S
im = Image.new('RGB', (W, H), (255, 255, 255)); dr = ImageDraw.Draw(im)
def px(x, z): return ((x * 1000 - x0) * S, (z1 - z * 1000) * S)
for t in T:
    ys = t[:, 1] - y0; pts = []
    for i in range(3):
        a, b = t[i], t[(i + 1) % 3]; da, db = ys[i], ys[(i + 1) % 3]
        if da * db < 0:
            k = da / (da - db); p = a + (b - a) * k; pts.append((p[0], p[2]))
    if len(pts) == 2: dr.line([px(*pts[0]), px(*pts[1])], fill=(0, 0, 0), width=1)
for x, z, l in marks:
    p = px(float(x) / 1000, float(z) / 1000); dr.ellipse([p[0] - 6, p[1] - 6, p[0] + 6, p[1] + 6], outline=(220, 0, 0), width=2); dr.text((p[0] + 8, p[1] - 6), l, fill=(220, 0, 0))
for gx in range(-80, 90, 20): dr.text(px(gx / 1000, 0.055), str(gx), fill=(0, 0, 200))
for gz in range(-220, 60, 20): dr.text((2, px(0, gz / 1000)[1]), str(gz), fill=(0, 0, 200))
hv = os.environ.get('HANDS')
if hv:
    cur = None; pts = {'rh': [], 'lh': []}
    for l in open(hv):
        if l.startswith('o '): cur = l.split()[1]
        elif l.startswith('v '): a = l.split(); pts[cur].append((float(a[1]), float(a[2]), float(a[3])))
    for k, col in (('rh', (255, 140, 0)), ('lh', (40, 120, 255))):
        for x, y, z in pts[k]:
            if abs(y - y0) < 0.003: p = px(x, z); dr.ellipse([p[0] - 2, p[1] - 2, p[0] + 2, p[1] + 2], fill=col)
im.save(out)
