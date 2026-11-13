#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo 1 > GripShots/fix/rightonly.txt
startplay 8; selsar; step 150
ev 'var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); return o.Probe(false,1146)+" | "+o.Probe(false,1142);' > GripShots/fix/q.txt
echo 0 > GripShots/fix/rightonly.txt
