"""Grip inspector: render a HoldScan from any angle with every layer under your control. No limits, no clamping.

  python Tools/grip_inspector/inspect.py HoldScans/<time> --view right --out GripShots/insp/a
  python Tools/grip_inspector/inspect.py HoldScans/<time> --view all --xray --focus rh --out GripShots/insp/rh
  python Tools/grip_inspector/inspect.py HoldScans/<time> --camera cam.json --photo frame.jpg --alpha 0.5 --out GripShots/insp/ov
  python Tools/grip_inspector/inspect.py HoldScans/<time> --vs HoldScans/<other> --view right --out GripShots/insp/ba   (before | after)
  python Tools/grip_inspector/inspect.py HoldScans/<time> --report          (print the joint / contact tables from report.txt)

--view      right left behind top below front three_quarter | all (every preset) | custom with --yaw/--pitch (degrees)
--layers    comma list of: gun,rh,lh  (default all). rh/lh = right/left hand + arm mesh, gun = every rifle part
--xray      draw the gun semi-transparent so palm, fingers and thumb are visible through it
--focus     rh | lh | gun | x,y,z   centre the view there (metres, camera space, player's right = +x); --half sets the half-width
--clipy     section: keep only triangles entirely below this camera-space y (metres)
--camera    json {"pos":[x,y,z],"target":[x,y,z],"up":[0,1,0],"fov_deg":40} -> perspective render (use to match a photo)
--photo     background photo; with --camera the render is blended over it (--alpha) and also saved next to it as a blink pair
--tint      colour the gun by distance field? not needed; hands are orange (right) and blue (left) as written by HoldScan

The scan is camera space in metres, written x-mirrored (right-handed axes); this tool undoes the mirror so +x is the player's right.
"""
import argparse, json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw

PRESETS = {
    'right': (90, 0), 'left': (-90, 0), 'behind': (0, 0), 'front': (180, 0),
    'top': (0, 85), 'below': (0, -85), 'three_quarter': (-40, 20),
}


def load(scan):
    d = scan if os.path.isdir(scan) else os.path.dirname(scan)
    obj = os.path.join(d, 'scan.obj')
    mats, name = {}, None
    for l in open(os.path.join(d, 'scan.mtl')):
        p = l.split()
        if p and p[0] == 'newmtl': name = p[1]
        elif p and p[0] == 'Kd': mats[name] = tuple(float(x) for x in p[1:4])
    V, F, M = [], [], []
    cur = 'artist_right'
    for l in open(obj):
        p = l.split()
        if not p: continue
        if p[0] == 'v': V.append([float(p[1]), float(p[2]), float(p[3])])
        elif p[0] == 'usemtl': cur = p[1]
        elif p[0] == 'f':
            idx = [int(x.split('/')[0]) - 1 for x in p[1:]]
            for k in range(1, len(idx) - 1):
                F.append([idx[0], idx[k], idx[k + 1]]); M.append(cur)
    V = np.array(V); V[:, 0] *= -1
    return V, np.array(F), np.array(M), mats, d


def layer_of(m):
    return {'hand_right': 'rh', 'hand_left': 'lh'}.get(m, 'gun')


def focus_point(V, F, M, focus):
    if focus is None: return np.array([0.0, -0.25, 0.45]), 0.55
    if ',' in focus: return np.array([float(x) for x in focus.split(',')]), None
    key = {'rh': 'hand_right', 'lh': 'hand_left', 'gun': 'artist_right'}[focus]
    sel = np.unique(F[M == key]); pts = V[sel]
    if focus in ('rh', 'lh'):   # the hand end of the mesh: forward-most 12 cm (the arm trails back toward the body)
        zmax = pts[:, 2].max(); pts = pts[pts[:, 2] > zmax - 0.12]
    return pts.mean(axis=0), (0.12 if focus in ('rh', 'lh') else 0.55)


def render(V, F, M, mats, ctr, half, yaw, pitch, layers, xray, W=900, clipy=None, cam=None):
    keep = np.array([layer_of(m) in layers for m in M])
    Fk, Mk = F[keep], M[keep]
    if clipy is not None:
        k2 = V[Fk][:, :, 1].max(axis=1) < clipy; Fk, Mk = Fk[k2], Mk[k2]
    if cam is None:
        cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
        cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
        Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Rx = np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]])
        P = (V - ctr) @ Ry.T @ Rx.T; s = W / (2 * half)
        proj = lambda q: np.stack([q[..., 0] * s + W / 2, W / 2 - q[..., 1] * s], axis=-1)
        ok = lambda t: True
    else:
        pos, tgt = np.array(cam['pos'], float), np.array(cam['target'], float); up = np.array(cam.get('up', [0, 1, 0]), float)
        f = tgt - pos; f /= np.linalg.norm(f); r = np.cross(f, up); r /= np.linalg.norm(r); u = np.cross(r, f)
        P = np.stack([(V - pos) @ r, (V - pos) @ u, (V - pos) @ f], axis=1)
        foc = (W / 2) / math.tan(math.radians(cam.get('fov_deg', 40)) / 2)
        proj = lambda q: np.stack([q[..., 0] / np.maximum(q[..., 2], 1e-3) * foc + W / 2, W / 2 - q[..., 1] / np.maximum(q[..., 2], 1e-3) * foc], axis=-1)
        ok = lambda t: t[:, 2].min() > 0.02
    tri = P[Fk]; depth = tri[:, :, 2].mean(axis=1)
    n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
    light = np.abs(n @ np.array([0.3, 0.5, -0.8])) * 0.6 + 0.4
    base = Image.new('RGBA', (W, W), (236, 236, 240, 255))
    lay = Image.new('RGBA', (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    # hands over a see-through gun: draw gun first (translucent) then hands opaque
    gun_idx = [i for i in np.argsort(-depth) if layer_of(Mk[i]) == 'gun']
    hand_idx = [i for i in np.argsort(-depth) if layer_of(Mk[i]) != 'gun']
    for grp, alpha in ((gun_idx, 70 if xray else 255), (hand_idx, 255)):
        for i in grp:
            t = tri[i]
            if not ok(t): continue
            if cam is None and t[:, 2].min() < -0.9: continue
            col = mats.get(Mk[i], (0.6, 0.6, 0.6))
            c = tuple(int(255 * min(1, max(0, col[k] * light[i]))) for k in range(3)) + (alpha,)
            d.polygon([tuple(p) for p in proj(t)], fill=c)
        if grp is gun_idx and xray:
            base = Image.alpha_composite(base, lay); lay = Image.new('RGBA', (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
        elif grp is gun_idx:
            base = Image.alpha_composite(base, lay); lay = Image.new('RGBA', (W, W), (0, 0, 0, 0)); d = ImageDraw.Draw(lay)
    return Image.alpha_composite(base, lay)


def label(img, text):
    ImageDraw.Draw(img).text((10, 10), text, fill=(0, 0, 0, 255)); return img


def main():
    a = argparse.ArgumentParser()
    a.add_argument('scan'); a.add_argument('--out', default='GripShots/insp/x'); a.add_argument('--view', default='right')
    a.add_argument('--yaw', type=float); a.add_argument('--pitch', type=float, default=0.0)
    a.add_argument('--layers', default='gun,rh,lh'); a.add_argument('--xray', action='store_true')
    a.add_argument('--focus'); a.add_argument('--half', type=float); a.add_argument('--clipy', type=float)
    a.add_argument('--camera'); a.add_argument('--photo'); a.add_argument('--alpha', type=float, default=0.5)
    a.add_argument('--vs'); a.add_argument('--report', action='store_true'); a.add_argument('--size', type=int, default=900)
    o = a.parse_args()
    V, F, M, mats, d = load(o.scan)
    if o.report:
        print(open(os.path.join(d, 'report.txt'), encoding='utf-8', errors='replace').read()); return
    os.makedirs(os.path.dirname(os.path.abspath(o.out)), exist_ok=True)
    layers = set(o.layers.split(','))
    ctr, half = focus_point(V, F, M, o.focus)
    if o.half: half = o.half
    if half is None: half = 0.12
    other = load(o.vs) if o.vs else None
    if o.camera:
        cam = json.load(open(o.camera))
        img = render(V, F, M, mats, ctr, half, 0, 0, layers, o.xray, o.size, o.clipy, cam)
        if o.photo:
            ph = Image.open(o.photo).convert('RGBA').resize(img.size)
            mask = np.array(img)[:, :, :3]; bg = (np.abs(mask.astype(int) - np.array([236, 236, 240])).sum(axis=2) > 12)
            blend = Image.fromarray(np.where(bg[:, :, None], (np.array(ph) * (1 - o.alpha) + np.array(img) * o.alpha), np.array(ph)).astype('uint8'))
            blend.save(o.out + '_overlay.png'); ph.save(o.out + '_photo.png'); img.save(o.out + '_render.png')
            print('wrote', o.out + '_overlay.png', '(blink pair: _photo.png / _render.png)')
        else:
            img.save(o.out + '_cam.png'); print('wrote', o.out + '_cam.png')
        return
    views = list(PRESETS) if o.view == 'all' else [o.view]
    for v in views:
        yaw, pitch = (o.yaw, o.pitch) if o.yaw is not None else PRESETS[v]
        img = label(render(V, F, M, mats, ctr, half, yaw, pitch, layers, o.xray, o.size, o.clipy), os.path.basename(d) + ' ' + v)
        if other:
            V2, F2, M2, mats2, d2 = other
            c2, h2 = focus_point(V2, F2, M2, o.focus); h2 = o.half or h2 or half
            img2 = label(render(V2, F2, M2, mats2, c2, h2, yaw, pitch, layers, o.xray, o.size, o.clipy), os.path.basename(d2) + ' ' + v)
            both = Image.new('RGBA', (img.width * 2, img.height)); both.paste(img, (0, 0)); both.paste(img2, (img.width, 0)); img = both
        p = o.out + '_' + v + '.png'; img.convert('RGB').save(p); print('wrote', p)
    print('ctr', ctr.round(3).tolist(), 'half', round(float(half), 3))


if __name__ == '__main__':
    main()
