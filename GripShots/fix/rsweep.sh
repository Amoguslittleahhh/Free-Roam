#!/bin/bash
# right-hand finger sweep in one play session. args: "m1 p1 d1 m2 p2 d2 m3 p3 d3" (middle, ring, little: mcp pip dip)
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for c in "$@"; do
  set -- $c
  ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpR\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var t=g.GetType(); var a=(float[])t.GetField(\"mcp\").GetValue(g); var b=(float[])t.GetField(\"pip\").GetValue(g); var d=(float[])t.GetField(\"dip\").GetValue(g); a[1]=$1f;b[1]=$2f;d[1]=$3f;a[2]=$4f;b[2]=$5f;d[2]=$6f;a[3]=$7f;b[3]=$8f;d[3]=$9f; return 1;"; step 150
  ev 'var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var h=typeof(OwnHands).GetField("hR",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); return string.Join(",",(float[])h.GetType().GetField("mcp").GetValue(h))+" | "+string.Join(",",(float[])h.GetType().GetField("pip").GetValue(h));'
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "### $c $d"
done
unity command editor.playmode stop >/dev/null 2>&1
