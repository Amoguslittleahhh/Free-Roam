#!/bin/bash
# magazine-hold tuning: authored mag hold (mode 7), scan the magazine pose only
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo 7 > GripShots/fix/rightonly.txt; rm -f GripShots/fix/rf_done
startplay 8; selsar; step 120
for i in $(seq 1 60); do [ -f GripShots/fix/rf_done ] && break; step 20; done; step 100
ev 'OwnHands.DebugHold=1; return 1;' >/dev/null; step 150
ev 'return HoldScan.Capture();' >/dev/null; sleep 1
d=HoldScans/$(ls -t HoldScans | head -1); echo "scan $d"
grep -E "^RULE (1|2|3|5) " $d/report.txt | sed 's/(.*)//'
sed -n '/^LEFT hand, real mesh/,/^HAND vs HAND/p' $d/report.txt | grep -E "^  [a-z]+ +min|tip" | cut -c1-100
ev 'return UnityEngine.Object.FindAnyObjectByType<OwnHands>().DumpHandsGun("GripShots/fix/hands_mag.obj") + " " + GripTest.DumpSurfaces();' > GripShots/fix/dump_mag.txt
grep -E "HAND vs HAND" $d/report.txt | cut -c1-150
grep -A9 "^LEFT hand (support" $d/report.txt | cut -c1-175
unity command editor.playmode stop >/dev/null 2>&1; echo 0 > GripShots/fix/rightonly.txt
