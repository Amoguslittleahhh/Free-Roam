source GripShots/fx.sh >/dev/null 2>&1; export T=200
startplay 8; selsar; step 200
set -- 38 55 20 38 55 20 38 55 20
ev "var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField(\"gpR\",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var t=g.GetType(); var a=(float[])t.GetField(\"mcp\").GetValue(g); var b=(float[])t.GetField(\"pip\").GetValue(g); var d=(float[])t.GetField(\"dip\").GetValue(g); a[1]=$1f;b[1]=$2f;d[1]=$3f;a[2]=$4f;b[2]=$5f;d[2]=$6f;a[3]=$7f;b[3]=$8f;d[3]=$9f; return 1;"
step 150
ev 'var oh=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g=typeof(OwnHands).GetField("gpR",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var a=(float[])g.GetType().GetField("mcp").GetValue(g); var h=typeof(OwnHands).GetField("hR",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh); var hm=(float[])h.GetType().GetField("mcp").GetValue(h); return string.Join(",",a)+" | hand "+string.Join(",",hm);'
unity command editor.playmode stop >/dev/null 2>&1
