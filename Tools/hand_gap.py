# Offline gap histogram: hand vertices (GripShots/fix/hands.obj, gun space) vs the gun surface (GripShots/fix/surf.obj), per hand. usage: python Tools/hand_gap.py [rh|lh]
import sys, numpy as np
rng = np.random.default_rng(1)
V = np.array([[float(a) for a in l.split()[1:4]] for l in open('GripShots/fix/surf.obj') if l.startswith('v ')]).reshape(-1, 3, 3)
u = rng.random((len(V), 24, 2)); m = u.sum(2) > 1; u[m] = 1 - u[m]
P = (V[:, None, 0] + u[..., :1] * (V[:, None, 1] - V[:, None, 0]) + u[..., 1:] * (V[:, None, 2] - V[:, None, 0])).reshape(-1, 3)
cur = None; H = {'rh': [], 'lh': []}
for l in open('GripShots/fix/hands.obj'):
    if l.startswith('o '): cur = l.split()[1]
    elif l.startswith('v '): H[cur].append([float(a) for a in l.split()[1:4]])
for k in (sys.argv[1:] or ['rh', 'lh']):
    h = np.array(H[k]); d = np.empty(len(h))
    for i in range(0, len(h), 400): d[i:i + 400] = np.sqrt(((h[i:i + 400, None, :] - P[None]) ** 2).sum(2)).min(1)
    near = d < 0.03
    print(k, 'verts', len(h), 'within 30mm', near.sum(), '| <=1.5mm', (d <= .0015).sum(), '<=5mm', (d <= .005).sum(), '<=12mm', (d <= .012).sum())
