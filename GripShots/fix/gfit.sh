#!/bin/bash
# run the grip fitter once on the authored right grip, scan the result. args: iters movePalm(true/false) [extra static assignments]
source GripShots/fx.sh >/dev/null 2>&1; export T=300
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
ev "$3 var ohx=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var rr=ohx.GripFit($1,$2); return rr+\"\n\"+ohx.GfDump();"
step 150
ev 'return HoldScan.Capture();' >/dev/null; sleep 1
echo "### $(ls -t HoldScans | head -1)"
unity command editor.playmode stop >/dev/null 2>&1
