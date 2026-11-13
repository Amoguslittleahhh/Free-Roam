#!/bin/bash
# verify3.sh: quick check of the phases that failed last time (partial 20 26 42 54, empty 62 70, sprint) + rest
source GripShots/fx.sh >/dev/null 2>&1
startplay; selsar; step 300
echo "== partial"; bash GripShots/fix/reloadseq.sh true GripShots/fix/v3p 20 26 34 42 54
echo "== empty"; bash GripShots/fix/reloadseq.sh false GripShots/fix/v3e 30 62 66 70
step 200
for s in "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false;" "WeaponAim.DebugForceAim=1f;" "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;"; do
  ev "$s return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "== $s $d"; grep -E "RULE [123569]|sideways" $d/report.txt | sed 's/(abduction.*deg),//' | cut -c1-150
done
ev "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;" >/dev/null
