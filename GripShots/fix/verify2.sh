#!/bin/bash
# verify2.sh: one session: partial reload sweep, empty reload sweep, then the four grip states (catches state left behind by a reload)
source GripShots/fx.sh >/dev/null 2>&1
startplay; selsar; step 300
echo "== partial"; bash GripShots/fix/reloadseq.sh true GripShots/fix/v2p 4 12 20 26 30 34 38 42 46 50 54 58
echo "== empty"; bash GripShots/fix/reloadseq.sh false GripShots/fix/v2e 4 12 20 26 30 34 38 42 46 50 54 58 62 66 70 74 78 82 86
step 200
for s in "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false;" "WeaponAim.DebugForceAim=0.5f;" "WeaponAim.DebugForceAim=1f;" "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;"; do
  ev "$s return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "== $s $d"; grep -E "RULE|NOT ON|PENETR|NOT TOUCH" $d/report.txt | grep -v "index   min"
done
ev "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;" >/dev/null
echo V2-done
