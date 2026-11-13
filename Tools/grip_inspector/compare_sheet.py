"""Contact sheet: one hand of a scan from all seven sides next to reference photos.
  python -I Tools/grip_inspector/compare_sheet.py HoldScans/<t> rh|lh --refs a.jpg b.png ... --out GripShots/insp/sheet_rh.png [--half 0.12] [--xray]
Cells are 450 px: left block = our hand (right, left, behind, top, below, front, three_quarter), then the reference images."""
import argparse, os, subprocess, sys
from PIL import Image, ImageDraw

a = argparse.ArgumentParser(); a.add_argument('scan'); a.add_argument('hand'); a.add_argument('--refs', nargs='*', default=[])
a.add_argument('--out', default='GripShots/insp/sheet.png'); a.add_argument('--half', default='0.12'); a.add_argument('--xray', action='store_true')
o = a.parse_args()
here = os.path.dirname(os.path.abspath(__file__)); tmp = os.path.join(os.path.dirname(os.path.abspath(o.out)), '_sheet_tmp'); os.makedirs(tmp, exist_ok=True)
views = ['right', 'left', 'behind', 'top', 'below', 'front', 'three_quarter']
cells = []
for v in views:
    out = os.path.join(tmp, o.hand + '_' + v)
    cmd = [sys.executable, '-I', os.path.join(here, 'inspect.py'), o.scan, '--view', v, '--focus', o.hand, '--half', o.half, '--size', '450', '--out', out]
    if o.xray: cmd.append('--xray')
    subprocess.run(cmd, check=True, stdout=subprocess.DEVNULL)
    cells.append((v, Image.open(out + '_' + v + '.png').convert('RGB')))
for r in o.refs:
    im = Image.open(r).convert('RGB'); im.thumbnail((450, 450)); c = Image.new('RGB', (450, 450), (255, 255, 255)); c.paste(im, ((450 - im.width) // 2, (450 - im.height) // 2))
    ImageDraw.Draw(c).text((6, 6), 'REF ' + os.path.basename(r)[:40], fill=(200, 0, 0)); cells.append(('ref', c))
cols = 4; rows = (len(cells) + cols - 1) // cols
sheet = Image.new('RGB', (cols * 450, rows * 450), (255, 255, 255))
for i, (n, im) in enumerate(cells): sheet.paste(im, ((i % cols) * 450, (i // cols) * 450))
sheet.save(o.out); print('wrote', o.out, sheet.size)
