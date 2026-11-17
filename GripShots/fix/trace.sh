#!/bin/bash
# trace.sh <partial true|false>: plays one real-time reload and prints, every ~0.1 s of game time, both hands' worst depth inside the gun (mm, solver distance on the shown skin) and the arm-in-body depth
source GripShots/fx.sh >/dev/null 2>&1; export T=300
ev "OwnHands.TraceLog=\"\"; OwnHands.TraceOn=true; UnityEngine.Object.FindAnyObjectByType<ArtistView>().DebugReload($1); return 1;" >/dev/null; sleep ${2:-7}
ev 'OwnHands.TraceOn=false; return OwnHands.TraceLog;' | tr ';' '\n'
