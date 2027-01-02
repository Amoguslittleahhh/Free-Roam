using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

// Even frames. With vertical sync a picture can only appear at a refresh of the screen, so on a 120 Hz screen a game that needs 9-15 ms a frame jumps between 8, 17 and 25 ms.
// Here every picture stays for the same number of refreshes (two on a 120 Hz screen: 60 a second), and when the graphics card is about to need longer than that, a few
// percent of resolution are given up until it has room again. A resolution chosen by hand in the settings is left alone.
public class Pace : MonoBehaviour
{
    public static Pace I;
    public static float Factor = 1f;            // of the resolution the quality level asks for
    public static float GpuMs { get; private set; } = -1f;   // what the graphics card needed for the last finished picture (Direct3D 12 on Windows; otherwise -1)
    public static bool Hold = true;             // debug: false = leave the resolution alone
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Factor = 1f; GpuMs = -1f; Hold = FreeOn = true; }

    const float Step = 0.05f; static float Least => FrameGen.Doubling ? 0.5f : 0.6f;
    static bool works;   // is there a graphics clock?
    readonly float[] last = new float[240], sorted = new float[240]; int n, at, seen; float changed; bool begun;
    // Processor and graphics of a laptop chip share one power budget (37 W here): with a helper thread on every core the processor took so much of it that the graphics part ran at half speed.
    static void Helpers() { if (GraphicsTier.Integrated && !System.Environment.CommandLine.Contains("-job-worker-count")) Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount = Mathf.Min(Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerMaximumCount, 4); }
    public static void Create(GameObject on) { if (GraphicsTier.Integrated) Factor = 0.7f;   /* it finds its level from below */ if (!Application.isEditor) Helpers(); if (!I) I = on.AddComponent<Pace>(); }

    static float Refresh { get { double r = Screen.currentResolution.refreshRateRatio.value; return r > 20 ? (float)r : 60f; } }
    // refreshes per picture: a limit from the settings is never exceeded; without one a shared-memory graphics chip aims at 60 a second, a card of its own at every refresh
    static bool Capped => GameSettings.FpsCap > 0 && GameSettings.FpsCap < Refresh - 1f;   // (a limit at or above the screen's own rate limits nothing)
    static int Interval()
    {
        float r = Refresh; if (Capped) return Mathf.Max(1, Mathf.CeilToInt(r / GameSettings.FpsCap - 0.1f));
        return GraphicsTier.Integrated ? Mathf.Clamp(Mathf.FloorToInt(r / 60f + 0.05f), 1, 4) : 1;
    }
    // Running free. A laptop chip shares one power budget between its two halves (22 W here with the fan held back), and its graphics half clocks itself down until it only just makes the 60: 900 of 2350 MHz on 5 W, while the processor sprints on 10 W.
    // A turn towards the busy side of the map then needed 18 ms instead of 12, and it took the chip seconds to wake up (1% low: 30). With a new picture at every refresh of a fast screen it is never idle, gets 11 W of the same 22, and the same
    // views take 8 to 11 ms: 112 pictures a second instead of 58, 1% low 50-60 instead of 29. The steering still aims at 60 a second, and for the first time sees what the chip can really do.
    public static bool FreeOn = true; static bool Free => FreeOn && GraphicsTier.Integrated && GameSettings.VSync && !Capped && !FrameGen.Doubling && Refresh > 99f;
    static int Sync { get { if (!GameSettings.VSync) return 0; int n = FrameGen.Doubling || Free ? 1 : Interval(); return n > 4 ? 0 : n; } }   // (Unity holds a picture for at most 4 refreshes: a low limit on a very fast screen is kept by the clock instead)
    public static float FrameMs => FrameGen.Doubling ? 2000f / Refresh : Free ? 1000f / 60f : QualitySettings.vSyncCount > 0 ? 1000f * QualitySettings.vSyncCount / Refresh : Application.targetFrameRate > 0 ? 1000f / Application.targetFrameRate : 1000f / 60f;
    public static void Apply()
    {
        QualitySettings.maxQueuedFrames = GameSettings.VSync && GraphicsTier.Integrated ? 3 : 2;   // one finished picture in reserve, without it the chip falls asleep between two pictures (running free with two: 83 a second, with three: 112), and a burst of other work on the machine no longer shows (of 840 walking frames 839 came on time instead of 831)
        int n = Sync; QualitySettings.vSyncCount = n; Application.targetFrameRate = n == 0 && GameSettings.FpsCap > 0 ? GameSettings.FpsCap : -1;
    }

    void OnEnable() { RenderPipelineManager.beginContextRendering += Begin; StartCoroutine(Ends()); }
    void OnDisable() { RenderPipelineManager.beginContextRendering -= Begin; }
    // What the screen itself says it showed since the last frame: how many pictures, and for how long each. (The rhythm of the game loop is a poor witness: with pictures in reserve it may stumble while the screen runs evenly.)
    public static bool Seen { get; private set; } public static int SeenPictures { get; private set; } public static float SeenEach { get; private set; }
    uint picWas, refWas; bool slipped;
    void Watch()
    {
        Seen = Shown(out uint pic, out uint rf) == 1 && QualitySettings.vSyncCount > 0; int dp = (int)(pic - picWas), dr = (int)(rf - refWas); bool first = picWas == 0; picWas = pic; refWas = rf;
        if (!Seen || first || dp < 0 || dr < 0 || dp > 1000) { SeenPictures = 0; slipped = !Seen && Time.unscaledDeltaTime * 1000f > FrameMs * 1.3f; return; }
        SeenPictures = dp; SeenEach = dp > 0 ? dr / Refresh / dp : 0f; slipped = dr > dp * (Free ? Interval() : QualitySettings.vSyncCount);
    }
    float nextLook;
    // (not in the Editor, which shows pictures in its own way; nor on a laptop chip, which shows more real pictures running free than it used to show real and calculated ones together)
    static bool WantsGen => GameSettings.FrameGen && !GraphicsTier.Integrated &&  GameSettings.VSync && !Capped && Refresh > 99f && !Application.isEditor && SystemInfo.supportsComputeShaders;
    // When the chip is throttled (heat, other programs) and even the lowest resolution does not leave time for the extra pictures, they rest: an even 60 is better than an uneven 90. They come back as soon as there is room
    // for them; after a relapse within a minute it takes twice as long until the next try.
    float late, wait = 3f, tightSince = -1f, restSince, backSince;
    void Relief()
    {
        float now = Time.unscaledTime; if (!FrameGen.On || FrameGen.Probing) { tightSince = -1f; backSince = now; return; }
        if (FrameGen.Rest)
        {
            if (now - restSince < wait || late > 0.03f || works && (n < 60 || High(60) * 1.12f + 2.6f > FrameMs * Room2 * 0.94f)) return;   // what the extra pictures cost on top
            FrameGen.Rest = false; backSince = now; late = 0f; n = 0; return;
        }
        if (now - backSince > 60f) wait = 3f;
        bool canGive = works && GameSettings.RenderScale == 0 && Factor > Least + 0.01f; if (canGive || late < 0.12f) { tightSince = -1f; return; } if (tightSince < 0f) tightSince = now;
        if (now - tightSince > 1.2f) { FrameGen.Rest = true; restSince = now; wait = Mathf.Min(wait * 1.6f, 15f); tightSince = -1f; late = 0f; n = 0; }
    }
    void Update()
    {
        if (ready < 0f && Warmup.Done) ready = Time.unscaledTime; Watch(); if (Hold && Warmup.Done) Relief(); late = Mathf.Lerp(late, slipped ? 1f : 0f, 0.02f);   // share of late pictures over the last second
        if (Warmup.Done && (!PerfBench.Running || PerfBench.Play) && FrameGen.On != WantsGen) FrameGen.Set(WantsGen);
        if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 2f; if (GameSettings.VSync && !PerfBench.NoSync && QualitySettings.vSyncCount != Sync) Apply(); }   // the window may have moved to another screen
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (!works) return; int c = GpuClock_Count(); if (c == seen) return; seen = c; GpuMs = GpuClock_Ms();
        last[at] = GpuMs; at = (at + 1) % last.Length; n = Mathf.Min(n + 1, last.Length); if (Warmup.Done) Steer();
#endif
    }

    // the time that all but the slowest tenth of the last k pictures stayed under
    float High(int k) { k = Mathf.Min(k, n); for (int i = 0; i < k; i++) sorted[i] = last[(at - 1 - i + last.Length) % last.Length]; System.Array.Sort(sorted, 0, k); return sorted[Mathf.Clamp(k * 9 / 10, 0, k - 1)]; }
    static float Room => FrameGen.Doubling ? Room2 : 1f; const float Room2 = 0.88f;   // with frame generation two more passes over the whole screen follow after the measured part
    static float Cost(float f) => 0.55f + 0.45f * f * f;   // a good half of the work does not depend on the number of pixels
    void Steer()
    {
        if (!Hold || GameSettings.RenderScale > 0) { Set(1f); return; }
        float t = FrameMs * Room, since = Time.unscaledTime - changed; if (n < 16) return;
        float now = High(16); if (now <= t * 0.90f) hotSince = -1f;
        bool two = FrameGen.Doubling; float most = two ? 0.88f : Free ? 0.90f : 0.80f, aim = two ? 0.80f : Free ? 0.78f : 0.68f, calm = two || Free ? 0.74f : 0.62f;   // (running free, a graphics chip with a little more to do than the processor keeps the reserve filled: a slow turn of the game no longer shows)
          // without extra pictures there is room to spare for bursts of other work
        if (now > t * most && since > 0.35f && Factor > Least) { float f = Factor; if (Time.unscaledTime - raised < 40f) { ceiling = Factor - Step; ceilingTill = Time.unscaledTime + 180f; } do f -= Step; while (f > Least + 0.01f && now * Cost(f) / Cost(Factor) > t * aim); Set(f); }
        else if (Factor <= Least + 0.001f && since > 1.5f && GraphicsTier.Lean < 3 && now > t * (GraphicsTier.Lean < 2 ? 0.90f : 1.01f) && Time.unscaledTime - leanAt > 4f) { if (hotSince < 0f) hotSince = Time.unscaledTime; if (Time.unscaledTime - hotSince > 1.5f) { hotSince = -1f; leanWait = Time.unscaledTime - coolAt < 90f ? Mathf.Min(leanWait * 2f, 300f) : Time.unscaledTime - ready < 40f ? 10f : 40f;   /* just after loading the chip has used up its budget and is slow for a quarter of a minute */ leanAt = Time.unscaledTime; n = 0; GraphicsTier.SetLean(GraphicsTier.Lean + 1); } }
        else if (GraphicsTier.Lean > 0 && n == last.Length && Time.unscaledTime - leanAt > leanWait && (GraphicsTier.Lean > 2 ? High(last.Length) < t * 0.91f : High(last.Length) * (GraphicsTier.Lean > 1 ? 1.30f : 1.20f) < t * 0.80f)) { coolAt = leanAt = Time.unscaledTime; n = 0; GraphicsTier.SetLean(GraphicsTier.Lean - 1); }   // cooled down: everything back
        else if (n == last.Length && since > 12f && GraphicsTier.Lean == 0 && Factor < 0.999f && (Factor + Step <= ceiling + 0.001f || Time.unscaledTime > ceilingTill) && High(last.Length) * Cost(Factor + Step) / Cost(Factor) < t * calm) { raised = Time.unscaledTime; Set(Factor + Step); }
    }
    // every change of the resolution costs one long frame (the textures are made anew), so changes are kept rare: a level that proved too much is not tried again for three minutes
    float ready = -1f, hotSince = -1f, leanAt = -99f, leanWait = 40f, coolAt = -999f;
    float raised = -99f, ceiling = 1f, ceilingTill;
    void Set(float f) { f = Mathf.Clamp(f, Least, 1f); if (Mathf.Abs(f - Factor) < 0.001f) return; Factor = f; changed = Time.unscaledTime; n = 0; GraphicsTier.ApplyScale(); }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("GpuClock")] static extern System.IntPtr GpuClock_Event();
    [DllImport("GpuClock")] static extern float GpuClock_Ms();
    [DllImport("GpuClock")] static extern int GpuClock_Count();
    [DllImport("GpuClock")] static extern float GpuClock_Part(int k);
    public static float Part(int k) => works ? GpuClock_Part(k) : -1f; public static System.IntPtr Clock => works ? mark : System.IntPtr.Zero;   // for the benchmark: moments within the frame, see PerfMarks
    [DllImport("GpuClock")] static extern int GpuClock_Shown(out uint pictures, out uint refresh);
    // pictures shown so far and the refresh of the screen at which the last one appeared; false = the screen keeps no record
    public static int Shown(out uint pictures, out uint refresh) { pictures = refresh = 0; return works ? GpuClock_Shown(out pictures, out refresh) : 0; }
    static System.IntPtr mark; CommandBuffer start, stop;
    // the end of the real work of a frame, when more follows that waits for the screen
    public static void Mark(ScriptableRenderContext c) { if (works && I && I.stop != null) Graphics.ExecuteCommandBuffer(I.stop); }
    void Awake()
    {
        works = false; if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12) return;
        try { mark = GpuClock_Event(); works = mark != System.IntPtr.Zero; } catch (System.Exception e) { Debug.LogWarning("no graphics clock: " + e.Message); }
        if (works) { start = new CommandBuffer { name = "clock" }; start.IssuePluginEvent(mark, 7301); stop = new CommandBuffer { name = "clock" }; stop.IssuePluginEvent(mark, 7302); }
    }
    void Begin(ScriptableRenderContext c, System.Collections.Generic.List<Camera> cams) { if (!works || begun || FrameGen.Second) return; begun = true; c.ExecuteCommandBuffer(start); }
    IEnumerator Ends() { var w = new WaitForEndOfFrame(); while (true) { yield return w; if (works && begun) { begun = false; if (!FrameGen.On) GL.IssuePluginEvent(mark, 7302); } } }
    void OnDestroy() { start?.Dispose(); }
#else
    public static float Part(int k) => -1f; public static System.IntPtr Clock => System.IntPtr.Zero;
    public static void Mark(ScriptableRenderContext c) { }
    public static int Shown(out uint pictures, out uint refresh) { pictures = refresh = 0; return 0; }
    void Begin(ScriptableRenderContext c, System.Collections.Generic.List<Camera> cams) { }
    IEnumerator Ends() { yield break; }
#endif
}
