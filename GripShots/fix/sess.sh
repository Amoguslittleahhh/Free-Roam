#!/bin/bash
# start one paused play session with the SAR selected at rest (kept running; stop with: unity command editor.playmode stop)
source GripShots/fx.sh >/dev/null 2>&1; export T=300
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;'
