#!/bin/bash
# live.sh <partial true|false> <delays...>: in a running session plays the reload in real time once per delay and scans at that moment; prints rules and every penetration
source GripShots/fx.sh >/dev/null 2>&1; export T=300; P=$1; shift
ev 'ArtistView.DebugFreeze=false; ArtistView.DebugForceSprint=false; WeaponAim.DebugForceAim=-1f; return 1;' >/dev/null; sleep 3
for dl in "$@"; do
  ev "UnityEngine.Object.FindAnyObjectByType<ArtistView>().DebugReload($P); return 1;" >/dev/null; python -c "import time;time.sleep($dl)"
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1; S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1)
  echo "dl $dl $S $(grep -E '^RULE [1356]' $S/report.txt | sed 's/([^)]*)//g;s/RULE //' | paste -sd' ') | $(grep PENETR $S/report.txt | awk '{print $1,$3}' | paste -sd';')"; sleep 4.5
done
