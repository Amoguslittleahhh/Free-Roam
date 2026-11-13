#!/bin/bash
# one play session: normal rest, then the support hand held on the magazine (1) and on the charging handle (2) at their rest positions
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return 1;" >/dev/null 2>&1; }
unity command editor.playmode stop >/dev/null 2>&1; sleep 2
unity command editor.playmode start >/dev/null 2>&1; sleep 5
for i in $(seq 1 12); do step 10; sleep 1; done
unity command eval 'var a=UnityEngine.Object.FindFirstObjectByType<WeaponAim>(); typeof(WeaponAim).GetMethod("Select",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(a,new object[]{6}); return "ok";' >/dev/null 2>&1
step 120
for s in "OwnHands.DebugHold=0;" "OwnHands.DebugHold=1;" "OwnHands.DebugHold=2;"; do
  unity command eval "$s return 1;" >/dev/null 2>&1; step 100
  unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "== $s $d"; sed -n '/^LEFT/,/^RULE 1/p' $d/report.txt | cut -c1-140
done
