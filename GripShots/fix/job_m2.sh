#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
bash GripShots/fix/rh_fast.sh 3 > GripShots/fix/rh_f3.log 2>&1
unity command editor.playmode stop >/dev/null 2>&1; sleep 3
bash GripShots/fix/rh_fast.sh 4 > GripShots/fix/rh_f4.log 2>&1
unity command editor.playmode stop >/dev/null 2>&1; sleep 3
echo 0 > GripShots/fix/rightonly.txt
bash GripShots/fx_all.sh > GripShots/fix/all6.log 2>&1
