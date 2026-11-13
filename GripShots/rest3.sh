#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
step() { unity command eval "UnityEditor.EditorApplication.isPaused=true; for(int i=0;i<$1;i++) UnityEditor.EditorApplication.Step(); return 1;" >/dev/null 2>&1; }
unity command eval 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null 2>&1
for n in 1 2 3 4; do step 40; unity command eval 'return HoldScan.Capture();' >/dev/null 2>&1; d=HoldScans/$(ls -t HoldScans | head -1); echo "== $n"; grep -E "RULE|PENETR" $d/report.txt; done
