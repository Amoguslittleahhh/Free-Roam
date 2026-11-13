mk () 
{ 
    echo 'var oh0=UnityEngine.Object.FindAnyObjectByType<OwnHands>(); var g0=typeof(OwnHands).GetField("gpR",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(oh0); var t0=g0.GetType(); var a0=(float[])t0.GetField("mcp").GetValue(g0); var b0=(float[])t0.GetField("pip").GetValue(g0); var d0=(float[])t0.GetField("dip").GetValue(g0); for(int i=1;i<4;i++){a0[i]='$4'f;b0[i]='$5'f;d0[i]='$6'f;} t0.GetField("wrist").SetValue(g0,new UnityEngine.Vector3('$1'f,'$2'f,'$3'f)); OwnHands.GfTip=40f;'
}
