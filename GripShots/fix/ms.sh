#!/bin/bash
# ms.sh "<statics>" [seconds]: in a running session sets statics, then prints the average OwnHands.LateUpdate and FixArm cost per frame
source GripShots/fx.sh >/dev/null 2>&1
ev "$1 OwnHands.MsLate=0; OwnHands.MsFix=0; OwnHands.NLate=0; OwnHands.MsLateMax=0; OwnHands.MsFixMax=0; return 1;" >/dev/null; sleep ${2:-3}
ev 'int n=Mathf.Max(1,OwnHands.NLate); return "late "+(OwnHands.MsLate/n).ToString("F2")+" max "+OwnHands.MsLateMax.ToString("F1")+" | fix "+(OwnHands.MsFix/n).ToString("F2")+" max "+OwnHands.MsFixMax.ToString("F1")+" frames "+n;'
