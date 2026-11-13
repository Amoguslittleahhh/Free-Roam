using UnityEngine;

// Editor test helpers for the grip work (called through `unity command eval`): frame-time benchmark of the paused Step() loop.
public static class GripTest
{
#if UNITY_EDITOR
    public static string Ping() { return "v2"; }
    // average milliseconds per Step(): total, and the share spent in OwnHands.LateUpdate and in FixArm
    public static string Bench(int frames)
    {
        UnityEditor.EditorApplication.isPaused = true;
        for (int i = 0; i < 10; i++) UnityEditor.EditorApplication.Step();
        OwnHands.MsLate = 0; OwnHands.MsFix = 0; OwnHands.NLate = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < frames; i++) UnityEditor.EditorApplication.Step();
        double tot = sw.Elapsed.TotalMilliseconds;
        return "frame " + (tot / frames).ToString("F2") + " ms | OwnHands.LateUpdate " + (OwnHands.MsLate / Mathf.Max(1, OwnHands.NLate)).ToString("F2") + " ms (FixArm " + (OwnHands.MsFix / Mathf.Max(1, OwnHands.NLate)).ToString("F2") + " ms) over " + OwnHands.NLate + " frames";
    }
    // writes the gun, magazine and charging handle surfaces (gun space) to GripShots/fix/*.obj and returns their bounds
    public static string DumpSurfaces()
    {
        var o = Object.FindAnyObjectByType<OwnHands>(); var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; var t = typeof(OwnHands); string r = "";
        foreach (var n in new[] { "surf", "magSurf", "chargeSurf" })
        {
            var g = (GunSurface)t.GetField(n, bf).GetValue(o); if (g == null) { r += n + " null; "; continue; }
            g.DumpObj("GripShots/fix/" + n + ".obj"); r += n + " " + g.TriCount + " tris min " + g.BoundsMin.ToString("F3") + " max " + g.BoundsMax.ToString("F3") + "; ";
        }
        return r;
    }
#endif
}
// touch
