#!/bin/bash
source GripShots/fx.sh >/dev/null 2>&1
export T=200
startplay 12; selsar
for i in $(seq 1 600); do [ -f Assets/Resources/SarHoldRefined.json ] && echo CACHE && break; step 15; done
sleep 3; step 20
bash GripShots/fx_all.sh keep
echo finished
