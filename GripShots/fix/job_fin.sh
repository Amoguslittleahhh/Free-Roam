#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
echo 7 > GripShots/fix/rightonly.txt; rm -f GripShots/fix/rf_done
source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 8; selsar; step 120; for i in $(seq 1 60); do [ -f GripShots/fix/rf_done ] && break; step 20; done; step 50
unity command editor.playmode stop >/dev/null 2>&1; sleep 3
echo 0 > GripShots/fix/rightonly.txt
bash GripShots/fx_all.sh > GripShots/fix/all6.log 2>&1
