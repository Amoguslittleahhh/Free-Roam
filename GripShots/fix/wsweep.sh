#!/bin/bash
# right-hand wrist sweep with fixed best finger curls. args: "wx wy wz"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for c in "$@"; do
  set -- $c
  ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpR\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var t=g.GetType(); var a=(float[])t.GetField(\"mcp\").GetValue(g); var b=(float[])t.GetField(\"pip\").GetValue(g); var d=(float[])t.GetField(\"dip\").GetValue(g); a[1]=58f;b[1]=70f;d[1]=50f;a[2]=30f;b[2]=104f;d[2]=40f;a[3]=20f;b[3]=100f;d[3]=50f; t.GetField(\"wrist\").SetValue(g,new UnityEngine.Vector3($1f,$2f,$3f)); return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "### $c $d"
done
unity command editor.playmode stop >/dev/null 2>&1
