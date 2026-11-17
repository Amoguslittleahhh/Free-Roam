# straight_thumb.py <scan> [radius_mm]: directions (gun mm) in which a straight firing thumb from its base touches the real gun mesh with its far half and cuts nothing
import sys, numpy as np
class cKDTree:
    def __init__(self, P): self.P = P.astype(np.float32)
    def query(self, Q):
        Q = Q.astype(np.float32); out = np.empty(len(Q), np.float32)
        for i in range(0, len(Q), 256):
            q = Q[i:i + 256]; d2 = (q * q).sum(1)[:, None] - 2 * q @ self.P.T + (self.P * self.P).sum(1)[None]; out[i:i + 256] = np.sqrt(np.maximum(d2.min(1), 0))
        return out, None
scan = sys.argv[1]; R = float(sys.argv[2]) if len(sys.argv) > 2 else 9.0
V = []; groups = {}; cur = None
for ln in open(scan + '/scan.obj'):
    if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
    elif ln.startswith('usemtl'): cur = ln.split()[1]; groups.setdefault(cur, [])
    elif ln.startswith('f '):
        idx = [int(t.split('/')[0]) - 1 for t in ln.split()[1:]]
        for k in range(1, len(idx) - 1): groups[cur].append((idx[0], idx[k], idx[k + 1]))
V = np.array(V); G = (V - np.array([-0.1215, -0.181, 0.391])) * 1000.0; G[:, 0] *= -1
print({m: len(t) for m, t in groups.items()})
def sample(T, step=2.5):
    T = np.array(T); P = G[T]; out = [P.reshape(-1, 3)]
    a, b, c = P[:, 0], P[:, 1], P[:, 2]; area = 0.5 * np.linalg.norm(np.cross(b - a, c - a), axis=1); n = np.minimum((area / (step * step)).astype(int), 4000)
    rng = np.random.default_rng(1)
    for i in np.nonzero(n > 0)[0]:
        u = rng.random((n[i], 2)); f = u.sum(1) > 1; u[f] = 1 - u[f]; out.append(a[i] + u[:, :1] * (b[i] - a[i]) + u[:, 1:] * (c[i] - a[i]))
    return np.vstack(out)
gun = np.vstack([sample(t) for m, t in groups.items() if not m.startswith('hand_')]); near = gun[(np.abs(gun[:, 0]) < 150) & (gun[:, 1] > -160) & (gun[:, 1] < 120) & (gun[:, 2] > -260) & (gun[:, 2] < 60)]
B0 = np.array([29.0, -30.0, -124.0]); near = near[np.linalg.norm(near - B0, axis=1) < 125]; print('gun pts', len(near)); kt = cKDTree(near); B = np.array([29.0, -30.0, -124.0]); K = np.array([-12.0, -9.0, -91.0]); E = np.array([-41.0, 5.0, -61.0])
hand = sample(groups['hand_right'], 3.0)
def seg_d(p, a, b):
    ab = b - a; t = np.clip(((p - a) @ ab) / (ab @ ab), 0, 1); return np.linalg.norm(p - (a + t[:, None] * ab), axis=1)
hand = hand[(seg_d(hand, B, K) > 16) & (seg_d(hand, K, E + (E - K) * 0.3) > 16)]; hand = hand[np.linalg.norm(hand - B, axis=1) < 125]; kh = cKDTree(hand)   # the rest of the hand without the thumb
L = 101.0; ts = np.arange(22.0, L + 0.1, 3.0); res = []
D = np.array([[np.sin(np.radians(th)) * np.cos(np.radians(ph)), np.cos(np.radians(th)), np.sin(np.radians(th)) * np.sin(np.radians(ph))] for th in np.arange(4, 180, 4) for ph in np.arange(0, 360, 4)])
D = D[D[:, 0] < 0.2]; AP = (B + ts[None, :, None] * D[:, None, :]).reshape(-1, 3); DG = kt.query(AP)[0].reshape(len(D), -1); DH = kh.query(AP)[0].reshape(len(D), -1)
for d, dg, dhh in zip(D, DG, DH):
    if True:
        dh = dhh[ts > 45]
        pen = max(0.0, R - dg.min()); hp = max(0.0, R - dh.min()); tip = dg[ts > 70].min() - R; mid = dg[ts > 40].mean() - R
        res.append((pen, hp, tip, mid, d))
ok = [r for r in res if r[0] < 1.5 and r[1] < 1.0]; print('clear directions', len(ok), 'of', len(res))
ok.sort(key=lambda r: max(r[2], 0) * 3 + r[3])
for r in ok[:14]: print('pen %.1f hand %.1f tipgap %.1f midgap %.1f dir %s knuckle %s pad %s' % (r[0], r[1], r[2], r[3], np.round(r[4], 2), np.round(B + 57 * r[4]), np.round(B + 97 * r[4])))
print('--- pad on or left of the centre line')
for lim in (-5, 5, 12):
    o2 = [r for r in ok if (B + 97 * r[4])[0] < lim]; print('pad x <', lim, ':', len(o2))
    for r in o2[:6]: print('  pen %.1f tipgap %.1f midgap %.1f dir %s knuckle %s pad %s' % (r[0], r[2], r[3], np.round(r[4], 2), np.round(B + 57 * r[4]), np.round(B + 97 * r[4])))
print('--- least-bad wrap directions (pad x < -5), any penetration')
o3 = [r for r in res if (B + 97 * r[4])[0] < -5 and r[1] < 1.0]; o3.sort(key=lambda r: r[0] * 3 + max(r[2], 0) * 3 + r[3])
for r in o3[:8]: print('  pen %.1f tipgap %.1f midgap %.1f dir %s knuckle %s pad %s' % (r[0], r[2], r[3], np.round(r[4], 2), np.round(B + 57 * r[4]), np.round(B + 97 * r[4])))
