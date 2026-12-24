"""Puts the text from the grip editor's "Copy changes" back into the fitted holds.
    python Tools/grip_viewer/apply.py changes.json        (or paste it on standard input)
    --dry        only say what would change
    --dir PATH   another folder of holds than _work/grip/out6 (backups go to keep_edits beside it)
Run it from the project folder. Every file is copied to _work/grip/keep_edits/<time>/ before it is written."""
import argparse, json, math, os, pickle, shutil, sys, time
import numpy as np
sys.stdout.reconfigure(encoding='utf-8', errors='replace'); sys.stdin.reconfigure(encoding='utf-8')
args = argparse.ArgumentParser(); args.add_argument('file', nargs='?'); args.add_argument('--dry', action='store_true'); args.add_argument('--dir', default='_work/grip/out6'); args = args.parse_args()
text = open(args.file, encoding='utf-8-sig').read() if args.file else sys.stdin.read()
try: data = json.loads(text[text.index('{'):text.rindex('}') + 1])      # words or a code fence round the pasted text do no harm
except ValueError as e: sys.exit(f'This is not the text from "Copy changes": {e}')

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from export import nail, rod, Hand, SDF, D2R, F, torch, angles, cyl, gun, out

def place(key):
    """GripHolds key -> pickle file, and where the hold sits in it"""
    body, what, side = key.split('/')
    if what.endswith('.trg'): return f'{body}_{what[:-4]}_R.pkl', 1
    if '.' in what: return f'{body}_{what}.pkl', 1
    return f'{body}_{what}_{side}.pkl', 0 if side == 'R' else None

def metal(what):
    g, _, w = what.partition('.'); parts = [('shell', out(cyl(.0102, .065)))] if w == 'shell' else gun(g)
    return np.concatenate([t for n, t in parts if not (g == 'glock17' and w == 'mag') or n == 'mag'])

def matrix(q):
    x, y, z, w = np.array(q, float) / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def update(old, e, h, T):
    """the hold with the edited angles and place, everything that follows from them worked out again"""
    t = lambda x: torch.tensor(np.asarray(x, float), dtype=F)[None]; R = matrix(e['q'])
    tip = np.array(e.get('tip', [0.] * 10), float) * D2R; ax = [nail(h, f) for f in range(5)]; h.tipR = [(rod(t(ax[f][0] * tip[f])) @ rod(t(ax[f][1] * tip[f + 5])))[0] for f in range(5)]
    with torch.no_grad():
        v = h.pose(t(e['p']), t(R), t(e['ang']) * D2R, t(e['sp']) * D2R, t(e['cmc']) * D2R)[0]; seg = torch.tensor(h.seg); sd = SDF(T, v.numpy().min(0) - .01, v.numpy().max(0) + .01)(v) * 1000; sd[seg <= -2] = 99
    f32 = lambda x: np.array(x, np.float32); r = dict(old); sd = sd.numpy()
    r.update(pos=f32(e['p']), R=f32(R), ang=f32(e['ang']), sp=f32(e['sp']), cmc=f32(e['cmc']), tip=f32(e.get('tip', [0.] * 10)), fing=[h.lr[k][0].numpy().copy() for k in range(15)], v=v.numpy(), J=h.J[0].numpy(), sd=sd, pen=float(-sd.min()), npen=int((sd < -1.5).sum()))
    gaps = {k: float(np.percentile(sd[m], 12)) for k in range(15) if (m := (h.seg == k) & h.pad).sum()}; gaps.update({'p%d' % k: float(np.percentile(sd[h.patch == k], 12)) for k in range(3)}); r['gaps'] = gaps
    return r

names = ['thumb', 'index', 'middle', 'ring', 'little']; joint = ['base', 'middle', 'tip']; H = {}; files = {}; done = []
for e in data.get('holds', []):
    key = e['k']; body, what, side = key.split('/'); name, at = place(key); path = os.path.join(args.dir, name)
    for f, n in (('p', 3), ('q', 4), ('f', 60), ('ang', 15), ('sp', 4), ('cmc', 2)):
        if len(e.get(f, [])) != n or not np.isfinite(np.array(e[f], float)).all(): sys.exit(f'{key}: "{f}" should be {n} numbers. Nothing was written.')
    if not os.path.exists(path): sys.exit(f'{key}: there is no {path}. Nothing was written.')
    if name not in files: files[name] = pickle.load(open(path, 'rb'))
    whole = files[name]; old = whole if at is None else whole[at]
    if '.' in what and not what.endswith('.trg') and whole[0] != side: sys.exit(f'{key}: {name} holds the other hand. Nothing was written.')
    h = H.setdefault((body, side), None) or Hand(body, side); H[body, side] = h; new = update(old, e, h, metal(what if not what.endswith('.trg') else what[:-4]))
    # the text also carries the 15 rotations: they must say the same as the angles
    off = max(math.degrees(math.acos(np.clip((np.trace(m.astype(float).T @ matrix(q)) - 1) / 2, -1, 1))) for m, q in zip(new['fing'], np.array(e['f'], float).reshape(15, 4)))
    if off > .1: sys.exit(f'{key}: the rotations and the angles in the text differ by {off:.2f} degrees, so it was changed after copying. Nothing was written.')
    if at is None: files[name] = new
    else: files[name] = tuple(new if i == at else x for i, x in enumerate(whole))
    before, osp, ocmc, _ = angles(h, old['fing']); say = []; sg = -1 if side == 'R' else 1      # spread, swing and twist with the sign the page shows
    for k in range(15):
        d = new['ang'][k] - before[k]
        if abs(d) > .05: say.append(f'{names[k // 3]} {joint[k % 3]} {before[k]:.0f} to {new["ang"][k]:.0f}°')
    say += [f'{names[k + 1]} spread {sg * osp[k]:.0f} to {sg * new["sp"][k]:.0f}°' for k in range(4) if abs(new['sp'][k] - osp[k]) > .05] + [f'thumb {("swing", "twist")[k]} {sg * ocmc[k]:.0f} to {sg * new["cmc"][k]:.0f}°' for k in range(2) if abs(new['cmc'][k] - ocmc[k]) > .05]
    otip = angles.tip; say += [f'{names[k % 5]} {("nail turned", "tip to the side")[k // 5]} {sg * otip[k]:.0f} to {sg * new["tip"][k]:.0f}°' for k in range(10) if abs(new['tip'][k] - otip[k]) > .05]
    palm = lambda r: r['pos'].astype(float) + r['R'].astype(float) @ h.palmc; mv = (palm(new) - palm(old)) * 1000; turn = math.degrees(math.acos(np.clip((np.trace(new['R'].astype(float) @ old['R'].astype(float).T) - 1) / 2, -1, 1)))
    if np.abs(mv).max() > .05: say.append('palm moved %+.1f right, %+.1f up, %+.1f forward mm' % tuple(np.round(mv, 1) + 0.))
    if turn > .05: say.append(f'hand turned {turn:.1f}°')
    print(f'{key} ({name}): ' + ('; '.join(say) or 'no change') + f'. Skin moves up to {np.linalg.norm(new["v"] - old["v"], axis=1).max() * 1000:.1f} mm; deepest by the fitter\'s own measure {old["pen"]:.1f} to {new["pen"]:.1f} mm')

for name, w in files.items():      # the firing hand is one hand in two holds
    if name.endswith('_R.pkl') and '.' not in name[:-4] and (np.abs(w[0]['pos'] - w[1]['pos']).max() > 1e-5 or np.abs(w[0]['R'] - w[1]['R']).max() > 1e-4): print(f'Warning: in {name} the hand is no longer in the same place with the finger on and off the trigger.')
for p in data.get('pins', []): print(f'Pin {p["n"]} on {p["gun"]}, {p["hold"]}: {p["part"]}' + ('' if p['on'] == 'gun' else f' of {p["on"]}') + f' at {p["cm"]} cm: {p["text"] or "(no text)"}')
if not files: print('No changed holds in the text.')
elif args.dry: print('Nothing written (--dry).')
else:
    keep = os.path.join(os.path.dirname(os.path.normpath(args.dir)), 'keep_edits', time.strftime('%Y%m%d_%H%M%S')); os.makedirs(keep)
    for name in files: shutil.copy2(os.path.join(args.dir, name), keep)
    for name, w in files.items():
        path = os.path.join(args.dir, name); pickle.dump(w, open(path + '.new', 'wb')); os.replace(path + '.new', path)
    print(f'Wrote {len(files)} file(s); the old ones are in {keep}'); print('Next: _work/grip/export6.py puts the holds into the game, Tools/grip_viewer/export.py brings this page up to date.')
