#!/bin/bash
# left-hand finger sweep. args: 12 numbers: index mcp pip dip, middle .., ring .., little ..
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null
for c in "$@"; do
  set -- $c
  ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpL\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var t=g.GetType(); var a=(float[])t.GetField(\"mcp\").GetValue(g); var b=(float[])t.GetField(\"pip\").GetValue(g); var d=(float[])t.GetField(\"dip\").GetValue(g); a[0]=$1f;b[0]=$2f;d[0]=$3f;a[1]=$4f;b[1]=$5f;d[1]=$6f;a[2]=$7f;b[2]=$8f;d[2]=$9f;a[3]=${10}f;b[3]=${11}f;d[3]=${12}f; return 1;" >/dev/null; step 150
  ev 'return HoldScan.Capture();' >/dev/null; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "### $c $d"
done
unity command editor.playmode stop >/dev/null 2>&1
