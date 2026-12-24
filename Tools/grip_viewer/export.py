"""Writes grips.json for the grip editor (index.html): the player's two hands as a rig, every gun, and every fitted hold as angles.
    python Tools/grip_viewer/export.py [--ref FILE]      from the project folder
--ref also writes the posed vertices from the fits, which check.js compares with the page's own kinematics.

grips.json is one array with a record per line: first the hands, then one record per gun.
Lengths of guns are whole tenths of a millimetre; everything else is in metres and degrees, in gun space (x right, y up, z to the muzzle, left-handed as in Unity)."""
import sys, os
sys.path.insert(0, '_work/grip')
from fit6 import *
import fit6
torch.set_num_threads(4)

BODY = 'Remy'
GUNS = [('sar21', 'SAR-21'), ('m16a4', 'M16A4'), ('ak47', 'AK'), ('mp5', 'UMP'), ('p90', 'P90'), ('r870', 'R870'), ('awm', 'AWM'), ('glock17', 'Glock 17')]
STATIONS = [('mag', 'Magazine'), ('rack', 'Cocking'), ('bolt', 'Bolt'), ('catch', 'Bolt catch'), ('shell', 'Shell'), ('push', 'Palm drives it home')]
OUT = 'Tools/grip_viewer/grips.json'
fl = lambda a, n: [round(float(x), n) + 0. for x in np.asarray(a, float).reshape(-1)]

def euler3(D, e1, e2, e3):
    """a, b, c (degrees) with D = rod(e1 a) rod(e2 b) rod(e3 c), for three axes at right angles"""
    E = np.stack([e1, e2, e3], 1); sg = np.sign(np.linalg.det(E)); d = E.T @ D @ E
    b = math.asin(np.clip(d[0, 2], -1, 1)); a = math.atan2(-d[1, 2], d[2, 2]); c = math.atan2(-d[0, 1], d[0, 0])
    return [sg * math.degrees(x) for x in (a, b, c)]

def angles(h, fing):
    """the 15 bends, 4 spreads and 2 thumb angles behind the 15 rotations the game uses; and the largest part that does not fit them (degrees)"""
    ang, sp, cmc, rest = np.zeros(15), np.zeros(4), np.zeros(2), 0.; angles.tip = np.zeros(10)   # tip: turn of the nail (5) and lean to the side (5)
    un = lambda v: v / np.linalg.norm(v)
    for k in range(15):
        D = h.L[h.hb[k]][:3, :3].T @ np.asarray(fing[k], float); f = un(h.fl[k])
        if k == 0: cmc[0], cmc[1], ang[0] = euler3(D, un(h.sp[0]), un(h.thd), f)
        elif k % 3 == 0:
            s = un(h.sp[k // 3]); sp[k // 3 - 1], r, ang[k] = euler3(D, s, np.cross(f, s), f); rest = max(rest, abs(r))
        elif k % 3 == 2: e, s = nail(h, k // 3); angles.tip[k // 3], angles.tip[k // 3 + 5], ang[k] = euler3(D, e, s, f)
        else:
            s = np.cross(f, un(np.eye(3)[np.argmin(abs(f))] - f * f[np.argmin(abs(f))])); s = un(s); a, b, ang[k] = euler3(D, s, np.cross(f, s), f); rest = max(rest, abs(a), abs(b))
    return ang, sp, cmc, rest

def nail(h, f):
    """axes of a fingertip in its own space: along it, and across (lean to the side)"""
    a = h.fl[f * 3 + 2] / np.linalg.norm(h.fl[f * 3 + 2]); d = h.L[h.par.index(h.hb[f * 3 + 2])][:3, 3]; e = d - a * (d @ a); e = e / np.linalg.norm(e); return e, np.cross(e, a)

def rig(h):
    w = h.twt.numpy(); idx = h.tidx.numpy(); loc = h.tloc.numpy()
    lit = np.array(h.l)   # wrist frame: which way the little finger lies
    return dict(s=float(h.s), par=[int(x) for x in h.par], bone=[int(h.hb[k]) for k in range(15)], L=[fl(m[:3], 8) for m in h.L], fore=fl(np.linalg.inv(h.L[1])[:3], 8),
                fl=[fl(a / np.linalg.norm(a), 8) for a in h.fl], sp=[fl(a / np.linalg.norm(a), 8) for a in h.sp], tw=fl(h.thd / np.linalg.norm(h.thd), 8),
                palm=fl(h.palmc, 6), little=fl(lit, 6), seg=[int(x) for x in h.seg], faces=np.asarray(h.faces).reshape(-1).tolist(),
                skin=[[[int(idx[i, k]), round(float(w[i, k]), 6), *fl(loc[i, k], 7)] for k in range(w.shape[1]) if w[i, k] > 0] for i in range(h.N)])

def out(T):
    """triangles wound so that the metal is behind them"""
    return T[:, ::-1] if np.einsum('ij,ij->', T[:, 0], np.cross(T[:, 1], T[:, 2])) < 0 else T

def gun(g):
    """[(part name, triangles)]: the model, plus what the game builds on to it"""
    G = json.load(open(f'Assets/Resources/Guns/{g}.json')); names = np.concatenate([[p.get('n') or 'body'] * (len(p['v']) // 9) for p in G['parts']]); T = gun_tris(g)
    parts = [(n, T[names == n]) for n in dict.fromkeys(names)]
    if g in fit6.GM: parts.append(('mag', out(mags(g))))
    if g == 'ak47': parts += [('handle', out(box((.025, .086, .020), (.024, .009, .011)))), ('handle', out(box((.036, .090, .022), (.006, .020, .013))))]
    return parts

def mesh(parts):
    T = np.concatenate([t for _, t in parts]); v, i = np.unique(np.round(T.reshape(-1, 3) * 1e4).astype(int), axis=0, return_inverse=True); f = i.reshape(-1, 3); ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])
    runs, at = [], 0
    for n, t in parts: runs.append([str(n), int(ok[at:at + len(t)].sum())]); at += len(t)
    return dict(v=v.reshape(-1).tolist(), f=f[ok].reshape(-1).tolist(), parts=runs)

if __name__ == '__main__':
    H = {s: Hand(BODY, s) for s in 'LR'}; ref = {}; worst = 0.; lines = [dict(body=BODY, hands={s: rig(h) for s, h in H.items()})]
    load = lambda n: pickle.load(open(f'_work/grip/out6/{BODY}_{n}.pkl', 'rb'))
    for g, name in GUNS:
        e = dict(id=g, name=name, mesh=mesh(gun(g)), poses={}, holds=[])
        def pose(what, side, p):
            global worst
            k = f'{BODY}/{what}/{side}'; a, sp, cmc, rest = angles(H[side], p['fing']); worst = max(worst, rest); R = p['R'].astype(float); U, _, V = np.linalg.svd(R)
            e['poses'][k] = dict(p=fl(p['pos'], 7), q=fl(quat(U @ V), 8), ang=fl(a, 5), sp=fl(sp, 5), cmc=fl(cmc, 5), tip=fl(angles.tip, 5)); ref[k] = fl(p['v'], 7); return k
        r, t = load(g + '_R'); rest, trig, left = pose(g, 'R', r), pose(g + '.trg', 'R', t), pose(g, 'L', load(g + '_L'))
        e['holds'] += [dict(id='aim', name='Aiming', R=trig, L=left), dict(id='rest', name='Finger off the trigger', R=rest, L=left)]
        for w, n in STATIONS:
            if not os.path.exists(f'_work/grip/out6/{BODY}_{g}.{w}.pkl'): continue
            side, p = load(f'{g}.{w}'); h = dict(id=w, name=n, R=rest, L=left); h[side] = pose(f'{g}.{w}', side, p)
            if w == 'shell': h['mesh'] = mesh([('shell', out(cyl(.0102, .065)))]); h['R'] = None      # fitted round a cartridge at the origin, away from the gun
            if g == 'glock17' and w == 'mag': h['only'] = 'mag'; h['R'] = None                          # the magazine is out of the grip while it is held
            e['holds'].append(h)
        lines.append(e); print(f"{name}: {len(e['mesh']['f'])//3} triangles;", ', '.join(x['name'] for x in e['holds']))
    with open(OUT, 'w', encoding='utf8') as f: f.write('[\n' + ',\n'.join(json.dumps(x, separators=(',', ':')) for x in lines) + '\n]\n')
    print(os.path.getsize(OUT) // 1024, 'KB; largest finger rotation outside the joint axes: %.4f degrees' % worst)
    if '--ref' in sys.argv: json.dump(ref, open(sys.argv[sys.argv.index('--ref') + 1], 'w'))
