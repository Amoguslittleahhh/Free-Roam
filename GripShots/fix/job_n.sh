#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo "-0.034 -0.093 0.0  0 -0.954 0.30  90 90 90 90  85 85 85 85  30 30 30 30  -37 -11 1 -15" > GripShots/fix/mag_override.txt
echo 7 > GripShots/fix/rightonly.txt; rm -f GripShots/fix/rf_done
startplay 8; selsar; step 120; for i in $(seq 1 60); do [ -f GripShots/fix/rf_done ] && break; step 20; done; step 100
ev 'OwnHands.DebugHold=1; return 1;' >/dev/null; step 150
ev 'var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return "L near: "+o.NearestTo(false,new UnityEngine.Vector3(0.012f,-0.022f,-0.157f))+" R near: "+o.NearestTo(true,new UnityEngine.Vector3(0.012f,-0.022f,-0.157f));' > GripShots/fix/q.txt
unity command editor.playmode stop >/dev/null 2>&1; echo 0 > GripShots/fix/rightonly.txt; rm -f GripShots/fix/mag_override.txt
