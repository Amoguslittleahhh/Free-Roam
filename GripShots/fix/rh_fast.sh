#!/bin/bash
# fast right-hand tuning: $1 = RightOnly mode (1 authored only, 2 refine right only); scans rest pose and dumps hands
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo ${1:-1} > GripShots/fix/rightonly.txt; rm -f GripShots/fix/rf_done
startplay 8; selsar; step 120; if true; then for i in $(seq 1 900); do step 20; [ -f GripShots/fix/rf_done ] && break; ev "return OwnHands.RightDone;" 2>/dev/null | grep -qi true && break; done; step 100; fi
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null; step 150
ev 'return HoldScan.Capture();' >/dev/null; sleep 1
d=HoldScans/$(ls -t HoldScans | head -1); echo "scan $d"
ev 'return UnityEngine.Object.FindAnyObjectByType<OwnHands>().DumpHandsGun("GripShots/fix/hands.obj");' >/dev/null
grep -E "^RULE" $d/report.txt; grep -A14 "^RULE 7" $d/report.txt | grep RIGHT
grep -A8 "^RIGHT hand (support" $d/report.txt
