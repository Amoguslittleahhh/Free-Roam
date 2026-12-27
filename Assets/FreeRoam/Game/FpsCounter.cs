using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Experimental FPS counter (top-left). F3 shows/hides, Shift+F3 resets the session stats.
//   now  = frames / time over the last 0.5 s (refreshed 4x a second)
//   avg  = session average: total frames / total time (so long frames weigh by their length, like a benchmark)
//   1% low = average FPS of the slowest 1 % of frames (session, by frame count), from a 0.05 ms frame-time histogram
//   and a graph of the last 75 frame times (green < 16.7 ms, amber < 33.3 ms, red above). Report() also gives the 1% low of the last 10 s, the worst frame and the stalls.
// Frames over 0.5 s count as stalls and stay out of the stats. Uses unscaled real time, so it keeps measuring while paused. The first second after start/reset is skipped (load hitches).
public class FpsCounter : MonoBehaviour
{
    public static FpsCounter I;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; }

    const float BIN = 0.00005f; const int BINS = 10000;          // 0.05 ms bins up to 500 ms
    readonly int[] hist = new int[BINS];
    long frames, stalls; double total, worst; float startT;

    const int RING = 4096; readonly float[] ring = new float[RING]; int head, count;   // recent frame times (s)
    float nowFps, low1Recent, refreshT; long loops; double loopTime;

    public static FpsCounter Create(Transform parent, VisualElement corner) { var go = new GameObject("FpsCounter"); go.transform.SetParent(parent, false); I = go.AddComponent<FpsCounter>(); I.Build(corner); return I; }

    public void ResetStats() { System.Array.Clear(hist, 0, BINS); frames = stalls = loops = 0; loopTime = 0; total = worst = 0; count = head = 0; startT = Time.unscaledTime; }
    void Start() { ResetStats(); }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.f3Key.wasPressedThisFrame) { if (kb.shiftKey.isPressed) ResetStats(); else { GameSettings.ShowFps = !GameSettings.ShowFps; GameSettings.Save(); } }

        float dt = Time.unscaledDeltaTime; string why = Hitch.Frame(dt > 0.05f);
        if (dt <= 0f || Time.unscaledTime - startT < 1f) return;
        if (dt > 0.5f) { stalls++; return; }   // editor stalls, breakpoints, alt-tab freezes: counted, kept out of the FPS stats
        // what the screen showed counts, where it keeps a record; otherwise the time between two turns of the game loop
        int pics = Pace.Seen ? Pace.SeenPictures : 1; float each = Pace.Seen ? Pace.SeenEach : dt; loops++; loopTime += dt;
        for (int i = 0; i < pics; i++)
        {
            frames++; total += each; if (each > worst) worst = each;
            hist[Mathf.Min((int)(each / BIN), BINS - 1)]++;
            ring[head] = each; head = (head + 1) % RING; if (count < RING) count++;
        }

        if (dt > 0.05f && benchEnd > 0f && hitches.Count < 200) hitches.Add((Time.unscaledTime - benchStart).ToString("0.0") + "s " + (dt * 1000f).ToString("0") + "ms" + why);
        if (Time.unscaledTime >= refreshT) { refreshT = Time.unscaledTime + 0.25f; Refresh(); Paint(); }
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
        int k = Mathf.Max(1, n / 100); k = Mathf.Min(k, n); s = 0f; for (int i = n - k; i < n; i++) s += tmp[i];
        low1Recent = n > 0 ? k / s : 0f;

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
    public string Report() { Refresh(); return string.Format("{0:0} fps now | {1:0} avg | {2:0} 1% low | {3:0} 1% low (10 s) | {4:0.0} ms worst | {5:0} s | {6} stalls | frames {7}", nowFps, Average, Low1, low1Recent, worst * 1000.0, total, stalls, frames); }

    // ---------- on screen ----------
    VisualElement box; Label nowL, avgL, lowL; PaintEl graph; int shNow = -1, shAvg = -1, shLow = -1;
    void Build(VisualElement parent)
    {
        box = Ui.Box(parent, "fps"); box.SendToBack(); nowL = Ui.Label(box, "", "fps-now"); avgL = Ui.Label(box, "", "fps-part"); lowL = Ui.Label(box, "", "fps-part"); graph = new PaintEl("fps-graph", Graph); box.Add(graph);
    }
    bool gen;
    void Paint()
    {
        if (box == null) return; Ui.Show(box, GameSettings.ShowFps); if (!GameSettings.ShowFps) return;
        if (gen != FrameGen.Doubling) { gen = FrameGen.Doubling; shNow = shAvg = shLow = -1; }
        int a = Mathf.RoundToInt(nowFps), b = Mathf.RoundToInt(Average), c = Mathf.RoundToInt(Low1);
        if (a != shNow) { shNow = a; nowL.text = a.ToString(); nowL.style.color = a >= 55 ? Ui.Green : a >= 30 ? Ui.Amber : Ui.Red; }
        if (b != shAvg) { shAvg = b; avgL.text = "avg " + b + (FrameGen.Doubling ? " (" + Mathf.RoundToInt(loopTime > 0 ? (float)(loops / loopTime) : 0f) + " drawn)" : ""); } if (c != shLow) { shLow = c; lowL.text = "1% low " + c; }
        graph.MarkDirtyRepaint();
    }
    // the last 75 frame times, newest at the right; full height = 33.3 ms, the line marks 16.7 ms
    void Graph(Painter2D p, Rect r)
    {
        const float w = 2f; int bars = (int)(r.width / w); p.fillColor = Ui.A(Ui.Text, 0.25f); Draw.Rect(p, 0f, r.height * 0.5f, r.width, 1f); p.Fill();
        for (int band = 0; band < 3; band++)
        {   // one path per colour
            p.fillColor = band == 0 ? Ui.Green : band == 1 ? Ui.Amber : Ui.Red; p.BeginPath(); bool any = false;
            for (int i = 0; i < bars && i < count; i++)
            {
                float d = ring[(head - 1 - i + RING) % RING]; if ((d < 0.0167f ? 0 : d < 0.0333f ? 1 : 2) != band) continue; any = true;
                float h = Mathf.Clamp01(d / 0.0333f) * r.height, x = r.width - (i + 1) * w; p.MoveTo(new Vector2(x, r.height)); p.LineTo(new Vector2(x, r.height - h)); p.LineTo(new Vector2(x + w - 0.4f, r.height - h)); p.LineTo(new Vector2(x + w - 0.4f, r.height)); p.ClosePath();
            }
            if (any) p.Fill();
        }
    }
}
