#!/bin/bash
source GripShots/fx.sh
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done
export T=200
for s in "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false;" "WeaponAim.DebugForceAim=0.5f;" "WeaponAim.DebugForceAim=1f;" "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;"; do
  ev "$s return 1;" >/dev/null; step 100; echo "== $s"; ev 'return GripTest.Bench(120);'
done
