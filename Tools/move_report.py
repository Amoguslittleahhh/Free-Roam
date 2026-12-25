# Numbers from MoveProbe runs:  python Tools/move_report.py <run> [other run to compare]   (reads _work/move/<run>/*.csv)
import sys, glob, os, numpy as np, csv
H = 1.76
def load(f):
    r = list(csv.reader(open(f))); k = r[0]; a = np.array([[float(x) if x not in ('', 'NaN') else np.nan for x in q] for q in r[1:] if len(q) == len(k)]); return {n: a[:, i] for i, n in enumerate(k)}
def deg(a): return (a + 180) % 360 - 180
def report(f):
    d = load(f); n = os.path.basename(f)[:-4]; t, dt = d['t'], d['dt']; o = {}; v = np.hypot(d['vx'], d['vz']); N = len(t)
    if N < 10: return n, {}
    P = lambda a: np.stack([d[a + 'x'], d[a + 'y'], d[a + 'z']], 1)
    # slip: each contact point (heel, ball, tip of either shoe) that is on the ground (within 1.5 cm of it) should stand still; the slowest grounded one of each foot counts
    slip = []; plants = {0: [], 1: []}; gap = []; deep = []; air = 0; tw = []
    fac = [np.unwrap(np.radians(d['facl'])), np.unwrap(np.radians(d['facr']))]
    on = np.zeros((2, N), bool); sp = np.zeros((2, N))
    for s, (h, b, e, u1, u2) in enumerate([('hl', 'bl', 'tl', 'uhl', 'ubl'), ('hr', 'br', 'tr', 'uhr', 'ubr')]):
        ph = [P(h), P(b), P(e)]; g = [ph[0][:, 1] - d[u1], ph[1][:, 1] - d[u2], ph[2][:, 1] - d[u2]]
        sv = [np.r_[0, np.hypot(np.diff(q[:, 0]), np.diff(q[:, 2]))] / dt for q in ph]; G = np.stack(g); S = np.stack(sv); C = G < 0.018
        on[s] = C.any(0); sp[s] = np.where(C, S, 9e9).min(0); deep.append(np.maximum(0, -G.min(0)))
        w = np.abs(np.r_[0, np.diff(fac[s])]) / dt * 57.3; tw += list(w[on[s] & (C.sum(0) >= 1)])
    both = np.where(on, sp, 9e9).min(0); low = on.any(0); o['v'] = np.nanmax(v)
    mv = low & (v > 0.4); o['slip_mean'] = both[mv].mean() if mv.any() else 0; o['slip_p95'] = np.percentile(both[mv], 95) if mv.any() else 0
    st = low & (v <= 0.4); o['slip_still'] = (both * dt)[st].sum() * 100   # cm slid while standing or stopping
    # every foot on the ground, not only the better one
    al = [sp[s][on[s]] for s in (0, 1)]; al = np.concatenate(al); al = al[al < 1e8]; o['slip_all'] = al.mean() if len(al) else 0; o['twist95'] = np.percentile(tw, 95) if tw else 0
    pit = []
    for s, (h, b) in enumerate([('hl', 'bl'), ('hr', 'br')]):
        a = np.degrees(np.arctan2(d[b + 'y'] - d[h + 'y'], np.hypot(d[b + 'x'] - d[h + 'x'], d[b + 'z'] - d[h + 'z']))); m = on[s] & (np.minimum(np.abs(sp[s]), 9) < 0.5); pit.append(np.median(a[m]) if m.sum() > 5 else 0)
    o['pitchL'], o['pitchR'] = pit
    dp = np.maximum(deep[0], deep[1]); o['sink_max_cm'] = dp.max() * 100; o['float_%'] = 100 * np.mean(~low & (d['gr'] > 0))
    # steady part: speed within 5 % of its top for a while
    top = v > 0.95 * o['v']; idx = np.where(top)[0]
    if len(idx) > 40 and o['v'] > 1:
        i0, i1 = idx[len(idx) // 5], idx[-1]
        q = slice(i0, i1); y = d['hy'][q] - d['ry'][q]; o['bob_cm'] = (np.percentile(y, 98) - np.percentile(y, 2)) * 100
        rt = np.stack([np.cos(np.radians(d['ryaw'][q])), -np.sin(np.radians(d['ryaw'][q]))], 1); c = np.stack([d['hx'][q] - d['rx'][q], d['hz'][q] - d['rz'][q]], 1); lat = (c * rt).sum(1); o['sway_cm'] = (np.percentile(lat, 98) - np.percentile(lat, 2)) * 100
        hdy = d['hdy'][q] - d['ry'][q]; o['headbob_cm'] = (np.percentile(hdy, 98) - np.percentile(hdy, 2)) * 100
        lf = np.stack([d['tlx'][q] - d['trx'][q], d['tlz'][q] - d['trz'][q]], 1); fw = np.stack([np.sin(np.radians(d['ryaw'][q])), np.cos(np.radians(d['ryaw'][q]))], 1); z = (lf * fw).sum(1); z = z - z.mean(); cr = np.where((z[:-1] < 0) & (z[1:] >= 0))[0]
        if len(cr) > 1:
            T = (t[q][cr[-1]] - t[q][cr[0]]) / (len(cr) - 1); o['cadence'] = 120 / T; o['step_m'] = v[q].mean() * T / 2
            o['duty_%'] = 100 * on[:, q].mean()
        pel = deg(d['hyaw'][q] - d['ryaw'][q]); sh = deg(d['cyaw'][q] - d['ryaw'][q]); o['pelvis_yaw'] = np.ptp(pel); o['should_yaw'] = np.ptp(sh)
        a, b = pel - pel.mean(), sh - sh.mean(); o['pel_sh_corr'] = (a * b).sum() / max(1e-6, np.sqrt((a * a).sum() * (b * b).sum()))
        o['foot_out'] = np.nanmean(np.concatenate([-deg(d['facl'][q] - d['ryaw'][q])[on[0][q]], deg(d['facr'][q] - d['ryaw'][q])[on[1][q]]])); o['roll_max'] = np.abs(d['croll'][q]).max(); o['pitch'] = d['cpitch'][q].mean()
        w1 = ((np.stack([d['wlx'], d['wlz']], 1)[q] - np.stack([d['hx'], d['hz']], 1)[q]) * fw).sum(1); o['hand_swing_cm'] = np.ptp(w1) * 100
    # response
    inp = np.hypot(d['inx'], d['iny']); up = np.where((inp[1:] > 0) & (inp[:-1] == 0))[0]; dn = np.where((inp[1:] == 0) & (inp[:-1] > 0))[0]
    if len(up):
        i = up[0] + 1; tv = v[i:min(N, i + 200)]; m = np.where(tv > 0.05)[0]; o['first_move_ms'] = (t[i + m[0]] - t[i]) * 1000 + dt[i] * 1000 if len(m) else -1; m = np.where(tv > 0.9 * tv.max())[0]; o['to90%_s'] = t[i + m[0]] - t[i] + dt[i]
        hp = np.stack([d['hx'], d['hz']], 1); m = np.where(np.hypot(*(hp[i:] - hp[i - 1]).T) > 0.02)[0]; o['body_2cm_ms'] = (t[i + m[0]] - t[i] + dt[i]) * 1000 if len(m) else -1
    if len(dn):
        i = dn[-1] + 1; r = np.stack([d['rx'], d['rz']], 1); m = np.where(v[i:] < 0.05)[0]
        if len(m): o['stop_s'] = t[i + m[0]] - t[i] + dt[i]; o['stop_m'] = np.hypot(*(r[i + m[0]] - r[i - 1]))
    j = d['jmax'][1:]; o['pop_deg_s'] = (d['jmax'] / dt)[1:].max(); o['pop_deg'] = j.max(); o['pop_t'] = t[1:][j.argmax()]; o['pop_bone'] = d['jbone'][1:][j.argmax()]
    # jerk of the pelvis and the camera: size of the change of velocity from frame to frame, m/s per frame
    def shake(p): w = np.diff(p, axis=0) / dt[1:, None]; return np.linalg.norm(np.diff(w, axis=0), axis=1)
    o['cam_dv95'] = np.percentile(shake(P('c')), 95); o['cam_dvmax'] = shake(P('c')).max(); o['hip_dvmax'] = shake(P('h')).max()
    # how the body moves in the picture: pelvis seen from the camera, its lateral jitter from frame to frame in mm
    cy, rel = np.radians(d['cyw']), P('h') - P('c'); right = np.stack([np.cos(cy), 0 * cy, -np.sin(cy)], 1); fwd = np.stack([np.sin(cy), 0 * cy, np.cos(cy)], 1); x = (rel * right).sum(1); z = (rel * fwd).sum(1); o['pic_mm'] = np.percentile(np.abs(np.diff(x, 2)), 95) * 1000; o['picz_mm'] = np.percentile(np.abs(np.diff(z, 2)), 95) * 1000
    if 'us' in d: o['shin_cm'] = np.maximum(d['shinl'], d['shinr']).max() * 100; u = d['us'][5:]; o['us_mean'], o['us_p99'] = u.mean(), np.percentile(u, 99)
    tip = np.maximum(d['utl'] - d['tly'], d['utr'] - d['try']) if 'utl' in d else np.maximum(d['ubl'] - d['tly'], d['ubr'] - d['try']); o['toe_in_cm'] = max(0, np.nanmax(tip)) * 100; o['toe_in_frames'] = int((tip > 0.02).sum())
    if 'utl' in d:   # how suddenly the pelvis goes up and down: its fastest, and the change of its speed from one frame to the next (m/s)
        o['pel_vmax'] = np.abs(np.diff(d['hy']) / dt[1:]).max(); o['pel_amax'] = np.percentile(np.abs(np.diff(np.diff(d['hy']) / dt[1:])), 99)
    vr = np.stack([np.diff(x), np.diff(z), np.diff(rel[:, 1])], 1) / dt[1:, None]; o['pic_dv95'] = np.percentile(np.linalg.norm(np.diff(vr, axis=0), axis=1), 95)   # the body in the picture: change of its speed from frame to frame, m/s
    q = (t[1:] > 1.9) & (t[1:] < 3.9); w = deg(np.diff(d['cyw'])) / dt[1:]
    if 'mouse' in n and q.any(): o['turn_rate'] = w[q].mean(); o['turn_dev'] = np.abs(w[q] - np.median(w[q])).max()
    return n, o
if __name__ == '__main__':
    runs = sys.argv[1:]; R = [dict(report(f) for f in sorted(glob.glob(f'_work/move/{r}/*.csv'))) for r in runs]; names = [n for n in R[0]]
    keys = ['v','slip_mean','slip_p95','slip_all','slip_still','twist95','sink_max_cm','float_%','duty_%','pitchL','pitchR','bob_cm','headbob_cm','sway_cm','cadence','step_m','pelvis_yaw','should_yaw','pel_sh_corr','foot_out','roll_max','pitch','hand_swing_cm','first_move_ms','body_2cm_ms','to90%_s','stop_s','stop_m','pop_deg','pop_deg_s','pop_t','pop_bone','cam_dv95','cam_dvmax','hip_dvmax','pic_mm','picz_mm','pic_dv95','shin_cm','toe_in_cm','toe_in_frames','pel_vmax','pel_amax','us_mean','us_p99','turn_rate','turn_dev']
    fm = lambda x: '-' if x is None else f'{x:.2f}' if abs(x) < 10 else f'{x:.0f}'
    for i in range(0, len(names), 8):
        c = names[i:i + 8]; print(f"{'':14s}" + ''.join(f'{n:>14s}' for n in c))
        for k in keys:
            row = ['/'.join(fm(r.get(n, {}).get(k)) for r in R) for n in c]
            if any(x.strip('-/') for x in row): print(f'{k:14s}' + ''.join(f'{x:>14s}' for x in row))
        print()
