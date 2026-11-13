#!/bin/bash
# usage: run_pose.sh "<C# statement that sets the pose>"   (uses the cached solve)
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return UnityEngine.Time.frameCount;" >/dev/null 2>&1; }
unity command editor.playmode stop >/dev/null 2>&1; sleep 2
unity command editor.playmode start >/dev/null 2>&1; sleep 5
for i in $(seq 1 25); do step 10; sleep 1; done
unity command eval 'var a=UnityEngine.Object.FindFirstObjectByType<WeaponAim>(); typeof(WeaponAim).GetMethod("Select",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(a,new object[]{6}); return "ok";' >/dev/null 2>&1
step 60
unity command eval "$1 return 1;" >/dev/null 2>&1
step 150
unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1
d=HoldScans/$(ls -t HoldScans | head -1); echo $d
grep -E "palm  |tip|RULE" $d/report.txt
