#!/bin/bash
# play (paused, stepped by hand so the Editor never needs focus), select SAR, step until solved, capture
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return UnityEngine.Time.frameCount;" >/dev/null 2>&1; }
unity command editor.playmode stop >/dev/null 2>&1; sleep 2
unity command editor.playmode start >/dev/null 2>&1; sleep 5
for i in $(seq 1 25); do step 10; sleep 1; done
unity command eval 'OwnHands.DebugKeepRealistic=true; var a=UnityEngine.Object.FindFirstObjectByType<WeaponAim>(); typeof(WeaponAim).GetMethod("Select",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(a,new object[]{6}); return "ok";' >/dev/null 2>&1
for i in $(seq 1 60); do step 5; [ -f Assets/Resources/SarHoldSolved.json ] && break; sleep 2; done
step 200; sleep 20; step 50
unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1
d=HoldScans/$(ls -t HoldScans | head -1); echo $d
grep -E "tip|RULE|palm  " $d/report.txt
unity command console get 2>&1 | python -c "
import sys,re
t=sys.stdin.read()
for m in re.finditer(r'\"message\":\"(OwnHands.*?)\",\"stackTrace\"',t): print(m.group(1)[:900])
" | tail -3
