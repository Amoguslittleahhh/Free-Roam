# togun.py <rest scan> <scan> <out dir>: rewrites a scan taken in any rifle pose so that GripShots/gslice.py (gun-space slices) works on it. The rifle of <scan> is fitted rigidly to the rifle of <rest scan>.
import sys, os, numpy as np
def load(d):
    V = []; g = {}; cur = None; lines = open(d + '/scan.obj').read().split('\n')
    for ln in lines:
        if ln.startswith('v '): V.append([float(a) for a in ln.split()[1:4]])
        elif ln.startswith('usemtl'): cur = ln.split()[1]; g.setdefault(cur, set())
        elif ln.startswith('f '): g[cur].update(int(t.split('/')[0]) - 1 for t in ln.split()[1:])
    return np.array(V), g, lines
Va, ga, _ = load(sys.argv[1]); Vb, gb, lines = load(sys.argv[2])
ia = sorted(i for m, s in ga.items() if not m.startswith('hand_') for i in s); ib = sorted(i for m, s in gb.items() if not m.startswith('hand_') for i in s)
assert len(ia) == len(ib), (len(ia), len(ib)); A = Va[ia]; B = Vb[ib]; w = np.ones(len(A))
for it in range(6):   # robust rigid fit: moving parts (magazine, handle) drop out
    ca = (A * w[:, None]).sum(0) / w.sum(); cb = (B * w[:, None]).sum(0) / w.sum(); H = ((B - cb) * w[:, None]).T @ (A - ca); U, S, Vt = np.linalg.svd(H); D = np.diag([1, 1, np.sign(np.linalg.det(Vt.T @ U.T))]); R = Vt.T @ D @ U.T
    r = np.linalg.norm((B - cb) @ R.T + ca - A, axis=1); w = (r < max(0.002, np.percentile(r, 60))).astype(float)
print('fit: %d of %d gun verts within 2 mm, median %.2f mm' % ((r < 0.002).sum(), len(r), np.median(r) * 1000))
Vn = (Vb - cb) @ R.T + ca; os.makedirs(sys.argv[3], exist_ok=True); k = 0; out = []
for ln in lines:
    if ln.startswith('v '): out.append('v %.6f %.6f %.6f' % tuple(Vn[k])); k += 1
    else: out.append(ln)
open(sys.argv[3] + '/scan.obj', 'w').write('\n'.join(out))
