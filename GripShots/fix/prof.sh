#!/bin/bash
# prof.sh: profiles a fresh play session: startup, idle, firing, aim, sprint, reload. Prints frame times and the top costs per phase (Unity profiler data).
source GripShots/fx.sh >/dev/null 2>&1
fr() { ev 'return UnityEditorInternal.ProfilerDriver.lastFrameIndex;'; }
dump() { ev "$(sed "s/FROM/$1/;s/TO/$2/" GripShots/fix/profdump.cs)" | head -${3:-9}; }
unity command editor.playmode stop >/dev/null 2>&1; sleep 2
ev 'UnityEditorInternal.ProfilerDriver.ClearAllFrames(); UnityEditorInternal.ProfilerDriver.profileEditor=false; UnityEditorInternal.ProfilerDriver.enabled=true; return 1;' >/dev/null
unity command editor.playmode start >/dev/null 2>&1; sleep 4; ev 'UnityEditor.EditorApplication.isPaused=false; return 1;' >/dev/null; selsar >/dev/null; sleep 8; A=$(fr)
echo "== startup (0..$A)"; dump 0 $A 12
ph() { ev "$2 return 1;" >/dev/null; sleep ${3:-4}; B=$(fr); echo "== $1"; dump $((A+4)) $((B-2)); A=$B; }
ph idle "" 3
ph firing "ArtistView.DebugFire=true;" 5
ph after-fire "ArtistView.DebugFire=false;" 3
ph aim "WeaponAim.DebugForceAim=1f;" 3
ph sprint "WeaponAim.DebugForceAim=-1f; ArtistView.DebugForceSprint=true;" 3
ph reload "ArtistView.DebugForceSprint=false; UnityEngine.Object.FindAnyObjectByType<ArtistView>().DebugReload(false);" 5
ev 'UnityEditorInternal.ProfilerDriver.enabled=false; return "paused "+UnityEditor.EditorApplication.isPaused;'
