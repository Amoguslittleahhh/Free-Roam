#!/bin/bash
# thumbfit.sh "<extra statics>": in one session, thumb-only fit of the firing hand then of the support hand, judged on the real mesh; scans the result. Nothing is saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=400
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for m in 0 1; do
  echo "== mode $m"
  ev "OwnHands.GfThumbReal=true; OwnHands.GfFree=1; OwnHands.GfThumbQ=3f; $1 var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var r=o.GripFit(16,false,$m); var ls=r.Split('\n'); return ls[0]+\"\n\"+ls[ls.Length-2]+\"\n\"+ls[ls.Length-1];" | cut -c1-420
done
ev 'OwnHands.GfThumbReal=false; OwnHands.GfFree=0; OwnHands.GfThumbQ=0.5f; return 1;' >/dev/null
step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; grep -E "^RULE|GAP|thumb  t0|thumb grips" $S/report.txt | cut -c1-130
