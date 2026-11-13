#!/bin/bash
cd "C:/Users/Tan Xuan Yu Alexus/Desktop/unity stuff/gta 6 ig/My project"
source GripShots/fx.sh >/dev/null 2>&1; export T=200
echo 1 > GripShots/fix/rightonly.txt
startplay 8; selsar; step 120
ev 'var o=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var bf=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var t=typeof(OwnHands); var bp=(UnityEngine.Transform)t.GetField("basePiv",bf).GetValue(o); var av=(ArtistView)t.GetField("av",bf).GetValue(o); var mt=av.SarMagT; var ms=(GunSurface)t.GetField("magSurf",bf).GetValue(o); string r="magT local "+bp.InverseTransformPoint(mt.position).ToString("F3")+" rot(gun) "+(UnityEngine.Quaternion.Inverse(bp.rotation)*mt.rotation).eulerAngles.ToString("F0"); if(ms!=null) r+=" magSurf(local) min "+ms.BoundsMin.ToString("F3")+" max "+ms.BoundsMax.ToString("F3"); var ct=av.SarChargeT; r+=" | chargeT local "+bp.InverseTransformPoint(ct.position).ToString("F3"); return r;' > GripShots/fix/q.txt
echo 0 > GripShots/fix/rightonly.txt
