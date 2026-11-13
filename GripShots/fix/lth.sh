#!/bin/bash
# left-thumb candidates in one play session: args "t0 t1 t2 t3"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for c in "$@"; do
  set -- $c
  ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpL\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); g.GetType().GetField(\"th\").SetValue(g,new float[]{$1f,$2f,$3f,$4f}); return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "### $c $d"
  grep -E "^RULE (1|2|7)" $d/report.txt | sed 's/(.*)//' | paste -sd' '
  grep -A22 "^RULE 7" $d/report.txt | grep -E "GAP" | cut -c1-100
  grep -E "^  thumb  t0" $d/report.txt | tail -1 | cut -c1-110
done
unity command editor.playmode stop >/dev/null 2>&1
