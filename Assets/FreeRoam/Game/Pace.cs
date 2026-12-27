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
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Factor = 1f; GpuMs = -1f; Hold = true; pausedTill = 0f; }

    const float Step = 0.05f; static float Least => FrameGen.On ? 0.5f : 0.6f;
    readonly float[] last = new float[240], sorted = new float[240]; int n, at, seen; float changed; bool begun;
    // Processor and graphics of a laptop chip share one power budget (37 W here): with a helper thread on every core the processor took so much of it that the graphics part ran at half speed.
    static void Helpers() { if (GraphicsTier.Integrated && !System.Environment.CommandLine.Contains("-job-worker-count")) Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount = Mathf.Min(Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerMaximumCount, 4); }
    public static void Create(GameObject on) { if (!Application.isEditor) Helpers(); if (!I) I = on.AddComponent<Pace>(); }

    static float Refresh { get { double r = Screen.currentResolution.refreshRateRatio.value; return r > 20 ? (float)r : 60f; } }
    // refreshes per picture: a limit from the settings is never exceeded; without one a shared-memory graphics chip aims at 60 a second, a card of its own at every refresh
    static int Interval()
    {
        float r = Refresh; if (GameSettings.FpsCap > 0) return Mathf.Clamp(Mathf.CeilToInt(r / GameSettings.FpsCap - 0.1f), 1, 4);
        return GraphicsTier.Integrated ? Mathf.Clamp(Mathf.FloorToInt(r / 60f + 0.05f), 1, 4) : 1;
    }
    public static float FrameMs => FrameGen.On ? 2000f / Refresh : QualitySettings.vSyncCount > 0 ? 1000f * QualitySettings.vSyncCount / Refresh : 1000f / Mathf.Max(60, Application.targetFrameRate);
    public static void Apply()
    {
        QualitySettings.maxQueuedFrames = GameSettings.VSync && GraphicsTier.Integrated ? 3 : 2;   // one finished picture in reserve: a burst of other work on the machine no longer shows (of 840 walking frames 839 came on time instead of 831)
        QualitySettings.vSyncCount = !GameSettings.VSync ? 0 : FrameGen.On ? 1 : Interval(); Application.targetFrameRate = !GameSettings.VSync && GameSettings.FpsCap > 0 ? GameSettings.FpsCap : -1;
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
        SeenPictures = dp; SeenEach = dp > 0 ? dr / Refresh / dp : 0f; slipped = dr > dp * QualitySettings.vSyncCount;
    }
    float nextLook;
    // (not in the Editor, which shows pictures in its own way)
    static bool WantsGen => GameSettings.FrameGen && GameSettings.VSync && GameSettings.FpsCap == 0 && Refresh > 99f && !Application.isEditor && SystemInfo.supportsComputeShaders && Time.unscaledTime > pausedTill;
    // when the chip is throttled (heat, other programs) and even the lowest resolution does not leave time for the extra pictures, they pause: an even 60 is better than an uneven 90
    static float pausedTill; float late, pause = 20f, tightSince = -1f, genSince;
    void Relief(float t)
    {
        if (!FrameGen.On) { tightSince = -1f; genSince = Time.unscaledTime; return; } if (Time.unscaledTime - genSince > 120f) pause = 20f;
        bool tight = Factor <= Least + 0.01f && late > 0.12f; if (!tight) { tightSince = -1f; return; } if (tightSince < 0f) tightSince = Time.unscaledTime;
        if (Time.unscaledTime - tightSince > 2f) { pausedTill = Time.unscaledTime + pause; pause = Mathf.Min(pause * 1.5f, 90f); tightSince = -1f; if (PerfBench.Running) FrameGen.Set(false); late = 0f; }
    }
    void Update()
    {
        Watch(); late = Mathf.Lerp(late, slipped ? 1f : 0f, 0.02f);   // share of late pictures over the last second
        if (Warmup.Done && (!PerfBench.Running || PerfBench.Play) && FrameGen.On != WantsGen) FrameGen.Set(WantsGen);
        if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 2f; if (GameSettings.VSync && !PerfBench.NoSync && QualitySettings.vSyncCount != (FrameGen.On ? 1 : Interval())) Apply(); }   // the window may have moved to another screen
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        if (!works) return; int c = GpuClock_Count(); if (c == seen) return; seen = c; GpuMs = GpuClock_Ms();
        last[at] = GpuMs; at = (at + 1) % last.Length; n = Mathf.Min(n + 1, last.Length); if (Warmup.Done) Steer();
#endif
    }

    // the time that all but the slowest tenth of the last k pictures stayed under
    float High(int k) { k = Mathf.Min(k, n); for (int i = 0; i < k; i++) sorted[i] = last[(at - 1 - i + last.Length) % last.Length]; System.Array.Sort(sorted, 0, k); return sorted[Mathf.Clamp(k * 9 / 10, 0, k - 1)]; }
    static float Room => FrameGen.On ? 0.88f : 1f;   // with frame generation two more passes over the whole screen follow after the measured part
    static float Cost(float f) => 0.55f + 0.45f * f * f;   // a good half of the work does not depend on the number of pixels
    void Steer()
    {
        if (!Hold || GameSettings.RenderScale > 0) { Set(1f); return; }
        float t = FrameMs * Room, since = Time.unscaledTime - changed; if (n < 16) return;
        float now = High(16); Relief(t);
        float most = FrameGen.On ? 0.88f : 0.80f, aim = FrameGen.On ? 0.80f : 0.68f, calm = FrameGen.On ? 0.74f : 0.62f;   // without extra pictures there is room to spare for bursts of other work
        if (now > t * most && since > 0.35f && Factor > Least) { float f = Factor; do f -= Step; while (f > Least + 0.01f && now * Cost(f) / Cost(Factor) > t * aim); Set(f); }
        else if (n == last.Length && since > 5f && Factor < 0.999f && High(last.Length) * Cost(Factor + Step) / Cost(Factor) < t * calm) Set(Factor + Step);
    }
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
    static System.IntPtr mark; static bool works; CommandBuffer start, stop;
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
