#!/bin/bash
# one play session, all four states: rest, half aim, full aim, sprint (no restart between scans)
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return 1;" >/dev/null 2>&1; }
unity command editor.playmode stop >/dev/null 2>&1; sleep 2
unity command editor.playmode start >/dev/null 2>&1; sleep 5
for i in $(seq 1 12); do step 10; sleep 1; done
unity command eval 'var a=UnityEngine.Object.FindFirstObjectByType<WeaponAim>(); typeof(WeaponAim).GetMethod("Select",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(a,new object[]{6}); return "ok";' >/dev/null 2>&1
step 120
for s in "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false;" "WeaponAim.DebugForceAim=0.5f;" "WeaponAim.DebugForceAim=1f;" "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;"; do
  unity command eval "$s return 1;" >/dev/null 2>&1; step 150
  unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1; sleep 1
  d=HoldScans/$(ls -t HoldScans | head -1); echo "== $s"; grep -E "RULE|NOT ON|PENETR|NOT TOUCH" $d/report.txt | grep -v "index   min"
done
