using UnityEngine;
using UnityEngine.InputSystem;

// Experimental FPS counter (top-left). F3 shows/hides, Shift+F3 resets the session stats.
//   now  = frames / time over the last 0.5 s (refreshed 4x a second)
//   avg  = session average: total frames / total time (so long frames weigh by their length, like a benchmark)
//   1% low = average FPS of the slowest 1 % of frames (session, by frame count), from a 0.05 ms frame-time histogram
//   also: 1% low over the last 10 s, worst frame, and a frame-time graph of the last ~5 s (green < 16.7 ms, yellow < 33.3 ms, red above).
// Frames over 0.5 s count as stalls and stay out of the stats. Uses unscaled real time, so it keeps measuring while paused. The first second after start/reset is skipped (load hitches).
public class FpsCounter : MonoBehaviour
{
    public static FpsCounter I;
    public static bool Show = true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Show = true; }

    const float BIN = 0.00005f; const int BINS = 10000;          // 0.05 ms bins up to 500 ms
    readonly int[] hist = new int[BINS];
    long frames, stalls; double total, worst; float startT;

    const int RING = 4096; readonly float[] ring = new float[RING]; int head, count;   // recent frame times (s)
    float nowFps, low1Recent, refreshT; string line;
    Texture2D white; GUIStyle st;

    public static FpsCounter Create(Transform parent) { var go = new GameObject("FpsCounter"); go.transform.SetParent(parent, false); return I = go.AddComponent<FpsCounter>(); }

    public void ResetStats() { System.Array.Clear(hist, 0, BINS); frames = stalls = 0; total = worst = 0; count = head = 0; startT = Time.unscaledTime; }
    void Start() { ResetStats(); white = Texture2D.whiteTexture; }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.f3Key.wasPressedThisFrame) { if (kb.shiftKey.isPressed) ResetStats(); else Show = !Show; }

        float dt = Time.unscaledDeltaTime; string why = Hitch.Frame(dt > 0.05f);
        if (dt <= 0f || Time.unscaledTime - startT < 1f) return;
        if (dt > 0.5f) { stalls++; return; }   // editor stalls, breakpoints, alt-tab freezes: counted, kept out of the FPS stats
        frames++; total += dt; if (dt > worst) worst = dt;
        hist[Mathf.Min((int)(dt / BIN), BINS - 1)]++;
        ring[head] = dt; head = (head + 1) % RING; if (count < RING) count++;

        if (dt > 0.05f && benchEnd > 0f && hitches.Count < 200) hitches.Add((Time.unscaledTime - benchStart).ToString("0.0") + "s " + (dt * 1000f).ToString("0") + "ms" + why);
        if (Time.unscaledTime >= refreshT) { refreshT = Time.unscaledTime + 0.25f; Refresh(); }
    }

    // Hands-off benchmark: one call, then nothing should touch the Editor. Waits `delay` s (lets the call itself and any streaming settle),
    // resets, measures `secs` s, then writes the report to _work/fps/bench.txt (read it from disk, not through the Editor).
    float benchAt, benchEnd, benchSecs, benchStart; readonly System.Collections.Generic.List<string> hitches = new System.Collections.Generic.List<string>();
    public static string Bench(float delay, float secs)
    {
        if (I == null) return "no counter";
        I.benchAt = Time.unscaledTime + delay; I.benchSecs = secs; I.benchEnd = 0f;
        try { System.IO.File.Delete(BenchPath); } catch { }
        return "bench in " + delay + " s for " + secs + " s -> " + BenchPath;
    }
    static string BenchPath => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../_work/fps/bench.txt"));
    void LateUpdate()
    {
        if (benchAt > 0f && Time.unscaledTime >= benchAt) { benchAt = 0f; ResetStats(); startT -= 1f; hitches.Clear(); benchStart = Time.unscaledTime; benchEnd = benchStart + benchSecs; }
        if (benchEnd > 0f && Time.unscaledTime >= benchEnd)
        {
            benchEnd = 0f; Refresh();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + Screen.width + "x" + Screen.height + "  " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ")  editor=" + Application.isEditor);
            sb.AppendLine(string.Format("avg {0:0.0} fps | 1% low {1:0.0} | 0.1% low {2:0.0} | worst {3:0.0} ms | frames {4} in {5:0.0} s | stalls >0.5 s: {6}", Average, Low1, LowPct(0.001), worst * 1000.0, frames, total, stalls));
            sb.AppendLine("frames over 50 ms (" + hitches.Count + "): " + string.Join(", ", hitches));
            try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(BenchPath)); System.IO.File.WriteAllText(BenchPath, sb.ToString()); } catch (System.Exception e) { Debug.LogWarning("FPS bench: " + e.Message); }
            Debug.Log("FPS bench\n" + sb);
        }
    }

    // frame times of the last `sec` seconds, newest first
    int Recent(float sec, float[] buf)
    {
        int n = 0; float t = 0f;
        for (int i = 0; i < count && t < sec; i++) { float d = ring[(head - 1 - i + RING) % RING]; buf[n++] = d; t += d; }
        return n;
    }
    readonly float[] tmp = new float[RING];

    void Refresh()
    {
        int n = Recent(0.5f, tmp); float s = 0f; for (int i = 0; i < n; i++) s += tmp[i];
        nowFps = s > 0f ? n / s : 0f;

        n = Recent(10f, tmp); System.Array.Sort(tmp, 0, n);
        int k = Mathf.Max(1, n / 100); s = 0f; for (int i = n - k; i < n; i++) s += tmp[i];
        low1Recent = n > 0 ? k / s : 0f;

        line = string.Format("{0,4:0} fps  now\n{1,4:0} fps  avg\n{2,4:0} fps  1% low\n{3,4:0} fps  1% low (10 s)\n{4,4:0.0} ms  worst  ·  {5:0}s  ·  {6} stalls",
            nowFps, Average, Low1, low1Recent, worst * 1000.0, total, stalls);
    }

    public float Average => total > 0 ? (float)(frames / total) : 0f;
    public float Low1 => LowPct(0.01);
    public float LowPct(double frac)
    {
        long k = (long)System.Math.Max(1, System.Math.Floor(frames * frac)); if (frames == 0) return 0f;
        long left = k; double sum = 0;   // walk the histogram from the slow end, summing the k slowest frames (bin centres)
        for (int b = BINS - 1; b >= 0 && left > 0; b--)
        {
            if (hist[b] == 0) continue;
            long take = System.Math.Min(left, hist[b]); sum += take * (b + 0.5) * BIN; left -= take;
        }
        return sum > 0 ? (float)(k / sum) : 0f;
    }
    public string Report() { Refresh(); return line?.Replace("\n", " | ") + " | frames " + frames; }

    void OnGUI()
    {
        if (!Show || line == null) return;
        if (st == null) st = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, font = Font.CreateDynamicFontFromOSFont("Consolas", 14) };
        const float x = 12, y = 12, w = 250, gh = 46;
        var o = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(new Rect(x, y, w, 100 + gh), white);
        GUI.color = nowFps >= 55f ? new Color(0.6f, 1f, 0.6f) : nowFps >= 30f ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.5f, 0.45f);
        GUI.Label(new Rect(x + 8, y + 4, w - 16, 96), line, st);

        // frame-time graph, newest at the right; 33.3 ms = full height
        float gy = y + 100, gx0 = x + 8, gw = w - 16; int bars = (int)gw;
        GUI.color = new Color(1f, 1f, 1f, 0.25f); GUI.DrawTexture(new Rect(gx0, gy + gh - gh * 0.5f - 4, gw, 1), white);   // 16.7 ms line
        for (int i = 0; i < bars && i < count; i++)
        {
            float d = ring[(head - 1 - i + RING) % RING];
            float hgt = Mathf.Clamp01(d / 0.0333f) * (gh - 4);
            GUI.color = d < 0.0167f ? new Color(0.4f, 0.9f, 0.4f, 0.9f) : d < 0.0333f ? new Color(1f, 0.85f, 0.3f, 0.9f) : new Color(1f, 0.35f, 0.3f, 0.95f);
            GUI.DrawTexture(new Rect(gx0 + gw - 1 - i, gy + gh - 4 - hgt, 1, hgt), white);
        }
        GUI.color = o;
    }
}
