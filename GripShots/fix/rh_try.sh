#!/bin/bash
# re-solve the right hand only (cache signature changes with SarHold.Firing), then scan rest pose and dump hands
source GripShots/fx.sh >/dev/null 2>&1; export T=200
M0=$(stat -c %Y Assets/Resources/SarHoldRefined.json 2>/dev/null || echo 0)
startplay 12; selsar
for i in $(seq 1 300); do M=$(stat -c %Y Assets/Resources/SarHoldRefined.json 2>/dev/null || echo 0); [ "$M" != "$M0" ] && echo REFINED $i && break; step 15; done
step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null; step 150
ev 'return HoldScan.Capture();' >/dev/null; sleep 1
d=HoldScans/$(ls -t HoldScans | head -1); echo "scan $d"
ev 'return UnityEngine.Object.FindAnyObjectByType<OwnHands>().DumpHandsGun("GripShots/fix/hands.obj");'
grep -E "^RULE" $d/report.txt; grep -A12 "^RULE 7" $d/report.txt | grep RIGHT
