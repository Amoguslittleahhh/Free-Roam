#!/bin/bash
# hsr2.sh "<FIT seed>" "<statics>" [samples] ["kx,ky,kz" "px,py,pz"]: firing hand: seed, optional thumb aim (knuckle and pad targets, gun mm), whole-hand refine at full aim; scan at rest + slices. Nothing saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=900
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null; step 150
ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ApplyFit(\"R\",\"$1\");" >/dev/null; step 100
[ -n "$4" ] && ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ThumbAim(0,new Vector3($4),new Vector3($5));"
ev "OwnHands.HsWristMax=50f; OwnHands.HsPos=0.005f; OwnHands.HsRot=5f; OwnHands.TsRange=10f; $2 var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.HandSearch(0,${3:-0},1);" | tee GripShots/fix/hs_last.txt | cut -c1-600
ev 'WeaponAim.DebugForceAim=-1f; return 1;' >/dev/null; step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; grep -E "  RIGHT|^RULE|NOT ON|PENETR" $S/report.txt | cut -c1-150; python -I GripShots/gslice.py $S GripShots/insp/t1/k_gy.png y 0 -85 50 -14 -22 -30 -42; python -I GripShots/gslice.py $S GripShots/insp/t1/k_gy2.png y 0 -85 50 -55 -66 -78 -88
