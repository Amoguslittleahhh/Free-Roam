#!/bin/bash
# hsr.sh <mode 0|1> <samples> <seed> "<statics>" ["<FIT seed line>"] : whole-hand search in a fresh session (firing hand at full aim), then a scan at rest and slices. Nothing is saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=900
startplay 8; selsar; step 400
[ "$1" = 0 ] && ev 'WeaponAim.DebugForceAim=1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null; step 150
W=R; [ "$1" = 1 ] && W=L
AP=""; [ -n "$5" ] && AP="o.ApplyFit(\"$W\",\"$5\");"
ev "$4 var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); $AP return o.HandSearch($1,$2,$3);" | tee GripShots/fix/hs_last.txt | cut -c1-700
ev 'WeaponAim.DebugForceAim=-1f; return 1;' >/dev/null; step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; H=RIGHT; [ "$1" = 1 ] && H=LEFT
grep -E "  $H|^RULE|NOT ON|PENETR" $S/report.txt | cut -c1-150
if [ "$1" = 0 ]; then python -I GripShots/gslice.py $S GripShots/insp/t1/k_gy.png y 0 -85 50 -20 -30 -42 -55; python -I GripShots/gslice.py $S GripShots/insp/t1/k_gy2.png y 0 -85 50 -66 -78 -88
else python -I GripShots/gslice.py $S GripShots/insp/t1/k_gz.png z 0 15 65 120 140 160 180; python -I GripShots/gslice.py $S GripShots/insp/t1/k_gz2.png z 0 15 65 195 210; fi
