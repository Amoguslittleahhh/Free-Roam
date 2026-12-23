using System.Collections.Generic;
using UnityEngine;

// Which part of the game made a slow frame? Wrap work in "using (Hitch.Span("name"))"; the FPS counter prints the spans of every frame over 50 ms in its benchmark.
public static class Hitch
{
    public struct Scope : System.IDisposable { public string n; public long t; public void Dispose() { float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t) * 1000f / System.Diagnostics.Stopwatch.Frequency; now.TryGetValue(n, out var v); now[n] = v + ms; } }
    static Dictionary<string, float> now = new Dictionary<string, float>(), last = new Dictionary<string, float>(); static int gc, gcLast;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { now.Clear(); last.Clear(); }
    public static Scope Span(string n) => new Scope { n = n, t = System.Diagnostics.Stopwatch.GetTimestamp() };
    // called once per frame by the counter: what the frame that just ended spent
    public static string Frame(bool slow)
    {
        (now, last) = (last, now); now.Clear(); int g = System.GC.CollectionCount(0); bool col = g != gc; gc = g; if (!slow) return null;
        var sb = new System.Text.StringBuilder(); foreach (var kv in last) if (kv.Value > 1f) sb.Append(kv.Key).Append(' ').Append(kv.Value.ToString("0")).Append("ms "); if (col) sb.Append("GC"); return sb.Length > 0 ? " [" + sb.ToString().Trim() + "]" : "";
    }
}
