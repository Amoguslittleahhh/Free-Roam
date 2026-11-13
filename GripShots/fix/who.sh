source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 12; selsar; for i in 1 2 3 4 5 6; do step 100; done; step 100
ev 'WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=false; OwnHands.DebugHold=0; return 1;' >/dev/null; step 150
ev 'return UnityEngine.Object.FindAnyObjectByType<OwnHands>().WhoInside(true);'
unity command editor.playmode stop >/dev/null 2>&1
