using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

// Debug: the same six scenes with the same seed, measured frame by frame without anybody touching the Editor (_work/perf/bench.sh calls it and makes the table).
//   PerfBench.Run("stand,walk,sprint,drive,fight,turn", 12f, "before")  ->  _work/perf/before.csv, one line per frame
// ms = the whole frame; loop = the game's own part of the main thread (without the Editor); gpu, rt = graphics card and render thread; kb = garbage made (Editor included); steps = physics steps.
[DefaultExecutionOrder(-32000)]
public class PerfBench : MonoBehaviour
{
    public static PerfBench I; public static bool Busy => I != null; public static float Settle = 3f; public static System.Action<bool> Before;   // a scene named "walk!" is run with Before(true): to compare two ways of doing something in one session
    public static string Case => I && I.at >= 0 && I.at < I.cases.Length ? I.cases[I.at] : "";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; NoSync = false; Before = null; }
    // Flip > 0: two ways of doing something by turns, that many seconds each, within every scene (Before(true) = the old way; column 'old' of the table; the first frames after a change do not count: old = -1)
    public static bool Running => I || asked; static readonly bool asked = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-perfbench") >= 0;
    public static readonly bool Play = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-asplayed") >= 0;   // with frame generation coming and going by itself as in play
    public static bool NoSync;   // measuring without vertical sync
    public static float Flip; int mode; float flipAt; int flipFrame;
    string[] cases; float secs, t, fixedAt; int at = -1, gc, lap, frames; string file; Vehicle car; bool shooting;
    readonly List<float[]> rows = new List<float[]>(20000); readonly List<int> rowCase = new List<int>(20000); readonly List<(int row, string n, float ms)> spans = new List<(int, string, float)>(200000); int stepsNow, stepsLast, gcNow;   // kept as numbers and written out at the end: the measuring makes next to no garbage
    static readonly System.Reflection.FieldInfo yawF = typeof(Player).GetField("yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    static readonly (ProfilerCategory c, string n, float k)[] what = {
        (ProfilerCategory.Internal, "PlayerLoop", 1e-6f), (ProfilerCategory.Render, "GPU Frame Time", 1e-6f), (ProfilerCategory.Render, "CPU Render Thread Frame Time", 1e-6f), (ProfilerCategory.Memory, "GC Allocated In Frame", 1f / 1024f),
        (ProfilerCategory.Internal, "Physics.Simulate", 1e-6f), (ProfilerCategory.Internal, "GC.Collect", 1e-6f), (ProfilerCategory.Render, "CPU Main Thread Present Wait Time", 1e-6f), (ProfilerCategory.Internal, "Shader.CreateGPUProgram", 1e-6f),
        (ProfilerCategory.Render, "Draw Calls Count", 1f), (ProfilerCategory.Render, "Triangles Count", 1e-6f),
        (ProfilerCategory.Render, "DrawOpaqueObjects", 1e-6f), (ProfilerCategory.Render, "Render.OpaqueGeometry", 1e-6f), (ProfilerCategory.Render, "DrawDepthNormalPrepass", 1e-6f), (ProfilerCategory.Render, "DepthPrepass", 1e-6f), (ProfilerCategory.Render, "MainLightShadow", 1e-6f), (ProfilerCategory.Render, "Draw Main Light Shadowmap", 1e-6f), (ProfilerCategory.Render, "SSAO", 1e-6f), (ProfilerCategory.Render, "SMAAEdgeDetection", 1e-6f), (ProfilerCategory.Render, "SMAABlendWeight", 1e-6f), (ProfilerCategory.Render, "SMAANeighborhoodBlend", 1e-6f), (ProfilerCategory.Render, "Bloom", 1e-6f), (ProfilerCategory.Render, "UberPostProcess", 1e-6f), (ProfilerCategory.Render, "Blit FSR Upscaling", 1e-6f), (ProfilerCategory.Render, "Blit Final Post Processing", 1e-6f), (ProfilerCategory.Render, "DrawSkybox", 1e-6f), (ProfilerCategory.Render, "CopyColor", 1e-6f), (ProfilerCategory.Render, "CopyDepth", 1e-6f), (ProfilerCategory.Render, "DrawTransparentObjects", 1e-6f), (ProfilerCategory.Render, "ColorGradingLUT", 1e-6f), (ProfilerCategory.Render, "AdditionalLightsShadow", 1e-6f), (ProfilerCategory.Render, "UniversalRenderPipeline.RenderSingleCameraInternal: eye", 1e-6f), (ProfilerCategory.Render, "UniversalRenderPipeline.RenderSingleCameraInternal: Main Camera", 1e-6f) };   // the last five: time on the graphics card (a few frames late)
    // what the main thread really worked in a frame: without the time Windows gave the processor to somebody else, and without waiting. A long frame with a small 'busy' is not the game's doing.
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentThread();
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(System.IntPtr thread, out ulong cycles);
    static ulong Cycles() { QueryThreadCycleTime(GetCurrentThread(), out ulong c); return c; }
#else
    static ulong Cycles() => 0;
#endif
    static double perMs; ulong cycles;
    static void Calibrate() { double best = 0; for (int i = 0; i < 5; i++) { ulong a = Cycles(); long t = System.Diagnostics.Stopwatch.GetTimestamp(); while (System.Diagnostics.Stopwatch.GetTimestamp() - t < System.Diagnostics.Stopwatch.Frequency / 500) { } best = System.Math.Max(best, (Cycles() - a) / 2.0); } perMs = System.Math.Max(1, best); }
    // in the built game:  FreeRoam.exe -perfbench stand,walk,drive 12 name   -> name.csv beside the exe, then it closes
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void FromCommandLine()
    {
        var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-perfbench"); if (i < 0 || i + 3 >= a.Length || Application.isEditor) return;
        int z = System.Array.IndexOf(a, "-size"); if (z > 0) { var wh = a[z + 1].Split('x'); canvas = new RenderTexture(int.Parse(wh[0]), int.Parse(wh[1]), UnityEngine.Experimental.Rendering.GraphicsFormat.B8G8R8A8_SRGB, UnityEngine.Experimental.Rendering.GraphicsFormat.D16_UNorm); canvas.Create(); }
        while (!Warmup.Done) await Awaitable.NextFrameAsync(); if (System.Array.IndexOf(a, "-novsync") >= 0) { NoSync = true; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
        if (System.Array.IndexOf(a, "-prof") >= 0) { UnityEngine.Profiling.Profiler.logFile = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + a[i + 3] + ".raw")); UnityEngine.Profiling.Profiler.enableBinaryLog = true; UnityEngine.Profiling.Profiler.maxUsedMemory = 1 << 29; UnityEngine.Profiling.Profiler.enabled = true; }
        Shots = System.Array.IndexOf(a, "-shots") >= 0; await Awaitable.WaitForSecondsAsync(3f); 
        { var ap = RenderSettings.ambientProbe; Debug.Log("light: " + RenderSettings.ambientMode + " probe " + ap[0, 0] + " " + ap[1, 0] + " " + ap[2, 0] + " sky colour " + RenderSettings.ambientSkyColor + " reflection " + RenderSettings.customReflectionTexture + " " + RenderSettings.defaultReflectionMode + " sun " + RenderSettings.sun?.intensity + " gpu " + SystemInfo.graphicsDeviceName + " desktop " + Screen.currentResolution + " mode " + Screen.fullScreenMode + " screen " + Screen.width + "x" + Screen.height + " camera " + Camera.main.pixelWidth + " quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]); }
        Run(a[i + 1], float.Parse(a[i + 2], System.Globalization.CultureInfo.InvariantCulture), a[i + 3]); I.file = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + a[i + 3] + ".csv")); while (Busy) await Awaitable.NextFrameAsync(); if (System.Array.IndexOf(a, "-memlist") >= 0) Debug.Log(MemList.Text()); Application.Quit();
    }
    readonly ProfilerRecorder[] rec = new ProfilerRecorder[what.Length];

    public static string Run(string cases, float secs, string name)
    {
        if (I) return "busy"; if (!Player.I) return "no player";
        Calibrate(); I = new GameObject("PerfBench").AddComponent<PerfBench>(); I.cases = cases.Split(','); I.secs = secs; I.file = Path.GetFullPath(Path.Combine(Application.dataPath, "../_work/perf/" + name + ".csv"));
        return "running " + I.cases.Length * (secs + Settle) + " s";
    }
    void OnEnable() { for (int i = 0; i < rec.Length; i++) rec[i] = ProfilerRecorder.StartNew(what[i].c, what[i].n, 1, i > 9 ? ProfilerRecorderOptions.Default | ProfilerRecorderOptions.GpuRecorder | ProfilerRecorderOptions.SumAllSamplesInFrame : i == 0 || i > 3 && i < 8 ? ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame : ProfilerRecorderOptions.Default); }
    void OnDisable() { foreach (var r in rec) r.Dispose(); }
    static void Yaw(float y) => yawF.SetValue(Player.I, y);

    static bool Match(string c) => c.StartsWith("arena");
    string Name(int i) { string c = cases[i]; int k = c.IndexOfAny(new[] { '@', '#' }); return (k < 0 ? c : c.Substring(0, k)).TrimEnd('!'); }
    void Begin()
    {
        if (canvas) { FrameGen.Size = new Vector2Int(canvas.width, canvas.height); if (!FrameGen.On) Camera.main.targetTexture = canvas; }
        var p = Player.I; string c = Name(at); int h = cases[at].IndexOf('#'); if (h > 0) { string o = cases[at].Substring(h + 1); Flip = 0.6f; Before = old => Tune.Set(old ? "" : o); } else if (Flip == 0.6f) { Flip = 0f; Before = null; }   /* "walk#ssao=0": with and without by turns */ Tune.Set(cases[at].Contains("@") ? cases[at].Substring(cases[at].IndexOf('@') + 1) : ""); t = -Settle; if (Flip <= 0f) Before?.Invoke(cases[at].EndsWith("!")); Random.InitState(1234); Crime.Clear(); Player.DbgAim = null; Player.DbgMove = null; Player.DbgThrottle = -1f; shooting = false; if (!cases[at].Contains("hour=")) DayNight.Hours = 11f; DayNight.Rain01 = DayNight.Wetness = 0f;
        if (p.car && c != "drive") { var old = p.car; old.rb.detectCollisions = true; old.rb.linearVelocity = Vector3.zero; p.ExitCar(); Destroy(old.gameObject); }
        if (Match(c)) { var q = new ArenaSetup { map = c.Length > 5 ? c[5] - '0' : 1, mates = 4, foes = 5 }; for (int i = 0; i < 16; i++) q.level[i] = (int)BotLevel.Hard; Arena.Begin(q); return; } if (Arena.On) Arena.Exit();   // "arena1": a shooting match on the second map
        if (c != "drive") { p.cc.enabled = false; p.transform.position = new Vector3(City.Road(8) + 9f, City.KERB + 0.05f, City.Road(8) + 30f); p.cc.enabled = true; Yaw(c == "stand" ? 215f : 0f); if (c != "fight") p.Equip(2); Elsewhere(p, c); }
        else { lap = 0; car = Vehicle.Create(Traffic.Root, Vehicle.Type.Sports, new Vector3(City.Road(5), 0.05f, City.Road(8) + 10f), 0f); car.rb.detectCollisions = false; p.EnterCar(car); }   // it passes through the others: the same trip every time
    }
    // "night": the same walk after dark; "hawker", "estate", "park", "oldtown", "mall", "train": one walks to and fro there
    public static float Sight;   // the camera's limit under test ("far=1300"), 0: as the game sets it
    void Elsewhere(Player p, string c)
    {
        if (Interiors.Inside != null) Interiors.Leave(); DayNight.Hours = c == "night" ? 21f : 12f; Vector3? to = null; Place First(PlaceKind k) { foreach (var q in Places.All) if (q.kind == k) return q; return null; }
        if (c == "hawker") { var q = First(PlaceKind.Hawker); to = q.counter + q.outward * 3f; } else if (c == "estate") { var q = First(PlaceKind.Flats); to = q.door + q.outward * 5f; } else if (c == "park") to = new Vector3(City.Road(16) + 31f, City.KERB, City.Road(16) + 31f); else if (c == "oldtown") to = new Vector3(City.Road(6) + 9f, City.KERB, City.Road(14) + 9f); else if (c == "train") to = Metro.Stations[0].sides[1].top + Vector3.up * 0.1f;
        else if (c == "mall") { var q = First(PlaceKind.Mall); p.MoveTo(q.door + Vector3.up * 0.1f, 0f); Interiors.Enter(q); return; } if (to.HasValue) p.MoveTo(to.Value + Vector3.up * 0.1f, 0f); long M = 1048576; Debug.Log("memory at " + c + ": used " + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / M + " reserved " + UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / M + " mono " + UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / M + " graphics " + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / M);
    }
    static bool There(string c) => c == "hawker" || c == "estate" || c == "park" || c == "oldtown" || c == "mall" || c == "train";
    static readonly Vector2Int[] loop = { new Vector2Int(5, 11), new Vector2Int(11, 11), new Vector2Int(11, 5), new Vector2Int(5, 5) };
    void Act()
    {
        if (canvas && !FrameGen.On && Camera.main.targetTexture != canvas) Camera.main.targetTexture = canvas;
        var p = Player.I; p.body.Health = 100f; p.Stamina = 1f; string c = Name(at); if (Flip <= 0f && frames % 30 == 0) Before?.Invoke(cases[at].EndsWith("!")); DayNight.Rain01 = Tune.Rain; if (Tune.Rain > 0f) DayNight.Wetness = 1f;
        if (Match(c)) { if (Arena.Live) { Player.DbgMove = new Vector3(0f, 1f, 0f); Yaw(Mathf.Sin(Mathf.Max(0f, t) * 0.5f) * 170f); } return; }
        if (c == "walk" || c == "sprint") { Player.DbgMove = new Vector3(0f, 1f, c == "walk" ? 1f : 2f); }
        else if (c == "night") Player.DbgMove = new Vector3(0f, 1f, 1f); else if (There(c)) { Yaw(Mathf.Repeat(t, 16f) * 22.5f + Mathf.Sin(t * 0.9f) * 40f); Player.DbgMove = new Vector3(0f, 1f, 1f); }
        else if (c == "turn") Yaw(Mathf.Sin(Mathf.Max(0f, t) * 2.2f) * 200f);   // up to 440 degrees a second
        else if (c == "drive")
        {
            Vector3 to = new Vector3(City.Road(loop[lap & 3].x), 0f, City.Road(loop[lap & 3].y)), me = car.transform.position, d = to - me; d.y = 0f;
            if (d.magnitude < 14f) { lap++; return; }
            Vector3 from = new Vector3(City.Road(loop[lap + 3 & 3].x), 0f, City.Road(loop[lap + 3 & 3].y)), dir = (to - from).normalized; Vector3 on = from + dir * (Vector3.Dot(me - from, dir) + 12f); if (Vector3.Dot(to - on, dir) < 0f) on = to;
            Vector3 l = car.transform.InverseTransformPoint(on); float v = car.rb.linearVelocity.magnitude, want = d.magnitude < 60f ? Mathf.Max(8f, d.magnitude * 0.4f) : 25f;   // 90 km/h, slower round the corners
            Player.DbgSteer = Mathf.Clamp(Mathf.Atan2(l.x, Mathf.Max(l.z, 0.1f)) * 2.2f, -1f, 1f); Player.DbgThrottle = v < want ? 1f : 0f; Player.DbgBrake = v > want + 2f ? 0.7f : 0f;
        }
        else if (c == "fight")
        {
            if (Crime.Stars < 3) { Crime.Stars = 3; Crime.LastKnown = p.transform.position; Crime.LastSeen = Time.time; } Crime.LastSeen = Time.time;
            if (!shooting) { shooting = true; p.arms.Give(Guns.SAR21, 300); }
            Vector3 aim = p.transform.position + new Vector3(Mathf.Sin(t * 0.5f) * 12f, 1.3f, 25f); foreach (var k in Crime.Cops) if (k && !k.h.Dead && !k.h.Ragdolled) { aim = k.h.Center; k.h.Health = 100f; break; }
            Player.DbgAim = aim; if (p.arms.Cur.inMag == 0) { if (p.arms.Cur.reserve < 60) p.arms.Cur.reserve = 200; p.arms.Reload(); } else if (frames % 5 == 0) Player.DbgFire = true;
        }
    }
    uint rfWas, picWas; int howWas = 77;
    void Update()
    {
        if (!Player.I || Game.Over) { End(); return; }
                int g = System.GC.CollectionCount(0); gcNow = g - gc; stepsLast = stepsNow; stepsNow = Mathf.RoundToInt((Time.fixedTime - fixedAt) / Time.fixedDeltaTime);
        if (at >= 0 && t >= 0f)
        {   // everything here is about the frame that has just ended
            var r = new float[rec.Length + 6]; r[0] = t; r[1] = Time.unscaledDeltaTime * 1000f; for (int i = 0; i < rec.Length; i++) r[2 + i] = rec[i].Valid ? rec[i].LastValue * what[i].k : -1f;
            r[3] = Pace.GpuMs; r[8] = Pace.Factor - GraphicsTier.Lean * 10f; int how = Pace.Shown(out uint pic, out uint rf); r[4] = rf - rfWas; r[5] = pic - picWas; rfWas = rf; picWas = pic; if (how != howWas) { howWas = how; Debug.Log("screen record: " + how.ToString("X")); } r[rec.Length + 2] = stepsLast; r[rec.Length + 3] = gcNow; r[rec.Length + 4] = (float)((Cycles() - cycles) / perMs); r[rec.Length + 5] = Flip > 0f && flipFrame < 6 ? -1 : mode; rows.Add(r); rowCase.Add(at); full = true;
        }
        if (Flip > 0f && Time.unscaledTime >= flipAt) { flipAt = Time.unscaledTime + Flip; mode = 1 - mode; flipFrame = 0; Before?.Invoke(mode == 1); }
        flipFrame++; cycles = Cycles(); gc = g; fixedAt = Time.fixedTime; frames++;
        if (Shots && at >= 0 && t >= secs * 0.6f && shot != at) { shot = at; string to = Path.ChangeExtension(file, null) + "_" + cases[at].Replace('@', '_').Replace('#', '_').Replace(';', '_') + ".png"; if (canvas && FrameGen.On) ScreenCapture.CaptureScreenshot(Path.ChangeExtension(to, null) + "_screen.png"); if (canvas) SavePng(to); else ScreenCapture.CaptureScreenshot(to); }
        if (at < 0 || t >= secs) { if (++at >= cases.Length) { End(); return; } Begin(); }
        if (!(Match(Name(at)) && !Arena.Live)) t += Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.1f); Act();
    }
    static RenderTexture canvas;   // the picture at full screen size, whatever the size of the test window
    static void SavePng(string to) { var o = RenderTexture.active; RenderTexture.active = canvas; var x = new Texture2D(canvas.width, canvas.height, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, canvas.width, canvas.height), 0, 0); RenderTexture.active = o; File.WriteAllBytes(to, x.EncodeToPNG()); Destroy(x); }
    bool full; static bool Shots; int shot = -1;
    void LateUpdate() { if (!full) return; full = false; foreach (var kv in Hitch.Last) if (kv.Value > 0.2f) spans.Add((rows.Count - 1, kv.Key, kv.Value)); }   // (the FPS counter has turned the page in its Update)
    void End()
    {
        PerfMarks.Set(false); Player.DbgAim = null; Player.DbgMove = null; Player.DbgThrottle = -1f; Player.DbgFire = false; Crime.Clear();
        Directory.CreateDirectory(Path.GetDirectoryName(file)); 
        var log = new StringBuilder("case,t,ms,loop,gpu,refr,pics,phys,gcms,factor,shader,batches,tris,g_DOpaqueObjects,g_ROpaqueGeometry,g_DDepthNormalPrepass,g_DepthPrepass,g_MainLightShadow,g_DMLS,g_SSAO,g_SMAAEdgeDetection,g_SMAABlendWeight,g_SMAANeighborhoodBlend,g_Bloom,g_UberPostProcess,g_FSRUpscaling,g_FinalPostProcessing,g_DSkybox,g_CopyColor,g_CopyDepth,g_DTransparentObjects,g_ColorGradingLUT,g_AdditionalLightsShadow,g_eye,g_MainCamera,steps,gc,busy,old,spans\n"); int sp = 0;
        for (int i = 0; i < rows.Count; i++) { log.Append(cases[rowCase[i]]); foreach (float x in rows[i]) log.Append(',').Append(x.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)); log.Append(','); for (; sp < spans.Count && spans[sp].row == i; sp++) log.Append(spans[sp].n).Append('=').Append(spans[sp].ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(' '); log.Append('\n'); }
        File.WriteAllText(file, log.ToString()); I = null; Destroy(gameObject);
    }
}
