import sys, math
import numpy as np
from PIL import Image, ImageDraw

# usage: scan_view.py scan.obj out_prefix [cx cy cz] [half_extent]
obj, out = sys.argv[1], sys.argv[2]
V = []; faces = []; cols = []; mats = {}
cur = (0.6, 0.6, 0.6)
mtl = obj.replace('.obj', '.mtl')
try:
    name = None
    for l in open(mtl):
        p = l.split()
        if not p: continue
        if p[0] == 'newmtl': name = p[1]
        if p[0] == 'Kd': mats[name] = tuple(float(x) for x in p[1:4])
except Exception: pass
for l in open(obj):
    p = l.split()
    if not p: continue
    if p[0] == 'v': V.append([float(p[1]), float(p[2]), float(p[3])])
    elif p[0] == 'usemtl': cur = mats.get(p[1], (0.6, 0.6, 0.6))
    elif p[0] == 'f':
        faces.append([int(x.split('/')[0]) - 1 for x in p[1:4]]); cols.append(cur)
V = np.array(V); V[:, 0] *= -1   # the OBJ is written mirrored in x (right-handed axes); undo it so x is the player's right again
F = np.array(faces); C = np.array(cols)
# gun-ish focus: take the centre of the mesh bounds of the near-camera region unless given
ctr = np.array([float(x) for x in sys.argv[3:6]]) if len(sys.argv) > 5 else np.array([-0.15, -0.30, 0.45])
half = float(sys.argv[6]) if len(sys.argv) > 6 else 0.55
W = H = 900
if os.environ.get('AUTOCTR') if (os:=__import__('os')) else False:
    g = np.array([abs(c[0]-0.55) < 0.05 for c in C]); o = np.array([abs(c[0]-0.95) < 0.05 for c in C])
    gy = V[np.unique(F[g])][:, 1].min(); ov = V[np.unique(F[o])]; ov = ov[(ov[:, 1] > gy) & (ov[:, 1] < gy + 0.12)]
    ctr = ov.mean(axis=0); print('autoctr', ctr.round(3))
import os
HAND = os.environ.get('HAND')
if HAND:   # centre on the right (orange) or left (blue) hand: the forward-most 9 cm of that hand mesh
    key = 0.95 if HAND == 'right' else 0.2
    sel = np.array([abs(c[0]-key) < 0.03 and abs(c[2]-(0.15 if HAND=='right' else 0.95)) < 0.1 for c in C])
    hv = V[np.unique(F[sel])]; zmax = hv[:, 2].max(); hv = hv[hv[:, 2] > zmax - 0.09]
    ctr = hv.mean(axis=0); half = float(os.environ.get('HALF', '0.09')); print('hand ctr', ctr.round(3))
CLIPY = os.environ.get('CLIPY')
if CLIPY is not None:
    cl = float(CLIPY); keep = V[F][:, :, 1].max(axis=1) < cl   # section: keep only triangles entirely below the plane
    F = F[keep]; C = C[keep]
    orange = np.array([abs(c[0]-0.9)<0.2 and c[2]<0.4 for c in C]) if len(C) else None

def render(name, yaw, pitch):
    # rotate about ctr: yaw about y, pitch about x; view along +z after rotation (x right, y up)
    cy, sy = math.cos(yaw), math.sin(yaw); cp, sp = math.cos(pitch), math.sin(pitch)
    Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]); Rx = np.array([[1, 0, 0], [0, cp, -sp], [0, sp, cp]])
    P = (V - ctr) @ Ry.T @ Rx.T
    tri = P[F]; depth = tri[:, :, 2].mean(axis=1)
    n = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); nl = np.linalg.norm(n, axis=1, keepdims=True) + 1e-12; n = n / nl
    light = np.abs(n @ np.array([0.3, 0.5, -0.8])) * 0.6 + 0.4
    order = np.argsort(-depth)
    img = Image.new('RGB', (W, H), (235, 235, 238)); d = ImageDraw.Draw(img)
    s = W / (2 * half)
    for i in order:
        t = tri[i]
        if t[:, 2].min() < -0.9: continue
        pts = [((x * s) + W / 2, H / 2 - (y * s)) for x, y, z in t]
        c = tuple(int(255 * min(1, max(0, C[i][k] * light[i]))) for k in range(3))
        d.polygon(pts, fill=c)
    d.text((10, 10), name, fill=(0, 0, 0))
    img.save(out + '_' + name + '.png')

if CLIPY is not None:
    render('section', 0.0, math.pi / 2 - 0.001); sys.exit()
render('behind', 0.0, 0.0)           # looking forward from behind the camera
render('left', -math.pi / 2, 0.0)    # from the player's left side (muzzle to the left of the picture)
render('right', math.pi / 2, 0.0)   # from the player's right side (muzzle to the right of the picture)
render('top', 0.0, math.pi / 2 - 0.05)
render('three_quarter', -0.7, 0.35)
print('parts', len(F), 'tris;', 'bounds', V.min(axis=0).round(3), V.max(axis=0).round(3))
