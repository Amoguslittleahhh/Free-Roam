#!/bin/bash
# hsl.sh "<statics>" <samples> ["<L FIT seed>"] ["kx,ky,kz" "px,py,pz"]: support hand whole-hand search at rest (firing hand from rfit.txt); scan + slices. Nothing saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=900
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null
ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ApplyFit(\"R\",\"$(cat GripShots/fix/rfit.txt)\");" >/dev/null
[ -n "$3" ] && ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ApplyFit(\"L\",\"$3\");" >/dev/null
step 150
[ -n "$4" ] && ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.ThumbAim(1,new Vector3($4),new Vector3($5));"
if [ "$2" = -1 ]; then ev "$1 var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var r=o.ThumbSearch(1,0,${6:-8}f,1); var ls=r.Split((char)10); return ls[0]+(char)10+ls[ls.Length-3]+(char)10+ls[ls.Length-2]+(char)10+ls[ls.Length-1];" | tee GripShots/fix/hs_last_l.txt | cut -c1-500; else
ev "OwnHands.HsWristMax=35f; OwnHands.HsPos=0.012f; OwnHands.HsRot=14f; OwnHands.TsRange=50f; $1 var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.HandSearch(1,$2,1);" | tee GripShots/fix/hs_last_l.txt | cut -c1-700; fi
step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; grep -E "  LEFT|^RULE|NOT ON|PENETR" $S/report.txt | cut -c1-150
python -I GripShots/gslice.py $S GripShots/insp/t1/l_gz.png z 0 15 65 115 135 155 175; python -I GripShots/gslice.py $S GripShots/insp/t1/l_gz2.png z 0 15 65 190 205 220
