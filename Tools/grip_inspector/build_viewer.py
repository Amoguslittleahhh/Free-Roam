"""Bake HoldScans into the interactive viewer.  python Tools/grip_inspector/build_viewer.py <scan dir> [<scan dir> ...] --out Tools/grip_inspector/viewer.html
Each scan dir becomes a tab (name = folder name). Coordinates are rounded to 1 mm to keep the page small."""
import json, os, re, sys

args = [a for a in sys.argv[1:] if not a.startswith('--')]
out = 'Tools/grip_inspector/viewer.html'
if '--out' in sys.argv:
    out = sys.argv[sys.argv.index('--out') + 1]; args = [a for a in args if a != out]
here = os.path.dirname(os.path.abspath(__file__))
tpl = open(os.path.join(here, 'viewer_template.html'), encoding='utf-8').read()
embed = []
for d in args:
    obj = open(os.path.join(d, 'scan.obj'), encoding='utf-8').read()
    obj = re.sub(r'^v (\S+) (\S+) (\S+)', lambda m: 'v %.3f %.3f %.3f' % tuple(float(x) for x in m.groups()), obj, flags=re.M)
    obj = '\n'.join(l for l in obj.split('\n') if l.startswith(('v ', 'f ', 'usemtl')))   # drop object names and normals
    rep = open(os.path.join(d, 'report.txt'), encoding='utf-8', errors='replace').read() if os.path.exists(os.path.join(d, 'report.txt')) else ''
    embed.append({'name': os.path.basename(os.path.normpath(d)), 'obj': obj, 'report': rep})
open(out, 'w', encoding='utf-8').write(tpl.replace('/*EMBED*/null', json.dumps(embed)))
print('wrote', out, round(os.path.getsize(out) / 1e6, 2), 'MB')
