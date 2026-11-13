#!/bin/bash
# reloadseq.sh <partial true|false> <outdir> <u...>: in a running paused session, scans the reload at each u and renders a contact sheet
source GripShots/fx.sh >/dev/null 2>&1; export T=300; P=$1; O=$2; shift 2; mkdir -p $O; rm -f $O/*.png $O/list.txt
ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return a.DebugReload($P);"
for u in "$@"; do
  ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return a.DebugReloadAt(${u}f);" >/dev/null; step 45
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1; S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "$u $S" >> $O/list.txt
  python -I Tools/grip_inspector/inspect.py $S --view left --focus lh --half 0.20 --layers gun,lh,rh --size 420 --out $O/L$u >/dev/null 2>&1
  python -I Tools/grip_inspector/inspect.py $S --view behind --focus lh --half 0.20 --layers gun,lh,rh --size 420 --out $O/B$u >/dev/null 2>&1
  echo "u $u $(grep -E '^RULE [1356]' $S/report.txt | sed 's/([^)]*)//g;s/RULE //' | paste -sd' ') $(grep -c PENETR $S/report.txt)pen"
done
ev 'ArtistView.DebugFreeze=false; return 1;' >/dev/null
python -I - "$O" "$@" <<'PY'
import sys
from PIL import Image, ImageDraw
O=sys.argv[1]; us=sys.argv[2:]; n=len(us); cols=6; rows=(n+cols-1)//cols
o=Image.new('RGB',(cols*420,rows*840),'white'); d=ImageDraw.Draw(o)
for k,u in enumerate(us):
    x=(k%cols)*420; y=(k//cols)*840
    for j,v in enumerate(['L%s_left.png'%u,'B%s_behind.png'%u]):
        try: o.paste(Image.open(O+'/'+v),(x,y+j*420))
        except Exception as e: pass
    d.text((x+8,y+22),'u=%s'%u,fill=(200,0,0))
o.save(O+'/sheet.png')
PY
