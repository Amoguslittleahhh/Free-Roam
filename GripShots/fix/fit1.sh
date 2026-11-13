#!/bin/bash
# in a running session: seed + fit + dump. args: wx wy wz mcp pip dip iters movePalm [scan]
source GripShots/fx.sh >/dev/null 2>&1; source GripShots/fix/mk.sh; export T=300
ev "$(mk $1 $2 $3 $4 $5 $6) var ohx=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var rr=ohx.GripFit($7,$8); return rr+\"\n\"+ohx.GfDump();"
if [ -n "$9" ]; then step 150; ev 'return HoldScan.Capture();' >/dev/null; sleep 1; echo "### $(ls -t HoldScans | head -1)"; fi
