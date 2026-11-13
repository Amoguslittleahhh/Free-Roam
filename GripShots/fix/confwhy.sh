#!/bin/bash
# confwhy.sh: counts skin-conform passes per phase and which pose value triggered them (R/L + key index, count, largest change)
source GripShots/fx.sh >/dev/null 2>&1
w() { ev 'var sb=new System.Text.StringBuilder((UnityEditor.EditorApplication.isPlaying?"":"NOT PLAYING ")+"R "+OwnHands.NConfR+" L "+OwnHands.NConfL+" arm "+OwnHands.NConfArm+" ms "+OwnHands.MsConf.ToString("F0")+" lateMax "+OwnHands.MsLateMax.ToString("F0")+" | "); OwnHands.MsLateMax=0; OwnHands.NConfR=OwnHands.NConfL=OwnHands.NConfArm=0; OwnHands.MsConf=0; for(int i=0;i<52;i++) if(OwnHands.ConfWhy[i]>0){ sb.Append((i<26?"R":"L")+(i%26)+"x"+OwnHands.ConfWhy[i]+"("+OwnHands.ConfWhyD[i].ToString("G3")+") "); OwnHands.ConfWhy[i]=0; OwnHands.ConfWhyD[i]=0;} return sb.ToString();'; }
startplay; selsar >/dev/null; sleep 6; echo "startup: $(w)"
ph() { ev "$2 return 1;" >/dev/null; sleep ${3:-3}; echo "$1: $(w)"; }
ph fire "ArtistView.DebugFire=true;" 4
ph after "ArtistView.DebugFire=false;" 2
ph aim "WeaponAim.DebugForceAim=1f;"
ph unaim "WeaponAim.DebugForceAim=-1f;"
ph sprint "ArtistView.DebugForceSprint=true;"
ph unsprint "ArtistView.DebugForceSprint=false;"
ph reload "UnityEngine.Object.FindAnyObjectByType<ArtistView>().DebugReload(false);" 5
