#!/bin/bash
# v4.sh: one session: empty reload sweep (rule summary + every PENETR/arm line), then rest/half/full/sprint
source GripShots/fx.sh >/dev/null 2>&1; export T=300
[ -n "$NOSTART" ] || { startplay 8; selsar; step 650; }
ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); a.DebugReload(${1:-false}); return a.DebugReloadAt(0f);"
for u in ${2:-4 12 20 30 40 50 58 62 66 70 74 78 82 86}; do
  ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return a.DebugReloadAt(${u}f);" >/dev/null; step 45
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1; S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1)
  echo "u $u $S $(grep -E '^RULE [1356]' $S/report.txt | sed 's/([^)]*)//g;s/RULE //' | paste -sd' ')"; grep -E "PENETR|inside +[1-9]" $S/report.txt | cut -c1-200
done
ev 'ArtistView.DebugFreeze=false; return 1;' >/dev/null; step 250
for s in "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false;" "WeaponAim.DebugForceAim=0.5f;" "WeaponAim.DebugForceAim=1f;" "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;"; do
  ev "$s return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "== $s $d"; grep -E "^RULE|NOT ON|PENETR|NOT TOUCH|GAP|wrist: total" $d/report.txt | cut -c1-150
done
ev "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;" >/dev/null
