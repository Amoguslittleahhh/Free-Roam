#!/bin/bash
# handfit.sh "<statics for the firing hand>" "<statics for the support hand>" [iters]: one session, full fit (palm free) of the firing hand then the support hand with the thumb judged on the real mesh; scans the result. Nothing is saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=600
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for m in 0 1; do
  X="$1"; [ $m = 1 ] && X="$2"; [ "$X" = skip ] && continue
  echo "== mode $m"
  ev "OwnHands.GfThumbReal=true; OwnHands.GfFree=0; $X var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var r=o.GripFit(${3:-14},true,$m); var ls=r.Split('\n'); return ls[0]+\"\n\"+ls[ls.Length-2]+\"\n\"+ls[ls.Length-1];" | cut -c1-420
done
ev 'OwnHands.GfThumbReal=false; OwnHands.GfRealSeg=false; OwnHands.GfThumbQ=0.5f; OwnHands.GfPalmSoft=5f; return 1;' >/dev/null
step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; grep -E "^RULE|GAP|PENETR|NOT ON|wrist: total" $S/report.txt | cut -c1-130
