#!/bin/bash
# arm-vs-body scan of all six poses (one play session). usage: arm_all.sh
source GripShots/fx.sh
export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
for s in "rest|WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0;" "half|WeaponAim.DebugForceAim=0.5f;" "full|WeaponAim.DebugForceAim=1f;" "sprint|WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;" "mag|ArtistView.DebugForceSprint=false; OwnHands.DebugHold=1;" "charge|OwnHands.DebugHold=2;"; do
  n=${s%%|*}; c=${s#*|}
  ev "$c return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "== $n  $d"; echo "$n $d" >> GripShots/fix/scans_arm.txt
  sed -n '/^ARM vs BODY/,/^RULE 6/p' $d/report.txt | grep -E "RIGHT arm|LEFT arm|deepest|near plane|POSTURE|upper arm:|forearm vs|WRIST|RULE"
done
ev 'OwnHands.DebugHold=0; WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null
