"""Turns the gun photographs in _work/icons (GunIcons.Shoot) into the interface's pale side views in Assets/Resources/UI/Guns: shape from the alpha, shading kept as light greys."""
import glob, os, numpy as np
from PIL import Image
os.makedirs('Assets/Resources/UI/Guns', exist_ok=True)
for f in glob.glob('_work/icons/*.png'):
    a = np.asarray(Image.open(f).convert('RGBA')).astype(np.float32) / 255; al = a[..., 3]; lum = a[..., :3].mean(-1); on = al > .5
    if not on.any(): print('EMPTY', f); continue
    lo, hi = np.percentile(lum[on], [4, 97]); s = np.clip((lum - lo) / max(hi - lo, 1e-3), 0, 1) ** 1.15; g = .42 + .58 * s; g[~on] = .75
    out = np.stack([g * .985, g, g * .975, al], -1); im = Image.fromarray((out * 255).astype(np.uint8), 'RGBA'); w, h = im.size
    pm = Image.fromarray((np.dstack([out[..., :3] * al[..., None], al]) * 255).astype(np.uint8), 'RGBA').resize((640, 240), Image.LANCZOS)   # scaled premultiplied: no pale fringe
    q = np.asarray(pm).astype(np.float32); q[..., :3] = np.where(q[..., 3:] > 0, q[..., :3] * 255 / np.maximum(q[..., 3:], 1), 190); Image.fromarray(np.clip(q, 0, 255).astype(np.uint8), 'RGBA').save('Assets/Resources/UI/Guns/' + os.path.basename(f)); print(os.path.basename(f), f'{on.mean():.2f} covered')
