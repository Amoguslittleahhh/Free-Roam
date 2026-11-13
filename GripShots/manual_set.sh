#!/bin/bash
# usage: manual_set.sh "<SetRight spec>"  -> pose, capture, render (prefix GripShots/h_), print rules
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return 1;" >/dev/null 2>&1; }
unity command eval "UnityEngine.Object.FindFirstObjectByType<OwnHands>().SetRight(\"$1\"); return 1;" 2>&1 | grep -o '"success":[a-z]*'
step 40
unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1; sleep 1
d=HoldScans/$(ls -t HoldScans | head -1); echo $d
AUTOCTR=1 python Tools/scan_view.py $d/scan.obj GripShots/h 0 0 0 0.12 | tail -1
grep -E "palm  |tip|RULE" $d/report.txt | head -14
