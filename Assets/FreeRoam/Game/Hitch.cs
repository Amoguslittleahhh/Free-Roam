using System.Collections.Generic;
using UnityEngine;

// Which part of the game made a slow frame? Wrap work in "using (Hitch.Span("name"))"; the FPS counter prints the spans of every frame over 50 ms in its benchmark.
// "steps n" = physics steps run to catch up in that frame (100 a second: a 60 ms frame is followed by one with 6), "GC" = the garbage collector ran.
public static class Hitch
{
    public struct Scope : System.IDisposable { public string n; public long t; public void Dispose() { float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1000f / System.Diagnostics.Stopwatch.Frequency; now.TryGetValue(n, out var v); now[n] = v + ms; } }
    static Dictionary<string, float> now = new Dictionary<string, float>(), last = new Dictionary<string, float>(); static int gc; static float fixedAt;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { now.Clear(); last.Clear(); gc = System.GC.CollectionCount(0); fixedAt = 0f; }
    public static Scope Span(string n) => new Scope { n = n, t = System.Diagnostics.Stopwatch.GetTimestamp() };
    public static Dictionary<string, float> Last => last;   // the frame that has just ended (after the counter turned the page), for PerfBench
    // called once per frame by the counter: what the frame that just ended spent
    public static string Frame(bool slow)
    {
        (now, last) = (last, now); now.Clear(); int g = System.GC.CollectionCount(0); bool col = g != gc; gc = g;
        int steps = Mathf.RoundToInt((Time.fixedTime - fixedAt) / Time.fixedDeltaTime); fixedAt = Time.fixedTime; if (!slow) return null;
        var sb = new System.Text.StringBuilder(); foreach (var kv in last) if (kv.Value > 1f) sb.Append(kv.Key).Append(' ').Append(kv.Value.ToString("0")).Append("ms ");
        if (steps > 3) sb.Append("steps ").Append(steps).Append(' '); if (col) sb.Append("GC"); return sb.Length > 0 ? " [" + sb.ToString().Trim() + "]" : "";
    }
}
