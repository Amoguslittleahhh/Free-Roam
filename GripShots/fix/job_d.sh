#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo "0.0465 -0.0229 -0.1381  25 80 64 0" > GripShots/fix/firing_override.txt
echo 3 > GripShots/fix/rightonly.txt; rm -f GripShots/fix/rf_done
startplay 8; selsar; step 120; for i in $(seq 1 60); do [ -f GripShots/fix/rf_done ] && break; step 20; done; step 150
ev 'var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return "thumb: "+o.DeepestPerSurface(true,5)+" || palm: "+o.DeepestPerSurface(true,0);' > GripShots/fix/q.txt
unity command editor.playmode stop >/dev/null 2>&1; rm -f GripShots/fix/firing_override.txt; echo 0 > GripShots/fix/rightonly.txt
