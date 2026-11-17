#!/bin/bash
# wr.sh: fresh session at full aim; for each "<statics>" argument sets them, scans, prints the wrist/posture lines of the firing arm
source GripShots/fx.sh >/dev/null 2>&1; export T=300
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null; step 150
for s in "$@"; do
  ev "$s return 1;" >/dev/null; step 100
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "== $s $S"; grep -E "upper arm:|wrist: total|^RULE" $S/report.txt | cut -c1-170
done
