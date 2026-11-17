#!/bin/bash
# video.sh <partial true|false> <name>: review video of one reload, player's view and left side view next to each other (frozen frames at 20 per second of game time), written to GripShots/rv/<name>.mp4
source GripShots/fx.sh >/dev/null 2>&1; export T=300
D=GripShots/rv/$2; rm -rf $D; mkdir -p $D
if [ "$1" = "true" ]; then END=60; DUR=3.0; else END=89; DUR=3.5; fi
N=$(python -c "print(int($DUR*${FPS:-20}))")
ev "OwnHands.ConformOn=true; var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); a.DebugReload($1); return a.DebugReloadAt(0f);" >/dev/null   # frozen in the same call: a partial reload is over before a second call arrives
for i in $(seq 0 $N); do
  u=$(python -c "print(round($i*$END/$N,2))"); f=$(printf %03d $i)
  ev "var a=UnityEngine.Object.FindAnyObjectByType<ArtistView>(); return a.DebugReloadAt(${u}f);" >/dev/null; step 12
  bash GripShots/fix/shot.sh $D/fp_$f.png fp >/dev/null; bash GripShots/fix/shot.sh $D/left_$f.png left >/dev/null
done
ev 'ArtistView.DebugFreeze=false; return 1;' >/dev/null
ffmpeg -v error -y -framerate ${FPS:-20} -i $D/fp_%03d.png -framerate ${FPS:-20} -i $D/left_%03d.png -filter_complex "[0][1]hstack,tpad=stop_mode=clone:stop_duration=1" -c:v libx264 -pix_fmt yuv420p -crf 20 GripShots/rv/$2.mp4 && echo "wrote GripShots/rv/$2.mp4"
