#!/bin/bash
# one play session, all states; prints the rules lines of each scan.  usage: fx_all.sh [fresh]  (fresh = start a new play session)
source GripShots/fx.sh
export T=200
if [ "$1" != "keep" ]; then startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; for i in $(seq 1 60); do [ -f Assets/Resources/SarHoldRefined.json ] && break; step 3; sleep 10; done; step 100; fi
for s in "rest|WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0;" "half|WeaponAim.DebugForceAim=0.5f;" "full|WeaponAim.DebugForceAim=1f;" "sprint|WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;" "mag|ArtistView.DebugForceSprint=false; OwnHands.DebugHold=1;" "charge|OwnHands.DebugHold=2;"; do
  n=${s%%|*}; c=${s#*|}
  ev "$c return 1;" >/dev/null; step 150; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "== $n  $d"; echo "$n $d" >> GripShots/fix/scans.txt
  grep -E "^RULE|NOT ON|PENETR|NOT TOUCH|deepest [0-9.]* mm\)   (TOUCH|NOT)" $d/report.txt | grep -v exempt
done
ev 'OwnHands.DebugHold=0; WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null
