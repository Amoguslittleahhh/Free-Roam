#!/bin/bash
# wrist position + orientation sweep. args: "wx wy wz fx fy fz dx dy dz"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for c in "$@"; do
  set -- $c
  ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpR\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var t=g.GetType(); t.GetField(\"wrist\").SetValue(g,new UnityEngine.Vector3($1f,$2f,$3f)); t.GetField(\"fwd\").SetValue(g,new UnityEngine.Vector3($4f,$5f,$6f)); t.GetField(\"dorsal\").SetValue(g,new UnityEngine.Vector3($7f,$8f,$9f)); return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "### $c $d"
done
unity command editor.playmode stop >/dev/null 2>&1
