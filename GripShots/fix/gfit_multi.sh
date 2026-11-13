#!/bin/bash
# gfit_multi.sh: firing-hand fit from several shifted starts (wrist z / x offsets in mm), real-mesh segment judging on. Prints the final cost line and FIT line per start.
source GripShots/fx.sh >/dev/null 2>&1; export T=400
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
BASE="FIT wr 0.0621 -0.0412 -0.1416 fwd -0.2297 0.0022 0.9733 dorsal 0.9606 -0.1603 0.2270 mcp -10 83 90 72 pip 0 32 24 32 dip 0 46 39 22 fy -4 -19 -7 -5 th 22 47 -64 72"
for st in "0 0" "0 -6" "0 -10" "-5 -6" "-8 -10" "-5 0"; do
  set -- $st
  L=$(python -c "
t='$BASE'.split(); i=t.index('wr'); t[i+1]='%.4f'%(float(t[i+1])+$1/1000.0); t[i+3]='%.4f'%(float(t[i+3])+$2/1000.0); print(' '.join(t))")
  echo "== start dx $1 dz $2"
  ev "OwnHands.GfRealSeg=true; var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); o.ApplyFit(\"R\",\"$L\"); var r=o.GripFit(14,true); var ls=r.Split('\n'); return ls[ls.Length-3]+\"\n\"+ls[ls.Length-1];" | cut -c1-330
done
ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ApplyFit(\"R\",\"$BASE\");"
