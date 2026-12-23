# gslice.py <scan> <out.png> <axis x|y|z> <c1> <c2> <halfspan_mm> v1 v2 ...   : cross-sections in GUN space (mm). c1,c2 = centre of the two in-plane axes (mm).
# axis y: horizontal = x (gun right to the right), vertical = z (forward up).  axis z: horizontal = x, vertical = y.  axis x: horizontal = z, vertical = y.
import sys, numpy as np
from PIL import Image, ImageDraw
scan, out, ax = sys.argv[1], sys.argv[2], sys.argv[3]; c1, c2, half = float(sys.argv[4]), float(sys.argv[5]), float(sys.argv[6]); vs = [float(a) for a in sys.argv[7:]]
V = []; groups = {}; cur = None
for ln in open(scan + '/scan.obj'):
    if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
    elif ln.startswith('usemtl'): cur = ln.split()[1]; groups.setdefault(cur, [])
    elif ln.startswith('f '):
        idx = [int(t.split('/')[0]) - 1 for t in ln.split()[1:]]
        for k in range(1, len(idx) - 1): groups[cur].append((idx[0], idx[k], idx[k + 1]))
V = np.array(V); G = (V - np.array([-0.1215, -0.181, 0.391])) * 1000.0; G[:, 0] *= -1
col = {'artist_right': (0, 0, 0), 'hand_right': (235, 120, 0), 'hand_left': (30, 120, 255)}
k = {'x': 0, 'y': 1, 'z': 2}[ax]; a1, a2 = {'x': (2, 1), 'y': (0, 2), 'z': (0, 1)}[ax]
W = 560; S = W / (2 * half); img = Image.new('RGB', (W * len(vs), W), 'white')
for n, v0 in enumerate(vs):
    pan = Image.new('RGB', (W, W), 'white'); d = ImageDraw.Draw(pan); ox = 0; d.text((ox + 5, 5), '%s=%.0f mm' % (ax, v0), fill=(0, 0, 0))
    for g in range(-100, 101, 10):   # 10 mm grid
        for (p, q) in (((c1 + g, c2 - half), (c1 + g, c2 + half)), ((c1 - half, c2 + g), (c1 + half, c2 + g))):
            pass
    for m, T in groups.items():
        T = np.array(T); P = G[T]; s = P[:, :, k] - v0; hit = (s.min(1) < 0) & (s.max(1) > 0)
        for p, ss in zip(P[hit], s[hit]):
            pts = []
            for i, j in ((0, 1), (1, 2), (2, 0)):
                if ss[i] * ss[j] < 0: u = ss[i] / (ss[i] - ss[j]); pts.append(p[i] + u * (p[j] - p[i]))
            if len(pts) == 2:
                f = lambda q: (ox + W / 2 + (q[a1] - c1) * S, W / 2 - (q[a2] - c2) * S)
                d.line([f(pts[0]), f(pts[1])], fill=col.get(m, (0, 160, 0)), width=2)
    for g in range(-30, 31):
        u = W / 2 + g * 10 * S
        if 0 <= u < W: d.line([(u, 0), (u, 3)], fill=(150, 150, 150)); d.line([(0, u), (3, u)], fill=(150, 150, 150))
    d.line([(ox + 10, W - 12), (ox + 10 + 10 * S, W - 12)], fill=(200, 0, 0), width=3); d.text((ox + 14 + 10 * S, W - 18), '10 mm', fill=(200, 0, 0)); img.paste(pan, (n * W, 0)); ImageDraw.Draw(img).line([(n * W, 0), (n * W, W)], fill=(180, 180, 180))
img.save(out)
