#!/bin/bash
# both.sh ["<eval run after the fits are applied; its result is printed>"]: fresh session, applies rfit.txt and lfit.txt, optional eval, then scans rest and prints both hands' rule lines. Nothing saved.
source GripShots/fx.sh >/dev/null 2>&1; export T=900
startplay 8; selsar; step 400
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; return 1;' >/dev/null
ev "var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); o.ApplyFit(\"R\",\"$(cat GripShots/fix/rfit.txt)\"); return o.ApplyFit(\"L\",\"$(cat GripShots/fix/lfit.txt)\");" >/dev/null; step 150
[ -n "$1" ] && ev "$1"
step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1
S=HoldScans/$(ls -t HoldScans | grep ^2026 | head -1); echo "### $S"; grep -E "^  (RIGHT|LEFT) |^RULE|NOT ON|PENETR" $S/report.txt | cut -c1-150
