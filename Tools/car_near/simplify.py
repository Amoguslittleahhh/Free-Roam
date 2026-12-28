# Makes the detail levels of the near cars from what CarNear.Export wrote (_work/near/*.bin -> *.out). Needs numpy and meshoptimizer (pip install meshoptimizer).
# Every level is allowed a stated error; what is only seen through the windows or from below may be coarser.
import sys, glob, struct, numpy as np, meshoptimizer as mo
import ctypes as C, meshoptimizer.simplifier as _s
_s.lib.meshopt_simplifyWithAttributes.argtypes = [C.c_void_p, C.c_void_p, C.c_size_t, C.c_void_p, C.c_size_t, C.c_size_t, C.c_void_p, C.c_size_t, C.c_void_p, C.c_size_t, C.c_void_p, C.c_size_t, C.c_float, C.c_uint, C.c_void_p]; _s.lib.meshopt_simplifyWithAttributes.restype = C.c_size_t   # (the package forgets to say so)
OUT = [0.0008, 0.0025, 0.006, 0.014]; IN = [0.005, 0.012, 0.030, 0.060]          # metres
WHEEL = [0.0008, 0.0022, 0.005, 0.011]; NORMAL = 0.012                            # NORMAL: metres of error for a normal turned by about one radian
OPT = mo.SIMPLIFY_ERROR_ABSOLUTE | mo.SIMPLIFY_PRUNE
def run(path):
    b = open(path, 'rb').read(); nv, nt, ns = struct.unpack_from('<3i', b); o = 12; clear = np.frombuffer(b, '<i4', ns, o); o += 4*ns; tex = np.frombuffer(b, '<i4', ns, o); o += 4*ns
    v = np.frombuffer(b, '<f4', nv*12, o).reshape(-1, 12); o += 48*nv; tri = np.frombuffer(b, '<i4', nt*3, o).reshape(-1, 3); o += 12*nt; sub = np.frombuffer(b, '<i4', nt, o); o += 4*nt; see = np.frombuffer(b, 'u1', nt, o)
    pos = np.round(v[:, :3]/5e-5).astype(np.int64); _, pid = np.unique(pos, axis=0, return_inverse=True); pid = pid.ravel()
    # a triangle too thin to be hit by a pixel, but with all corners on triangles that were, is seen, too
    cls = np.where(see & 1, 0, np.where(see & 2, 1, np.where(see & 4, 1, 2))); flat = (pid[tri[:, 0]] == pid[tri[:, 1]]) | (pid[tri[:, 1]] == pid[tri[:, 2]]) | (pid[tri[:, 0]] == pid[tri[:, 2]])
    for c in (0, 1):
        for _ in range(2):
            on = np.zeros(pid.max()+1, bool); on[pid[tri[cls == c]].ravel()] = True; cls = np.where((cls > c) & on[pid[tri]].all(1), c, cls)
    keep = (cls < 2) & ~flat; wheel = 'wheel' in path; levels = len(OUT); Vout, base, parts = [], 0, []; total = np.zeros(levels, int)
    for s in range(ns):
        lod = [[] for _ in range(levels)]
        for c in (0, 1):
            t = tri[keep & (sub == s) & (cls == c)]
            if not len(t): continue
            cols = [pos[:, :3], np.round(v[:, 3:6]*48).astype(np.int64)] + ([np.round(v[:, 10:12]*2048).astype(np.int64)] if tex[s] else []); ids = np.unique(t); key = np.concatenate([x[ids] for x in cols], 1); _, first, inv = np.unique(key, axis=0, return_index=True, return_inverse=True)
            back = np.zeros(nv, np.int64); back[ids] = inv.ravel(); vv = v[ids[first]].copy(); vv[:, :3] = np.round(vv[:, :3]/5e-5)*5e-5; idx = back[t].astype(np.uint32).ravel()
            p = np.ascontiguousarray(vv[:, :3]); at = np.ascontiguousarray(np.concatenate([vv[:, 3:6], vv[:, 10:12]], 1)); ext = max(float((p.max(0)-p.min(0)).max()), 1e-3); w = np.array([NORMAL/ext]*3 + ([0.02/ext]*2 if tex[s] else [0, 0]), np.float32); cur = idx
            for l in range(levels):
                if not len(cur): lod[l].append(np.zeros(0, np.int64)); continue
                e = (WHEEL if wheel else OUT)[l] if c == 0 else IN[l]; dst = np.zeros(len(cur), np.uint32); n = mo.simplify_with_attributes(dst, cur, p, at, w, target_index_count=0, target_error=e, options=OPT); cur = dst[:n].copy(); lod[l].append(cur.astype(np.int64)+base); total[l] += n//3
            Vout.append(vv); base += len(vv)
        lod = [np.concatenate(x) if x else np.zeros(0, np.int64) for x in lod]
        if len(lod[0]): parts.append((s, lod))
    V = np.concatenate(Vout); used = np.unique(np.concatenate([x for _, l in parts for x in l])); m = np.zeros(len(V), np.int64); m[used] = np.arange(len(used)); V = V[used]
    with open(path[:-4]+'.out', 'wb') as f:
        f.write(struct.pack('<3i', len(V), len(parts), levels)); f.write(V.astype('<f4').tobytes())
        for s, l in parts:
            f.write(struct.pack('<i', s)); 
            for x in l: f.write(struct.pack('<i', len(x))); f.write(m[x].astype('<i4').tobytes())
    print(path.replace('\\', '/').split('/')[-1], f'{nt//1000}k seen {int((cls==0).sum())//1000}k + {int((cls==1).sum())//1000}k ->', *[f'{x/1000:.1f}k' for x in total], 'corners', len(V), 'parts', ns, '->', len(parts), flush=True)
for f in sorted(glob.glob(sys.argv[1] if len(sys.argv) > 1 else '_work/near/*.bin')): run(f)
