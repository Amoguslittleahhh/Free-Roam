#!/bin/bash
# raw.sh <partial true|false> "<u list>" [conform true|false]: frozen reload frames, the hands as shown while MOVING (skin correction off by default): depth inside the gun per hand
source GripShots/fx.sh >/dev/null 2>&1; export T=300
ev "OwnHands.ConformOn=${3:-false}; var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); a.DebugReload($1); return a.DebugReloadAt(0f);" >/dev/null   # frozen in the same call (a partial reload is over before a second call arrives)
for u in $2; do ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return a.DebugReloadAt(${u}f);" >/dev/null; step ${SETTLE:-25}; echo "u $u $(ev 'return UnityEngine.Object.FindAnyObjectByType<OwnHands>().TraceBoth();')"; done
ev 'OwnHands.ConformOn=true; ArtistView.DebugFreeze=false; return 1;' >/dev/null
